"""Quét folder ảnh nguồn và parse device_imei + thời điểm chụp từ đường dẫn.

Cấu trúc đường dẫn kỳ vọng:
    {source_dir}/{device_imei}/{yy-MM-dd}/{prefix}_{yyMMdd-HHmmss}_..._....jpeg
Ví dụ:
    /home/vnetgps/picture/00320029B8/26-03-03/chn01_260303-200548_2_2_572653580.jpeg

Có thể quét nhiều folder nguồn cùng lúc (xem SOURCE_DIRS trong config.py); đường dẫn
tương đối của mỗi ảnh luôn tính theo đúng folder nguồn chứa nó, nên ảnh từ các group
khác nhau vẫn cho ra cùng cấu trúc đích {device_imei}/{yy-MM-dd}/.

Một số device/server FTP đẩy ảnh lồng thêm folder "picture" bên trong folder nguồn.
Mỗi folder nguồn a/b/c vì vậy được quét thành 3 gốc: a/b/c, a/b/c/picture,
a/b/c/picture/picture — imei luôn lấy theo gốc gần nhất chứa ảnh, folder đích vẫn là
{device_imei}/{yy-MM-dd}/.
"""

import os
import re
import time
from dataclasses import dataclass
from datetime import datetime, timedelta, timezone

# Toàn hệ thống dùng giờ VN (UTC+7) — xem .ai/instructions/architecture.md
VN_TIMEZONE = timezone(timedelta(hours=7))

# Chỉ xử lý JPEG: ảnh camera đều là .jpeg, và EXIF ImageDescription chỉ ghi được cho JPEG.
# Định dạng khác bị bỏ qua thay vì lưu nhầm nội dung JPEG dưới đuôi file cũ.
IMAGE_EXTENSIONS = (".jpg", ".jpeg")

# Khối yyMMdd-HHmmss nằm giữa các dấu gạch dưới của tên file
TIMESTAMP_PATTERN = re.compile(r"(\d{6}-\d{6})")
TIMESTAMP_FORMAT = "%y%m%d-%H%M%S"

# Channel là thành phần đầu tiên của tên file, trước dấu gạch dưới: chn01, chn02...
CHANNEL_SEPARATOR = "_"

# Folder lồng thêm trong folder nguồn: a/b/c -> a/b/c/picture -> a/b/c/picture/picture
NESTED_SOURCE_DIR_NAME = "picture"
NESTED_SOURCE_DEPTH = 2

# Lý do bỏ qua ảnh khi quét
# - SKIP_RECENT: file vừa được ghi, có thể đang upload dở — giữ nguyên, lượt sau xử lý
# - SKIP_UNPARSABLE: không lấy được imei (file không nằm trong folder imei) hoặc
#   timestamp từ tên file — lượt nào cũng sẽ lỗi lại, caller chuyển sang SKIP_DIR
SKIP_RECENT = "recent"
SKIP_UNPARSABLE = "unparsable"


@dataclass
class ImageItem:
    """Một ảnh đã parse được đầy đủ thông tin cần thiết để tra ZData."""

    source_path: str = ""
    relative_path: str = ""
    relative_dir: str = ""
    device_imei: str = ""
    channel: str = ""
    timestamp_utc: int = 0
    captured_at_local: datetime = None


@dataclass
class SkippedImage:
    """Một ảnh bị bỏ qua lúc quét, kèm đủ thông tin để caller quyết định chuyển đi đâu."""

    source_path: str = ""
    # Tính từ gốc quét: {device_imei}/{yy-MM-dd}/{file} hoặc chỉ {file} nếu thiếu folder imei
    relative_path: str = ""
    # Rỗng khi file nằm ngay trong gốc quét — không xác định được imei
    device_imei: str = ""
    kind: str = ""
    reason: str = ""


def parse_timestamp_utc(basename: str) -> int:
    """Trích yyMMdd-HHmmss từ tên file (giờ UTC+7) và đổi sang Unix UTC.

    Trả về 0 nếu tên file không chứa khối timestamp hợp lệ.
    """
    match = TIMESTAMP_PATTERN.search(basename)
    if not match:
        return 0
    try:
        local_dt = datetime.strptime(match.group(1), TIMESTAMP_FORMAT)
    except ValueError:
        return 0
    return int(local_dt.replace(tzinfo=VN_TIMEZONE).timestamp())


def parse_channel(basename: str) -> str:
    """Channel nằm ở đầu tên file (chn01, chn02...). Rỗng nếu tên file không có."""
    if CHANNEL_SEPARATOR not in basename:
        return ""
    return basename.split(CHANNEL_SEPARATOR, 1)[0].strip()


