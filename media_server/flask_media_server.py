from flask import Flask, send_file, request, abort, jsonify
import json
import logging
import os
import glob
from datetime import datetime
from urllib.parse import unquote
from datetime import datetime, timezone, timedelta
from PIL import Image
from PIL.ExifTags import TAGS, GPSTAGS

app = Flask(__name__)

# Dat MEDIA_SERVER_LOG_LEVEL=DEBUG de in chi tiet tung file khi can chan doan
logging.basicConfig(
    level=getattr(logging, os.getenv("MEDIA_SERVER_LOG_LEVEL", "INFO").upper(), logging.INFO),
    format="%(asctime)s [%(levelname)s] %(message)s",
    datefmt="%Y-%m-%d %H:%M:%S",
)
logger = logging.getLogger("flask_media_server")

# Anh da duoc ghi thong tin tai xe boi scripts/image_driver_overlay (DEST_DIR cua tung group).
# Cau truc: {base}/{imei}/{yy-MM-dd}/{channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{name}_{license}.jpg
BASE_IMAGE_DIRS = [
#    "/home/group1/picture-edited",
#    "/home/group2/picture-edited",
#    "/home/group3/picture-edited",
#    "/home/group4/picture-edited",
#    "/home/group5/picture-edited",
    "/data/media/images",
]

# Bien single-dir giu lai cho tuong thich nguoc (phan tu dau tien)
BASE_IMAGE_DIR = BASE_IMAGE_DIRS[0]

BASE_VIDEO_DIR = "/media/videos"

# Thu muc ngay cua anh da edit giu nguyen format cua folder nguon
DATE_DIR_FORMAT = "%y-%m-%d"
IMAGE_PATTERNS = ("*.jpg", "*.jpeg")

# Placeholder cho gia tri thieu trong ten file (xem image_driver_overlay/filename_builder.py)
NONE_VALUE = "None"

# Khoi thoi gian trong ten file, dung de phan biet hai format:
#   format moi (da overlay):      20260819230529  -> 14 chu so
#   format cu (flask_vnet_serve): 260503-000001   -> 13 ky tu, dau '-' o vi tri 6
NEW_TIMESTAMP_FORMAT = "%Y%m%d%H%M%S"
NEW_TIMESTAMP_LENGTH = 14
OLD_TIMESTAMP_FORMAT = "%y%m%d-%H%M%S"
OLD_TIMESTAMP_LENGTH = 13
OLD_TIMESTAMP_SEPARATOR_INDEX = 6


def parse_old_image_filename(basename: str, channel: str = ""):
    """
    Parse ten file anh con o format ten cu cua flask_vnet_serve.py:
        {channel}_{yyMMdd-HHmmss}_..._....jpeg
    Vi du: chn01_260503-000001_2_2_121111308.jpeg

    Anh loai nay da duoc overlay ghi thong tin vao trong file nhung chua doi ten,
    nen toa do va thong tin tai xe khong nam trong ten file — resolve_image_info
    doc chung tu EXIF. Rieng toc do khong co trong EXIF nen luon la null.

    Returns: dict voi cac truong hoac None neu khong parse duoc
    """
    try:
        name_without_ext = os.path.splitext(basename)[0]
        parts = name_without_ext.split("_")

        if len(parts) < 2:
            return None

        file_channel = parts[0]

        # Kiem tra channel neu duoc cung cap
        if channel and file_channel != channel:
            return None

        datetime_part = parts[1]  # yyMMdd-HHmmss, vi du: "260503-000001"

        # Validate format: 6 ky tu ngay + '-' + 6 ky tu gio
        if (len(datetime_part) != OLD_TIMESTAMP_LENGTH
                or datetime_part[OLD_TIMESTAMP_SEPARATOR_INDEX] != "-"):
            return None

        file_dt = datetime.strptime(datetime_part, OLD_TIMESTAMP_FORMAT)

        return {
            "channel": file_channel,
            "prefix": file_channel,
            "datetime": file_dt,
            "date_dir": file_dt.strftime(DATE_DIR_FORMAT),
            "latitude": None,
            "longitude": None,
            "speed": None,
            "driver_name": None,
            "driver_license": None,
            "is_old_format": True
        }
    except (ValueError, IndexError):
        return None


def try_parse_float(val):
    try:
        return float(val)
    except (ValueError, TypeError):
        return None

def try_parse_int(val):
    try:
        return int(val)
    except (ValueError, TypeError):
        return None

