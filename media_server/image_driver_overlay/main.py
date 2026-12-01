"""Ghi thông tin tài xế lên ảnh rồi di chuyển sang folder mới.

Ảnh được gom từ một hoặc nhiều folder nguồn (SOURCE_DIRS trong config.py) về cùng
một folder đích.

Luồng cho mỗi ảnh: parse device_imei + thời điểm chụp từ đường dẫn → tra device_id
từ cache đã preload → lấy ZData gần nhất để có thông tin tài xế → vẽ driver_code +
driver_name lên ảnh và ghi kèm vào EXIF → ghi sang folder đích với tên file mới
→ xóa ảnh gốc. Ảnh không đọc được được cách ly sang CORRUPT_DIR trước khi query DB.
Ảnh không xử lý được (imei không có trong DB, không lấy được imei/timestamp từ đường
dẫn) được chuyển sang SKIP_DIR để không bị quét lại mỗi lượt.

Ảnh đích đổi sang format
{channel}_{yyyyMMddHHmmss}_{latitude}_{longitude}_{speed}_{driver_name}_{driver_license}.jpg
(xem filename_builder.py) và giữ nguyên cấu trúc folder {device_imei}/{yy-MM-dd}/.

Script chạy nền, lặp lại mỗi RUN_INTERVAL_SECONDS giây (mặc định 20s). Nếu một lượt
xử lý chưa xong khi đến giờ chạy tiếp theo, lượt mới bị bỏ qua (không chạy chồng) —
lượt kế tiếp sau đó vẫn được tính từ thời điểm lượt trước kết thúc.
Xem README.md để biết cách cài đặt và cấu hình.
"""

import argparse
import logging
import os
import sys
import time
from dataclasses import dataclass

from atomic_file import move_atomically
from config import ConfigError, load_config
from device_repo import load_device_cache
from exif_gps import read_gps_coordinates
from filename_builder import build_image_filename
from image_editor import (ImageEditError, UnreadableImageError,
                          ensure_readable_image, write_driver_overlay)
from image_scanner import SKIP_RECENT, scan_images
from zdata_repo import ZDataRepository

EXIT_SUCCESS = 0
EXIT_CONFIG_ERROR = 2
EXIT_RUNTIME_ERROR = 3

RUN_INTERVAL_SECONDS = 20

# Lượt đầu sau khi deploy có thể tồn hàng chục nghìn ảnh — log tiến độ để biết script
# vẫn đang chạy chứ không treo
PROGRESS_LOG_EVERY = 1000

# Folder trong SKIP_DIR chứa ảnh không nằm trong folder imei nào
UNKNOWN_IMEI_DIR = "unknown_imei"


@dataclass
class RunStats:
    total_found: int = 0
    edited: int = 0
    moved_without_driver: int = 0
    # Đã chuyển sang SKIP_DIR
    skipped: int = 0
    # Ảnh vừa được ghi, để lượt sau — không chuyển đi đâu
    waiting: int = 0
    unreadable: int = 0
    failed: int = 0

    def summary(self) -> str:
        return (
            f"tong={self.total_found} da_ghi_text={self.edited} "
            f"chuyen_khong_text={self.moved_without_driver} "
            f"bo_qua={self.skipped} cho_upload={self.waiting} "
            f"cach_ly={self.unreadable} loi={self.failed}"
        )


def is_inside(path_real: str, parent_real: str) -> bool:
    """True nếu path_real trùng hoặc nằm trong parent_real (đường dẫn đã realpath)."""
    return path_real == parent_real or path_real.startswith(parent_real + os.sep)