def is_image_file(filename: str) -> bool:
    return filename.lower().endswith(IMAGE_EXTENSIONS)


def is_recently_modified(file_path: str, min_age_seconds: int) -> bool:
    """True nếu file vừa được ghi gần đây — có thể camera còn đang upload dở."""
    if min_age_seconds <= 0:
        return False
    try:
        return (time.time() - os.path.getmtime(file_path)) < min_age_seconds
    except OSError:
        return True


def build_image_item(source_dir: str, file_path: str) -> ImageItem:
    """Dựng ImageItem từ đường dẫn file. Trả về None nếu không parse được."""
    relative_path = os.path.relpath(file_path, source_dir)
    parts = relative_path.replace("\\", "/").split("/")
    # Không cần bỏ cấp "picture" ở đây: scan_source_dir không đi vào folder đó,
    # nó được quét như một gốc riêng (xem expand_source_dir)
    if len(parts) < 2:
        return None

    device_imei = parts[0].strip()
    basename = os.path.basename(file_path)
    timestamp_utc = parse_timestamp_utc(basename)
    if not device_imei or timestamp_utc <= 0:
        return None

    captured_at_local = datetime.fromtimestamp(timestamp_utc, VN_TIMEZONE)
    return ImageItem(
        source_path=file_path,
        relative_path=relative_path,
        # Folder đích giữ nguyên cấu trúc {device_imei}/{yy-MM-dd}/ của folder nguồn,
        # chỉ tên file là đổi sang format mới
        relative_dir=os.path.dirname(relative_path),
        device_imei=device_imei,
        channel=parse_channel(basename),
        timestamp_utc=timestamp_utc,
        captured_at_local=captured_at_local,
    )


def expand_source_dir(source_dir: str) -> list:
    """Các gốc cần quét của một folder nguồn: chính nó và các tầng "picture" lồng bên trong."""
    roots = [source_dir]
    current_dir = source_dir
    for _ in range(NESTED_SOURCE_DEPTH):
        current_dir = os.path.join(current_dir, NESTED_SOURCE_DIR_NAME)
        roots.append(current_dir)
    return roots


def build_skipped_image(source_dir: str, file_path: str, kind: str, reason: str) -> SkippedImage:
    relative_path = os.path.relpath(file_path, source_dir)
    parts = relative_path.replace("\\", "/").split("/")
    return SkippedImage(
        source_path=file_path,
        relative_path=relative_path,
        device_imei=parts[0].strip() if len(parts) >= 2 else "",
        kind=kind,
        reason=reason,
    )


def scan_source_dir(source_dir: str, min_age_seconds: int):
    """Duyệt đệ quy một gốc quét, yield (image_item, skipped_image).

    Đúng một trong hai giá trị khác None: image_item khi ảnh hợp lệ, skipped_image
    (SkippedImage) khi ảnh bị bỏ qua.
    Folder "picture" ngay dưới gốc không được duyệt ở đây: nó là gốc quét tầng sau,
    nếu duyệt chung thì "picture" bị hiểu nhầm là imei. Folder không tồn tại thì
    os.walk không yield gì — tầng "picture" là tùy chọn.
    """
    for current_dir, sub_dirs, filenames in os.walk(source_dir):
        if current_dir == source_dir and NESTED_SOURCE_DIR_NAME in sub_dirs:
            sub_dirs.remove(NESTED_SOURCE_DIR_NAME)

        for filename in sorted(filenames):
            if not is_image_file(filename):
                continue

            file_path = os.path.join(current_dir, filename)
            if is_recently_modified(file_path, min_age_seconds):
                yield None, build_skipped_image(
                    source_dir, file_path, SKIP_RECENT,
                    f"anh vua duoc ghi duoi {min_age_seconds}s",
                )
                continue

            item = build_image_item(source_dir, file_path)
            if item is None:
                yield None, build_skipped_image(
                    source_dir, file_path, SKIP_UNPARSABLE,
                    "khong parse duoc imei/timestamp",
                )
                continue

            yield item, None


def scan_images(source_dirs, min_age_seconds: int):
    """Duyệt lần lượt từng folder trong source_dirs (kèm các tầng "picture" lồng bên
    trong), yield (image_item, skipped_image) — xem scan_source_dir.

    Nhận một chuỗi đơn lẻ cũng được — coi như danh sách một phần tử.
    """
    if isinstance(source_dirs, str):
        source_dirs = [source_dirs]
    for source_dir in source_dirs:
        for scan_root in expand_source_dir(source_dir):
            yield from scan_source_dir(scan_root, min_age_seconds)