def none_to_null(value):
    """Chuoi "None" trong ten file la placeholder cho gia tri thieu."""
    if value is None:
        return None
    value = value.strip()
    if not value or value == NONE_VALUE:
        return None
    return value


def restore_spaces(value):
    """driver_name trong ten file dung '-' thay khoang trang, doi nguoc lai khi tra ve."""
    if not value:
        return value
    return value.replace("-", " ")


def is_old_format_filename(basename: str) -> bool:
    """
    Phan biet anh con o format cu voi anh da qua overlay, dua vao khoi thoi gian:
        format cu:  260503-000001   (13 ky tu, co dau '-' o giua)
        format moi: 20260819230529  (14 chu so)
    """
    name_without_ext = os.path.splitext(basename)[0]
    parts = name_without_ext.split("_")

    if len(parts) < 2:
        return False

    datetime_part = parts[1]
    return (len(datetime_part) == OLD_TIMESTAMP_LENGTH
            and datetime_part[OLD_TIMESTAMP_SEPARATOR_INDEX] == "-")


def parse_edited_image_filename(basename: str, channel: str = ""):
    """
    Parse ten file anh da ghi thong tin tai xe boi image_driver_overlay:
        {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{driver_name}_{driver_license}.jpg
    Vi du: chn02_20260819230529_21.111109_106.171803_0_bui-xuan-truong_790183169390.jpg

    Truong nao thieu duoc ghi "None" trong ten file va tra ve null.

    Returns: dict voi cac truong hoac None neu khong parse duoc
    """
    try:
        name_without_ext = os.path.splitext(basename)[0]
        parts = name_without_ext.split("_")

        if len(parts) < 6:
            return None

        file_channel = parts[0]

        # Kiem tra channel neu duoc cung cap
        if channel and file_channel != channel:
            return None

        time_part = parts[1]

        # Parse thoi gian tu ten file (yyyyMMddHHmmss)
        if len(time_part) != NEW_TIMESTAMP_LENGTH or not time_part.isdigit():
            return None

        file_dt = datetime.strptime(time_part, NEW_TIMESTAMP_FORMAT)
        driver_license = parts[6] if len(parts) > 6 else None

        return {
            "channel": file_channel,
            "prefix": file_channel,
            "datetime": file_dt,
            "date_dir": file_dt.strftime(DATE_DIR_FORMAT),
            "latitude": try_parse_float(none_to_null(parts[2])),
            "longitude": try_parse_float(none_to_null(parts[3])),
            "speed": try_parse_int(none_to_null(parts[4])),
            "driver_name": restore_spaces(none_to_null(parts[5])),
            "driver_license": none_to_null(driver_license),
            "is_old_format": False
        }
    except (ValueError, IndexError):
        return None


def parse_image_filename(basename: str, channel: str = ""):
    """
    Parse ten file anh, tu chon parser theo format cua ten file.

    Folder anh chua ca hai loai: anh da qua image_driver_overlay va anh cu
    chua kip xu ly, nen phai nhan dien format truoc khi parse.

        format moi (da overlay): {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{driver_name}_{driver_license}.jpg
        format cu (flask_vnet_serve): {channel}_{yyMMdd-HHmmss}_..._....jpeg

    Returns: dict voi cac truong hoac None neu khong parse duoc
    """
    if is_old_format_filename(basename):
        return parse_old_image_filename(basename, channel)
    return parse_edited_image_filename(basename, channel)


def date_dirs_in_range(dt_from: datetime, dt_to: datetime):
    """Danh sach thu muc ngay dang yy-MM-dd nam trong khoang dt_from..dt_to."""
    dirs = []
    current = dt_from.replace(hour=0, minute=0, second=0, microsecond=0)
    end = dt_to.replace(hour=0, minute=0, second=0, microsecond=0)
    while current <= end:
        dirs.append(current.strftime(DATE_DIR_FORMAT))
        current += timedelta(days=1)
    return dirs


def image_files_in_dir(dir_path: str):
    """Anh trong dung mot thu muc ngay."""
    files = []
    for pattern in IMAGE_PATTERNS:
        files += glob.glob(os.path.join(dir_path, pattern))
    return files


def image_files_in_all_dates(imei_dir: str):
    """Anh trong moi thu muc ngay cua mot imei."""
    files = []
    for pattern in IMAGE_PATTERNS:
        files += glob.glob(os.path.join(imei_dir, "*", pattern))
    return files