def validate_directories(config) -> str:
    """Trả về thông báo lỗi nếu cấu hình thư mục không an toàn, rỗng nếu hợp lệ."""
    if not config.source_dirs:
        return "chua cau hinh folder nguon nao (SOURCE_DIRS rong)"

    dest_real = os.path.realpath(config.dest_dir)
    corrupt_real = os.path.realpath(config.corrupt_dir)
    skip_real = os.path.realpath(config.skip_dir)
    source_reals = []

    for source_dir in config.source_dirs:
        if not os.path.isdir(source_dir):
            return f"folder nguon khong ton tai: {source_dir}"

        source_real = os.path.realpath(source_dir)

        if source_real == dest_real:
            return (f"folder dich trung folder nguon {source_dir} "
                    "— anh se bi ghi roi xoa mat")

        # Folder đích nằm trong folder nguồn sẽ khiến script quét lại chính ảnh vừa ghi
        if is_inside(dest_real, source_real):
            return f"folder dich nam trong folder nguon {source_dir}: {dest_real}"

        if is_inside(corrupt_real, source_real):
            return (f"folder cach ly trung hoac nam trong folder nguon {source_dir}: "
                    f"{corrupt_real}")

        if is_inside(skip_real, source_real):
            return (f"folder anh bo qua trung hoac nam trong folder nguon {source_dir}: "
                    f"{skip_real}")

        # Hai folder nguồn lồng nhau (hoặc khai báo trùng) sẽ khiến ảnh bị quét hai
        # lần: lượt thứ hai không còn file nên chỉ sinh log lỗi vô nghĩa.
        for other_dir, other_real in source_reals:
            if is_inside(source_real, other_real) or is_inside(other_real, source_real):
                return (f"hai folder nguon trung hoac long nhau: {other_dir} "
                        f"va {source_dir}")

        source_reals.append((source_dir, source_real))

    return ""


def parse_arguments():
    parser = argparse.ArgumentParser(
        description="Ghi thong tin tai xe len anh va di chuyen sang folder moi."
    )
    parser.add_argument(
        "--dry-run", action="store_true",
        help="Chay thu: khong ghi file dich, khong xoa file nguon",
    )
    parser.add_argument(
        "--verbose", action="store_true",
        help="In log chi tiet tung anh",
    )
    parser.add_argument(
        "--once", action="store_true",
        help="Chi chay mot lan roi thoat, khong lap dinh ky",
    )
    parser.add_argument(
        "--interval", type=float, default=RUN_INTERVAL_SECONDS,
        help=f"So giay giua cac lan chay (mac dinh {RUN_INTERVAL_SECONDS}s)",
    )
    return parser.parse_args()


def setup_logging(verbose: bool):
    logging.basicConfig(
        level=logging.DEBUG if verbose else logging.INFO,
        format="%(asctime)s [%(levelname)s] %(message)s",
        datefmt="%Y-%m-%d %H:%M:%S",
    )


def move_without_edit(source_path: str, dest_path: str, dry_run: bool):
    """Chuyển nguyên file, không re-encode — giữ ảnh và EXIF bit-perfect.

    Dùng move_atomically: khác filesystem thì shutil.move copy thẳng vào tên đích, media
    server có thể đọc phải file dở.
    """
    if dry_run:
        return
    os.makedirs(os.path.dirname(dest_path), exist_ok=True)
    move_atomically(source_path, dest_path)


def quarantine_if_unreadable(item, config, dry_run: bool) -> bool:
    """Chuyển ảnh hỏng sang CORRUPT_DIR, giữ nguyên tên file để đối chiếu với camera.

    Để lại folder nguồn thì lượt nào cũng quét, query ZData và log lỗi lại ảnh này.
    Trả về False nếu ảnh đọc được (caller xử lý tiếp như bình thường).
    """
    try:
        ensure_readable_image(item.source_path)
        return False
    except UnreadableImageError as error:
        quarantine_path = os.path.join(config.corrupt_dir, item.relative_path)
        #logging.warning("anh khong doc duoc, chuyen sang folder cach ly %s: %s",
                        #quarantine_path, error)

    move_without_edit(item.source_path, quarantine_path, dry_run)
    return True


def available_path(path: str) -> str:
    """path nếu chưa có file; ngược lại thêm hậu tố .1, .2... trước đuôi file.

    Ảnh unknown_imei của nhiều group dồn chung một folder nên có thể trùng tên —
    không được đè mất ảnh đã chuyển trước đó.
    """
    if not os.path.exists(path):
        return path
    base, extension = os.path.splitext(path)
    index = 1
    while os.path.exists(f"{base}.{index}{extension}"):
        index += 1
    return f"{base}.{index}{extension}"