def _convert_gps_coord(coord, ref):
    """
    Chuyen doi GPS coordinate tu (degrees, minutes, seconds) sang decimal degrees.
    """
    if coord is None or ref is None:
        return None
    try:
        degrees = float(coord[0])
        minutes = float(coord[1])
        seconds = float(coord[2])
        decimal = degrees + minutes / 60.0 + seconds / 3600.0
        if ref in ("S", "W"):
            decimal = -decimal
        return round(decimal, 8)
    except (TypeError, IndexError, ZeroDivisionError):
        return None


def load_exif(filepath: str):
    """
    Doc EXIF cua file anh bang Pillow. Returns: dict tag_id -> value, {} neu loi.
    """
    try:
        img = Image.open(filepath)
        return img._getexif() or {}
    except Exception:
        return {}


def exif_value(exif_data, tag_name: str):
    """Lay mot tag EXIF theo ten (vi du "GPSInfo", "ImageDescription")."""
    for tag_id, value in exif_data.items():
        if TAGS.get(tag_id, tag_id) == tag_name:
            return value
    return None


def exif_gps_coordinates(exif_data):
    """
    Toa do tu EXIF GPS.
    Returns: (latitude, longitude) hoac (None, None) neu khong co hoac loi.
    """
    gps_info = exif_value(exif_data, "GPSInfo")
    if not gps_info:
        return None, None

    try:
        # Decode GPS tags
        decoded = {}
        for gps_tag_id, gps_value in gps_info.items():
            gps_tag = GPSTAGS.get(gps_tag_id, gps_tag_id)
            decoded[gps_tag] = gps_value

        lat = _convert_gps_coord(decoded.get("GPSLatitude"), decoded.get("GPSLatitudeRef"))
        lon = _convert_gps_coord(decoded.get("GPSLongitude"), decoded.get("GPSLongitudeRef"))
        return lat, lon
    except Exception:
        return None, None


def exif_driver_info(exif_data):
    """
    Thong tin tai xe ma image_driver_overlay ghi vao EXIF ImageDescription duoi
    dang JSON: {"driver_code": "...", "driver_name": "..."}.

    driver_code chinh la so GPLX (xem MapService.cs: driver_code as driver_license).
    Returns: (driver_name, driver_license) hoac (None, None) neu khong co hoac loi.
    """
    description = exif_value(exif_data, "ImageDescription")
    if not description:
        return None, None

    if isinstance(description, bytes):
        description = description.decode("ascii", errors="ignore")

    try:
        parsed = json.loads(description)
    except (ValueError, TypeError):
        # ImageDescription cua anh chua qua overlay khong phai JSON
        return None, None

    if not isinstance(parsed, dict):
        return None, None

    driver_name = str(parsed.get("driver_name") or "").strip() or None
    driver_license = str(parsed.get("driver_code") or "").strip() or None
    return driver_name, driver_license


def get_exif_gps(filepath: str):
    """
    Doc thong tin GPS tu EXIF chuan cua file anh bang Pillow.
    Returns: (latitude, longitude) hoac (None, None) neu khong co hoac loi.
    """
    return exif_gps_coordinates(load_exif(filepath))


def resolve_image_info(parsed, file_path: str):
    """
    Toa do va thong tin tai xe cua mot anh.

    Anh da qua overlay: lay tu ten file — ten file la nguon su that, gia tri
    "None" trong ten nghia la luc xu ly da khong co du lieu.

    Anh con ten format cu: cung da duoc overlay ghi thong tin vao anh nhung
    chua doi ten, nen phai doc tu EXIF cua chinh file (GPS + ImageDescription).
    Chi nhanh nay moi mo file, anh da doi ten khong ton them I/O.

    Returns: dict latitude / longitude / driver_name / driver_license
    """
    if not parsed.get("is_old_format"):
        return {
            "latitude": parsed.get("latitude"),
            "longitude": parsed.get("longitude"),
            "driver_name": parsed.get("driver_name"),
            "driver_license": parsed.get("driver_license"),
        }

    exif_data = load_exif(file_path)
    latitude, longitude = exif_gps_coordinates(exif_data)
    driver_name, driver_license = exif_driver_info(exif_data)
    return {
        "latitude": latitude,
        "longitude": longitude,
        "driver_name": driver_name,
        "driver_license": driver_license,
    }


def log_configured_dirs():
    """In cau hinh thu muc luc khoi dong — sai duong dan la nguyen nhan pho bien nhat."""
    logger.info("BASE_IMAGE_DIRS (%d thu muc):", len(BASE_IMAGE_DIRS))
    for base in BASE_IMAGE_DIRS:
        if not os.path.isdir(base):
            logger.warning("  [KHONG TON TAI] %s", base)
            continue
        try:
            entries = sorted(os.listdir(base))
        except OSError as error:
            logger.warning("  [KHONG DOC DUOC] %s: %s", base, error)
            continue
        logger.info("  [OK] %s — %d muc con, vi du: %s",
                    base, len(entries), entries[:5])


def describe_filename(basename: str):
    """Chan doan mot ten file: nhan dien format nao va parse ra gi."""
    is_old = is_old_format_filename(basename)
    parsed = parse_image_filename(basename)
    if parsed is None:
        return {
            "filename": basename,
            "format": "cu" if is_old else "moi",
            "parsed": False,
            "reason": ("khong khop {channel}_{yyMMdd-HHmmss}_..."
                       if is_old else
                       "khong khop {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{name}_{license}"),
        }
    return {
        "filename": basename,
        "format": "cu" if is_old else "moi",
        "parsed": True,
        "channel": parsed["channel"],
        "timestamp": parsed["datetime"].strftime("%Y-%m-%d %H:%M:%S"),
        "date_dir_mong_doi": parsed["date_dir"],
        "latitude": parsed["latitude"],
        "longitude": parsed["longitude"],
        "speed": parsed["speed"],
        "driver_name": parsed["driver_name"],
        "driver_license": parsed["driver_license"],
    }


def is_unsafe_path_part(value: str) -> bool:
    """Chan path traversal cho cac gia tri duoc ghep vao duong dan."""
    return ".." in value or "/" in value or "\\" in value


def latest_file(imei: str, channel: str) -> str:
    """
    Anh moi nhat cua imei, loc theo channel neu co.
    Duyet toan bo thu muc ngay ben duoi imei, o tat ca base dir.
    """
    for base in BASE_IMAGE_DIRS:
        imei_dir = os.path.join(base, imei)
        if not os.path.isdir(imei_dir):
            logger.debug("latest_file: khong co thu muc %s", imei_dir)
            continue

        all_files = image_files_in_all_dates(imei_dir)
        valid_files = []
        for f in all_files:
            parsed = parse_image_filename(os.path.basename(f), channel)
            if parsed:
                valid_files.append((parsed["datetime"], f))

        logger.info("latest_file: %s — %d file, %d parse duoc (channel=%r)",
                    imei_dir, len(all_files), len(valid_files), channel)

        if not valid_files:
            continue

        valid_files.sort(key=lambda item: item[0])
        return valid_files[-1][1]

    return None


@app.route("/latest-images")
def latest_images():
    """
    Tra ve anh moi nhat cua imei, loc theo channel (prefix) neu co.
    Query params:
        - imei: IMEI thiet bi (bat buoc)
        - prefix: ten channel (tuy chon), vi du: chn01, chn02
    Vi du: /latest-images?imei=0032004B5D&prefix=chn02
    """
    imei = request.args.get("imei")
    channel = request.args.get("prefix", "")

    if not imei:
        abort(400, "Missing imei parameter")

    # Ngan chan path traversal
    if is_unsafe_path_part(imei):
        abort(400, "Invalid imei")

    latest_path = latest_file(imei, channel)
    if not latest_path:
        abort(404, "No file found")

    return send_file(latest_path, mimetype="image/jpeg")


@app.route("/image")
def get_image():
    """
    Tra ve hinh anh theo imei va filename.
    Thu muc ngay duoc tu dong parse tu ten file, khong can truyen them tham so date.
    Query params:
        - imei: IMEI thiet bi (bat buoc)
        - filename: ten file hinh anh can lay (bat buoc)
    Vi du: /image?imei=0032004B5D&filename=chn02_20260819230529_21.111109_106.171803_0_bui-xuan-truong_790183169390.jpg
    """
    imei = request.args.get("imei")
    filename = request.args.get("filename")

    if not imei:
        abort(400, "Missing imei parameter")
    if not filename:
        abort(400, "Missing filename parameter")

    # Decode URL encoded filename
    filename = unquote(filename)

    # Ngan chan path traversal attack
    if is_unsafe_path_part(filename):
        abort(400, "Invalid filename")
    if is_unsafe_path_part(imei):
        abort(400, "Invalid imei")

    # Parse date_dir truc tiep tu ten file
    parsed = parse_image_filename(filename)
    if not parsed:
        abort(400, "Cannot parse filename format. Expected: {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{driver_name}_{driver_license}.jpg or {channel}_{yyMMdd-HHmmss}_..._....jpeg")

    found_path = None
    for base in BASE_IMAGE_DIRS:
        image_path = os.path.join(base, imei, parsed["date_dir"], filename)
        if os.path.isfile(image_path):
            found_path = image_path
            break

    if not found_path:
        abort(404, "Image file not found")

    return send_file(found_path, mimetype="image/jpeg")