def move_to_skip_dir(source_path: str, relative_path: str, device_imei: str,
                     config, dry_run: bool) -> str:
    """Chuyển nguyên file sang SKIP_DIR, trả về đường dẫn đích.

    Có imei: giữ cấu trúc {device_imei}/{yy-MM-dd}/{file} như folder nguồn.
    Không có imei: dồn vào {SKIP_DIR}/unknown_imei/{file}.
    """
    if device_imei:
        skip_path = os.path.join(config.skip_dir, relative_path)
    else:
        skip_path = os.path.join(config.skip_dir, UNKNOWN_IMEI_DIR,
                                 os.path.basename(source_path))
    skip_path = available_path(skip_path)
    move_without_edit(source_path, skip_path, dry_run)
    return skip_path


def handle_skipped_image(skipped, config, dry_run: bool, stats: RunStats):
    """Ảnh vừa ghi: để lượt sau. Ảnh không parse được: chuyển sang SKIP_DIR."""
    if skipped.kind == SKIP_RECENT:
        logging.debug("cho lan sau (%s): %s", skipped.reason, skipped.source_path)
        stats.waiting += 1
        return

    try:
        skip_path = move_to_skip_dir(skipped.source_path, skipped.relative_path,
                                     skipped.device_imei, config, dry_run)
    except OSError as error:
        logging.error("khong chuyen duoc anh bo qua %s: %s", skipped.source_path, error)
        stats.failed += 1
        return

    logging.debug("bo qua (%s): %s -> %s", skipped.reason, skipped.source_path, skip_path)
    stats.skipped += 1


def edit_then_move(item, dest_path: str, driver_data, config, dry_run: bool):
    """Ghi text + EXIF sang folder đích, chỉ xóa ảnh nguồn khi ghi thành công."""
    if dry_run:
        return

    write_driver_overlay(
        item.source_path, dest_path, driver_data,
        config.font_path, config.jpeg_quality,
    )
    if not os.path.exists(dest_path):
        raise ImageEditError("file dich khong duoc tao")
    os.remove(item.source_path)


def build_dest_path(item, driver_data, config) -> str:
    """Đường dẫn đích: giữ folder {device_imei}/{yy-MM-dd}/, đổi tên file sang format mới.

    Toạ độ lấy từ EXIF của chính ảnh gốc, tốc độ và thông tin tài xế lấy từ ZData.
    Giá trị nào thiếu thì filename_builder ghi "None".
    """
    latitude, longitude = read_gps_coordinates(item.source_path)
    filename = build_image_filename(
        item.channel,
        item.captured_at_local,
        latitude,
        longitude,
        driver_data.speed,
        driver_data.driver_name,
        driver_data.driver_code,
    )
    return os.path.join(config.dest_dir, item.relative_dir, filename)


def process_image(item, config, device_cache, zdata_repository, dry_run: bool,
                  stats: RunStats):
    """Xử lý một ảnh. Mọi lỗi chỉ ảnh hưởng ảnh đó, file nguồn được giữ nguyên."""
    if quarantine_if_unreadable(item, config, dry_run):
        stats.unreadable += 1
        return

    device_id = device_cache.get_device_id(item.device_imei)
    if device_id <= 0:
        skip_path = move_to_skip_dir(item.source_path, item.relative_path,
                                     item.device_imei, config, dry_run)
        logging.warning("khong tim thay device_id cho imei=%s, chuyen %s -> %s",
                        item.device_imei, item.source_path, skip_path)
        stats.skipped += 1
        return

    driver_data = zdata_repository.get_latest_driver_data(
        device_id, item.timestamp_utc, device_cache
    )
    dest_path = build_dest_path(item, driver_data, config)

    if not driver_data.has_content:
        logging.debug("khong co thong tin tai xe cho %s, chuyen nguyen ban thanh %s",
                      item.source_path, os.path.basename(dest_path))
        move_without_edit(item.source_path, dest_path, dry_run)
        stats.moved_without_driver += 1
        return

    edit_then_move(item, dest_path, driver_data, config, dry_run)
    logging.debug("da ghi [%s | %s] len %s",
                  driver_data.driver_code, driver_data.driver_name,
                  os.path.relpath(dest_path, config.dest_dir))
    stats.edited += 1