@app.route("/images")
def list_images():    
    return jsonify({
            "images": [],
            "count": 0,
            "page_size": 10,
            "page_no": 1,
            "total_pages": 1
        })
    """
    Tra ve danh sach cac hinh anh theo thoi gian from, to, imei va channel.
    Duyet qua cac thu muc ngay (yy-MM-dd) nam trong khoang thoi gian yeu cau.
    Query params:
        - imei: IMEI thiet bi (bat buoc)
        - from: thoi gian bat dau, dinh dang yyyy-MM-dd HH:mm:ss (bat buoc)
        - to: thoi gian ket thuc, dinh dang yyyy-MM-dd HH:mm:ss (bat buoc)
        - prefix: ten channel (tuy chon), vi du: chn01, chn02
        - page_size: so luong anh tren moi trang (tuy chon, mac dinh: tat ca)
        - page_no: so trang (tuy chon, mac dinh: 1, bat dau tu 1)
        - order_by: sap xep theo thoi gian (tuy chon, mac dinh: asc, gia tri: asc/desc)
    Vi du: /images?imei=0032004B5D&from=2026-08-19 00:00:00&to=2026-08-19 23:59:59&prefix=chn02&page_size=10&page_no=1&order_by=desc

    Ho tro 2 format ten file:
        - Da qua overlay: {channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{driver_name}_{driver_license}.jpg
          Vi du: chn02_20260819230529_21.111109_106.171803_0_bui-xuan-truong_790183169390.jpg
          Truong nao thieu ghi "None" trong ten file va tra ve null trong response.
        - Format ten cu (da overlay nhung chua doi ten): {channel}_{yyMMdd-HHmmss}_..._....jpeg
          Vi du: chn01_260503-000001_2_2_121111308.jpeg
          lat/lon doc tu EXIF GPS, driver_name/driver_license doc tu EXIF
          ImageDescription cua chinh anh; rieng speed tra ve null.

    Response bao gom:
        - id: thu tu anh ung voi sap xep (bat dau tu 1)
        - filename: ten file
        - timestamp: thoi gian dinh dang yyyy-MM-dd HH:mm:ss
        - time_stamp_utc: thoi gian anh (unix timestamp tu ten file)
        - update_time_utc: thoi gian update anh (unix timestamp tu Date modified cua file)
        - latitude: vi do — tu ten file (anh da doi ten) hoac EXIF GPS (anh ten cu)
        - longitude: kinh do — tu ten file (anh da doi ten) hoac EXIF GPS (anh ten cu)
        - speed: toc do (null neu thieu)
        - camera_name: ten channel
        - driver_name: ten tai xe — tu ten file hoac EXIF ImageDescription (null neu thieu)
        - driver_license: so GPLX — tu ten file hoac EXIF ImageDescription (null neu thieu)
        - image_url: URL de lay anh
        - count: tong so anh
        - page_size: so luong anh tren moi trang
        - page_no: so trang hien tai
        - total_pages: tong so trang
    """
    imei = request.args.get("imei")
    time_from = request.args.get("from")
    time_to = request.args.get("to")
    channel = request.args.get("prefix", "")
    page_size = request.args.get("page_size", type=int)
    page_no = request.args.get("page_no", type=int, default=1)
    order_by = request.args.get("order_by", "asc").lower()

    if not imei:
        abort(400, "Missing imei parameter")
    if not time_from:
        abort(400, "Missing from parameter")
    if not time_to:
        abort(400, "Missing to parameter")

    # Ngan chan path traversal
    if is_unsafe_path_part(imei):
        abort(400, "Invalid imei")

    # Validate order_by parameter
    if order_by not in ["asc", "desc"]:
        abort(400, "Invalid order_by parameter. Use 'asc' or 'desc'")

    # Validate page_no
    if page_no < 1:
        abort(400, "page_no must be greater than or equal to 1")

    # Parse thoi gian
    try:
        dt_from = datetime.strptime(time_from, "%Y-%m-%d %H:%M:%S")
        dt_to = datetime.strptime(time_to, "%Y-%m-%d %H:%M:%S")
    except ValueError:
        abort(400, "Invalid date format. Use yyyy-MM-dd HH:mm:ss")

    empty_response = jsonify({
        "images": [], "count": 0, "page_size": page_size,
        "page_no": page_no, "total_pages": 0,
    })
    wanted_date_dirs = date_dirs_in_range(dt_from, dt_to)
    logger.info("/images imei=%s channel=%r from=%s to=%s — can quet %d thu muc ngay: %s",
                imei, channel, time_from, time_to, len(wanted_date_dirs), wanted_date_dirs)

    if not any(os.path.isdir(os.path.join(base, imei)) for base in BASE_IMAGE_DIRS):
        logger.warning("/images imei=%s: KHONG co thu muc imei nay trong bat ky base dir nao. "
                       "Da tim: %s", imei,
                       [os.path.join(base, imei) for base in BASE_IMAGE_DIRS])
        return empty_response

    gmt7 = timezone(timedelta(hours=7))
    result = []
    scanned_date_dirs = 0
    total_files = 0
    parse_failed = []
    out_of_range = 0

    # Duyet tung base dir, dung lai o base dir dau tien co anh khop
    for base in BASE_IMAGE_DIRS:
        imei_dir = os.path.join(base, imei)
        if not os.path.isdir(imei_dir):
            continue

        try:
            available_date_dirs = sorted(os.listdir(imei_dir))
        except OSError as error:
            logger.warning("/images: khong doc duoc %s: %s", imei_dir, error)
            available_date_dirs = []
        logger.info("/images: quet %s — %d thu muc con, vi du: %s",
                    imei_dir, len(available_date_dirs), available_date_dirs[:5])

        for date_dir in wanted_date_dirs:
            dir_path = os.path.join(imei_dir, date_dir)
            if not os.path.isdir(dir_path):
                logger.debug("/images: khong co thu muc ngay %s", dir_path)
                continue

            scanned_date_dirs += 1
            files_in_dir = image_files_in_dir(dir_path)
            total_files += len(files_in_dir)
            logger.info("/images:   %s — %d file khop %s",
                        date_dir, len(files_in_dir), list(IMAGE_PATTERNS))

            for f in files_in_dir:
                basename = os.path.basename(f)

                # Parse thong tin tu ten file
                parsed = parse_image_filename(basename, channel)
                if not parsed:
                    parse_failed.append(basename)
                    logger.debug("/images:     bo qua (khong parse duoc / khac channel): %s",
                                 basename)
                    continue

                file_dt = parsed["datetime"]

                if not (dt_from <= file_dt <= dt_to):
                    out_of_range += 1
                    logger.debug("/images:     bo qua (ngoai khoang %s): %s", file_dt, basename)
                    continue

                # Ten file la gio GMT+7, doi sang UTC
                file_dt_gmt7 = file_dt.replace(tzinfo=gmt7)
                time_stamp_utc = int(file_dt_gmt7.astimezone(timezone.utc).timestamp())

                # Get file modified time in local (GMT+7), convert to UTC
                update_time_local = datetime.fromtimestamp(os.path.getmtime(f))
                update_time_gmt7 = update_time_local.replace(tzinfo=gmt7)
                update_time_utc = int(update_time_gmt7.astimezone(timezone.utc).timestamp())

                image_info = resolve_image_info(parsed, f)

                result.append({
                    "filename": basename,
                    "timestamp": file_dt.strftime("%Y-%m-%d %H:%M:%S"),
                    "time_stamp_utc": time_stamp_utc,
                    "update_time_utc": update_time_utc,
                    "latitude": image_info["latitude"],
                    "longitude": image_info["longitude"],
                    "speed": parsed["speed"],
                    "camera_name": parsed["channel"],
                    "driver_name": image_info["driver_name"],
                    "driver_license": image_info["driver_license"],
                    "image_url": "/image?imei={}&filename={}".format(imei, basename)
                })

        if result:
            break

    logger.info("/images imei=%s: %d thu muc ngay co that, %d file, %d khong parse duoc, "
                "%d ngoai khoang thoi gian -> tra ve %d anh",
                imei, scanned_date_dirs, total_files, len(parse_failed), out_of_range, len(result))
    if parse_failed:
        logger.info("/images: vi du ten file khong parse duoc: %s", parse_failed[:3])

    # Sort camera_name truoc (ASC), sau do sort timestamp theo order_by
    result.sort(key=lambda x: x["camera_name"] or "")
    result.sort(
        key=lambda x: x["timestamp"],
        reverse=(order_by == "desc")
    )

    # Them id cho moi anh (thu tu anh ung voi sap xep)
    for idx, item in enumerate(result, start=1):
        item["id"] = idx

    # Tinh tong so anh
    total_count = len(result)

    # Ap dung phan trang neu co page_size
    if page_size is not None and page_size > 0:
        total_pages = (total_count + page_size - 1) // page_size  # Ceiling division

        # Validate page_no khong vuot qua total_pages
        if page_no > total_pages and total_pages > 0:
            abort(400, f"page_no exceeds total_pages ({total_pages})")

        start_idx = (page_no - 1) * page_size
        end_idx = start_idx + page_size
        result = result[start_idx:end_idx]
    else:
        total_pages = 1 if total_count > 0 else 0

    return jsonify({
        "images": result,
        "count": total_count,
        "page_size": page_size,
        "page_no": page_no,
        "total_pages": total_pages
    })


@app.route("/download-video")
def download_video():
    """
    Download video với tên file được cung cấp.
    Query params:
        - imei: thư mục chứa video (bắt buộc)
        - filename: tên file video cần download (bắt buộc)
    Ví dụ: /download-video?imei=123456789&filename=20231223120000.mp4
    """
    imei = request.args.get("imei")
    filename = request.args.get("filename")
    
    if not imei:
        abort(400, "Missing imei parameter")
    if not filename:
        abort(400, "Missing filename parameter")
    
    # Ngăn chặn path traversal attack
    if ".." in filename or "/" in filename or "\\" in filename:
        abort(400, "Invalid filename")
    
    video_path = os.path.join(BASE_VIDEO_DIR, imei, filename)
    
    if not os.path.isfile(video_path):
        abort(404, "Video file not found")
    
    # Xác định mimetype dựa trên extension
    ext = os.path.splitext(filename)[1].lower()
    mimetype_map = {
        ".mp4": "video/mp4",
        ".avi": "video/x-msvideo",
        ".mkv": "video/x-matroska",
        ".mov": "video/quicktime",
        ".wmv": "video/x-ms-wmv",
        ".flv": "video/x-flv",
        ".webm": "video/webm"
    }
    mimetype = mimetype_map.get(ext, "application/octet-stream")
    
    return send_file(
        video_path, 
        mimetype=mimetype,
        as_attachment=True,
        download_name=filename
    )