def run(config, dry_run: bool) -> RunStats:
    """Preload cache rồi duyệt toàn bộ ảnh trong tất cả folder nguồn."""
    stats = RunStats()

    logging.info("dang preload device tu MySQL...")
    device_cache = load_device_cache(config)
    logging.info("da nap %d device, %d device co data mapping",
                 len(device_cache.device_id_by_imei),
                 len(device_cache.mappings_by_target_device))

    zdata_repository = ZDataRepository(config)
    started_at = time.monotonic()
    try:
        for item, skipped in scan_images(config.source_dirs, config.min_file_age_seconds):
            if skipped is not None:
                handle_skipped_image(skipped, config, dry_run, stats)
                continue

            stats.total_found += 1
            try:
                process_image(item, config, device_cache, zdata_repository, dry_run, stats)
            except (ImageEditError, OSError) as error:
                logging.error("loi xu ly %s: %s", item.source_path, error)
                stats.failed += 1

            if stats.total_found % PROGRESS_LOG_EVERY == 0:
                logging.info("da xu ly %d anh sau %.1fs — %s", stats.total_found,
                             time.monotonic() - started_at, stats.summary())
    finally:
        zdata_repository.close()

    return stats


def run_once_safely(config, dry_run: bool) -> int:
    """Chạy một lượt, log kết quả. Trả về exit code tương ứng nếu lỗi, EXIT_SUCCESS nếu ổn."""
    logging.info("bat dau luot chay")
    started_at = time.monotonic()
    try:
        stats = run(config, dry_run)
    except Exception as error:
        logging.exception("loi khong mong doi trong luot chay sau %.1fs: %s",
                          time.monotonic() - started_at, error)
        return EXIT_RUNTIME_ERROR

    logging.info("hoan thanh luot chay trong %.1fs — %s",
                 time.monotonic() - started_at, stats.summary())
    return EXIT_SUCCESS


def run_forever(config, dry_run: bool, interval_seconds: float) -> int:
    """Lặp lại run_once_safely mỗi interval_seconds giây.

    Không dùng timer đếm cố định: nếu một lượt chạy lâu hơn interval, lượt tiếp theo
    không bị chồng lên — nó chỉ bắt đầu sau khi lượt hiện tại đã xong, đợi thêm phần
    thời gian còn thiếu (nếu có) để giữ nhịp gần đúng interval.
    """
    logging.info("chay dinh ky moi %.0fs (Ctrl+C de dung)", interval_seconds)
    while True:
        started_at = time.monotonic()
        run_once_safely(config, dry_run)
        elapsed = time.monotonic() - started_at
        remaining = interval_seconds - elapsed
        if remaining > 0:
            time.sleep(remaining)
        else:
            logging.warning(
                "luot chay mat %.1fs, vuot interval %.0fs — chay ngay luot tiep theo",
                elapsed, interval_seconds,
            )


def main() -> int:
    arguments = parse_arguments()
    setup_logging(arguments.verbose)

    try:
        config = load_config()
    except ConfigError as error:
        logging.error("cau hinh khong hop le: %s", error)
        return EXIT_CONFIG_ERROR

    directory_error = validate_directories(config)
    if directory_error:
        logging.error("cau hinh thu muc khong hop le: %s", directory_error)
        return EXIT_CONFIG_ERROR

    logging.info("quet %d folder nguon: %s", len(config.source_dirs),
                 ", ".join(config.source_dirs))

    if arguments.dry_run:
        logging.info("che do DRY-RUN: khong ghi va khong xoa bat ky file nao")

    if arguments.once:
        return run_once_safely(config, arguments.dry_run)

    try:
        return run_forever(config, arguments.dry_run, arguments.interval)
    except KeyboardInterrupt:
        logging.info("nhan tin hieu dung, thoat.")
        return EXIT_SUCCESS


if __name__ == "__main__":
    sys.exit(main())