@app.route("/debug-scan")
def debug_scan():
    """
    Endpoint chan doan: cho biet server dang nhin vao thu muc nao, thay gi trong do
    va parse duoc ten file hay khong. Khong doc EXIF nen chay rat nhanh.

    Query params:
        - imei: IMEI can kiem tra (tuy chon; khong truyen thi liet ke cac imei tim thay)
        - limit: so muc lay lam vi du moi cap (tuy chon, mac dinh 5)
    Vi du: /debug-scan?imei=0032004B5D
    """
    imei = request.args.get("imei", "").strip()
    limit = request.args.get("limit", type=int, default=5)
    if limit < 1:
        limit = 5

    report = {
        "date_dir_format": DATE_DIR_FORMAT,
        "image_patterns": list(IMAGE_PATTERNS),
        "base_dirs": [],
    }

    for base in BASE_IMAGE_DIRS:
        entry = {"path": base, "exists": os.path.isdir(base)}

        if not entry["exists"]:
            report["base_dirs"].append(entry)
            continue

        try:
            children = sorted(os.listdir(base))
        except OSError as error:
            entry["error"] = str(error)
            report["base_dirs"].append(entry)
            continue

        entry["child_count"] = len(children)
        entry["children_sample"] = children[:limit]

        if imei:
            imei_dir = os.path.join(base, imei)
            entry["imei_dir"] = imei_dir
            entry["imei_dir_exists"] = os.path.isdir(imei_dir)

            if entry["imei_dir_exists"]:
                try:
                    date_dirs = sorted(os.listdir(imei_dir))
                except OSError as error:
                    entry["error"] = str(error)
                    report["base_dirs"].append(entry)
                    continue

                entry["date_dir_count"] = len(date_dirs)
                entry["date_dirs_sample"] = date_dirs[:limit]
                entry["date_dirs"] = []

                for date_dir in date_dirs[:limit]:
                    dir_path = os.path.join(imei_dir, date_dir)
                    if not os.path.isdir(dir_path):
                        entry["date_dirs"].append({"name": date_dir, "is_dir": False})
                        continue

                    matched = image_files_in_dir(dir_path)
                    try:
                        all_entries = sorted(os.listdir(dir_path))
                    except OSError:
                        all_entries = []

                    entry["date_dirs"].append({
                        "name": date_dir,
                        "is_dir": True,
                        "file_count_all": len(all_entries),
                        "file_count_matched_patterns": len(matched),
                        "files_sample": all_entries[:limit],
                        "parse_check": [describe_filename(os.path.basename(f))
                                        for f in sorted(matched)[:limit]],
                    })

        report["base_dirs"].append(entry)

    logger.info("/debug-scan imei=%r -> %s", imei,
                [(b["path"], b.get("exists"), b.get("imei_dir_exists")) for b in report["base_dirs"]])
    return jsonify(report)


@app.route("/lastphoto")
def lastphoto():
    return jsonify({"Status": 200, "Message": "OK", "Data": []})
    """
    Tra ve anh moi nhat theo imei va channel (neu co) theo cau truc LastPhoto.
    Duyet toan bo thu muc ngay ben duoi imei.
    Query params:
      - imeis: imei hoac danh sach imei cach nhau boi dau phay (bat buoc)
      - prefix: ten channel (vi du: chn02) de chi tra ve camera do
    """
    imeis = request.args.get("imeis") or request.args.get("imei")
    channel = request.args.get("prefix", "")

    if not imeis:
        return jsonify({"Status":400, "Message":"imeis parameter required", "Data": []}), 400

    imei_list = [s.strip() for s in imeis.split(",") if s.strip()]
    gmt7 = timezone(timedelta(hours=7))
    photos = []

    for imei in imei_list:
        if is_unsafe_path_part(imei):
            continue

        latest_by_channel = {}
        # Duyet tung base dir, dung lai o base dir dau tien co anh
        for base in BASE_IMAGE_DIRS:
            imei_dir = os.path.join(base, imei)
            if not os.path.isdir(imei_dir):
                continue

            for f in image_files_in_all_dates(imei_dir):
                basename = os.path.basename(f)
                parsed = parse_image_filename(basename, channel)
                if not parsed:
                    continue

                ch = parsed["channel"] or ""
                dt = parsed["datetime"]
                existing = latest_by_channel.get(ch)
                if existing is None or dt > existing["datetime"]:
                    latest_by_channel[ch] = {"file": f, "basename": basename, "datetime": dt, "parsed": parsed}

            if latest_by_channel:
                break

        for ch, info in latest_by_channel.items():
            basename = info["basename"]
            file_dt = info["datetime"]
            parsed = info["parsed"]

            file_dt_gmt7 = file_dt.replace(tzinfo=gmt7)
            timestamp_utc = int(file_dt_gmt7.astimezone(timezone.utc).timestamp())

            image_info = resolve_image_info(parsed, info["file"])
            lat = image_info["latitude"]
            lon = image_info["longitude"]
            lat = lat if lat is not None else 0.0
            lon = lon if lon is not None else 0.0

            driver_name = image_info["driver_name"] or ""
            driver_license = image_info["driver_license"] or ""
            speed = parsed.get("speed") or 0.0

            # camera id extraction: chn02 -> 2, cam1 -> 1
            camera_id = 0
            digits = ''.join([c for c in ch if c.isdigit()])
            if digits:
                try:
                    camera_id = int(digits)
                except ValueError:
                    camera_id = 0

            photos.append({
                "Id": 0,
                "UserId": 0,
                "DeviceId": 0,
                "CameraId": camera_id,
                "TimestampUtc": timestamp_utc,
                "Latitude": lat,
                "Longitude": lon,
                "Address": "",
                "ImageUrl": "/image?imei={}&filename={}".format(imei, basename),
                "CameraName": ch,
                "DeviceImei": imei,
                "DeviceName": "",
                "DriverName": driver_name,
                "DriverLicense": driver_license,
                "Speed": speed
            })

    return jsonify({"Status": 200, "Message": "OK", "Data": photos})


log_configured_dirs()


if __name__ == "__main__":
    app.run(host="0.0.0.0", port=5555)

