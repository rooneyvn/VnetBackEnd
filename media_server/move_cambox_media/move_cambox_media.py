#!/usr/bin/env python3

import os
import re
import errno
import argparse
import time
import shutil
import filecmp
import logging
import threading
from datetime import datetime, date, timedelta

ROOT_DIR = "/data/media/qcvn-images"

# Thư mục đích: ảnh được đổ vào {DEST_ROOT_DIR}/{imei}/{yy-mm-dd}/.
# None = sắp xếp tại chỗ ngay trong ROOT_DIR như trước.
# Có thể ghi đè bằng tham số --dest-dir khi chạy.
DEST_ROOT_DIR = "/data/media/images"

# Ổ thứ 2: thư mục ngày {DEST_ROOT_DIR}/{imei}/{yy-mm-dd}/ cũ hơn ARCHIVE_AFTER_DAYS ngày
# được chuyển sang {ARCHIVE_ROOT_DIR}/{imei}/{yy-mm-dd}/ vì ổ chính chỉ chứa được ~20 ngày ảnh.
# Thư mục phải được tạo sẵn — script không tự tạo để tránh ghi nhầm vào ổ hệ thống khi ổ 2 chưa mount.
# None = không chuyển ổ. Có thể ghi đè bằng tham số --archive-dir.
ARCHIVE_ROOT_DIR = "/data/media1/images"
ARCHIVE_AFTER_DAYS = 15

# Xóa thư mục ngày cũ hơn số ngày này trên cả hai ổ. 0 = không xóa.
RETENTION_DAYS = 30

# Tuổi ảnh tính theo ngày nên archive/retention chỉ cần chạy thưa
ARCHIVE_INTERVAL_SECONDS = 3600

# Đuôi file tạm khi copy sang filesystem khác — không phải .jpg nên
# media server không liệt kê ảnh đang copy dở
TEMP_FILE_SUFFIX = ".moving"

# Không xử lý file vừa được ghi trong vòng X giây.
# Tránh move file trong lúc FTP vẫn đang upload.
# Ngoài ra file chỉ được move khi size + mtime giữ nguyên qua hai lần quét
# liên tiếp (cách nhau SCAN_INTERVAL_SECONDS) — upload chậm/ngắt quãng làm
# mtime cũ nhưng size vẫn đang tăng sẽ không bị move dở.
MIN_FILE_AGE_SECONDS = 20

# Chu kỳ quét
SCAN_INTERVAL_SECONDS = 10

# Cùng một thư mục imei đang chứa hai format tên file.
#
# Format hiện tại:
# chn02_20260819230529_21.111109_106.171803_...
# Lấy chuỗi 14 số ngay sau dấu "_" đầu tiên.
FILE_PATTERN = re.compile(r"^[^_]+_(\d{14})_")
FILE_TIMESTAMP_FORMAT = "%Y%m%d%H%M%S"

# Format cũ, chỉ có 12 số và không có dấu "_":
# 202301231200.jpg
OLD_FILE_PATTERN = re.compile(r"^(\d{12})$")
OLD_FILE_TIMESTAMP_FORMAT = "%Y%m%d%H%M"

IMAGE_EXTENSIONS = (".jpg", ".jpeg")

# Ví dụ: 20260819230529 => 26-08-19
DATE_FOLDER_FORMAT = "%y-%m-%d"

# Log nằm cạnh script, không phụ thuộc thư mục hiện hành lúc cron/systemd gọi
LOG_DIR = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "logs"
)
LOG_DATE_FORMAT = "%Y%m%d"
CONSOLE_TIME_FORMAT = "%Y-%m-%d %H:%M:%S"
LOG_FORMAT = "%(asctime)s [%(levelname)s] %(message)s"


class DailyFileHandler(logging.FileHandler):
    """
    Ghi log vào logs/yyyyMMdd.log, tự chuyển sang file mới khi qua ngày.

    Không dùng TimedRotatingFileHandler vì handler đó giữ một tên file cố định
    rồi đổi tên bản cũ thành <tên>.YYYY-MM-DD — không ra đúng tên yyyyMMdd.log.
    Script chạy liên tục nên phải tự vượt qua được mốc nửa đêm, không thể dựa
    vào việc restart để đổi tên file.
    """

    def __init__(self, log_dir):
        self.log_dir = log_dir
        self.current_date = self.today()

        os.makedirs(log_dir, exist_ok=True)

        logging.FileHandler.__init__(
            self,
            self.current_log_path(),
            encoding="utf-8"
        )

    def today(self):
        return datetime.now().strftime(LOG_DATE_FORMAT)

    def current_log_path(self):
        return os.path.join(
            self.log_dir,
            self.current_date + ".log"
        )

    def emit(self, record):
        if self.today() != self.current_date:
            self.switch_to_today()

        logging.FileHandler.emit(self, record)

    def switch_to_today(self):
        self.acquire()

        try:
            self.current_date = self.today()

            if self.stream:
                self.stream.close()
                self.stream = None

            self.baseFilename = os.path.abspath(self.current_log_path())
            self.stream = self._open()

        finally:
            self.release()


class ScanStats:
    """Thống kê một lần quét — in ra console cuối mỗi interval."""

    def __init__(self):
        self.started_at = time.monotonic()
        self.devices_scanned = 0
        # imei -> số ảnh đã chuyển
        self.moved_by_device = {}
        # File chưa move vì có thể vẫn đang upload (mới, rỗng, size/mtime còn đổi)
        self.waiting = 0
        # Ảnh thiết bị upload lại, đích đã có bản giống hệt — đã xóa ở nguồn
        self.duplicates = 0
        self.failed = 0

    def add_moved(self, device_name):
        self.moved_by_device[device_name] = self.moved_by_device.get(device_name, 0) + 1

    def summary(self):
        return "Moved %d images of %d/%d devices | waiting %d | duplicates %d | failed %d | %.2fs" % (
            sum(self.moved_by_device.values()),
            len(self.moved_by_device),
            self.devices_scanned,
            self.waiting,
            self.duplicates,
            self.failed,
            time.monotonic() - self.started_at
        )


class ArchiveStats:
    """Thống kê một lượt archive + retention — in ra console cuối mỗi lượt."""

    def __init__(self):
        self.started_at = time.monotonic()
        self.archived = 0
        # Ảnh đã có bản giống hệt ở ổ 2 — đã xóa ở ổ chính
        self.duplicates = 0
        self.expired_folders = 0
        self.failed = 0

    def summary(self):
        return "Archived %d images | duplicates %d | expired %d date folders | failed %d | %.2fs" % (
            self.archived,
            self.duplicates,
            self.expired_folders,
            self.failed,
            time.monotonic() - self.started_at
        )


def report_scan(stats):
    summary = stats.summary()

    # Log file chỉ ghi file; console (stdout, journald khi chạy bằng systemd)
    # chỉ nhận dòng tổng kết này để không bị ngập bởi từng dòng "Moved:"
    print(
        "%s %s" % (datetime.now().strftime(CONSOLE_TIME_FORMAT), summary),
        flush=True
    )
    logging.info("Scan summary: %s", summary)


def setup_logging():
    handler = DailyFileHandler(LOG_DIR)
    handler.setFormatter(logging.Formatter(LOG_FORMAT))

    root_logger = logging.getLogger()
    root_logger.setLevel(logging.INFO)
    root_logger.addHandler(handler)


def parse_image_time(filename):
    """
    Thời điểm chụp lấy từ tên file, None nếu không khớp format nào.

    Hỗ trợ cả hai format đang cùng tồn tại trong một thư mục imei:
        chn02_20260819230529_...jpg  — format hiện tại
        202301231200.jpg             — format cũ
    """

    match = FILE_PATTERN.match(filename)

    if match:
        return to_datetime(
            match.group(1),
            FILE_TIMESTAMP_FORMAT
        )

    name_without_extension = os.path.splitext(filename)[0]

    match = OLD_FILE_PATTERN.match(name_without_extension)

    if match:
        return to_datetime(
            match.group(1),
            OLD_FILE_TIMESTAMP_FORMAT
        )

    return None


def to_datetime(timestamp_text, timestamp_format):
    try:
        return datetime.strptime(timestamp_text, timestamp_format)
    except ValueError:
        return None


def file_signature(stat):
    """Size + mtime (ns): đổi khi FTP còn ghi thêm dữ liệu vào file."""

    return (stat.st_size, stat.st_mtime_ns)


def move_file(source, destination, signature):
    """
    Trả False (không move) nếu file nguồn đã thay đổi so với signature —
    nghĩa là FTP vẫn đang ghi, để lần quét sau xử lý.

    Cùng filesystem: rename, atomic.

    Khác filesystem (đĩa khác, mount khác): rename báo EXDEV. Khi đó copy sang
    file tạm cạnh đích rồi os.replace — ảnh chỉ xuất hiện ở đích khi đã copy
    đủ. Nếu script chết giữa chừng thì chỉ còn file tạm, file nguồn vẫn nguyên
    nên lần quét sau làm lại được.
    """

    # Kiểm tra lại ngay trước khi move: thu hẹp khoảng hở từ lúc quét đến lúc move
    if file_signature(os.stat(source)) != signature:
        return False

    try:
        os.rename(source, destination)
        return True
    except OSError as e:
        if e.errno != errno.EXDEV:
            raise

    temp_destination = destination + TEMP_FILE_SUFFIX

    try:
        shutil.copy2(source, temp_destination)

        # Copy mất thời gian — nếu nguồn bị ghi thêm trong lúc copy thì bản
        # copy không đủ, bỏ bản tạm và giữ nguồn cho lần quét sau
        copied_size = os.path.getsize(temp_destination)

        if file_signature(os.stat(source)) != signature or copied_size != signature[0]:
            remove_quietly(temp_destination)
            return False

        os.replace(temp_destination, destination)
    except BaseException:
        remove_quietly(temp_destination)
        raise

    os.remove(source)
    return True


def remove_duplicate_source(source, destination, signature):
    """
    Thiết bị upload lại ảnh đã có ở đích: xóa bản ở nguồn nếu bản ở đích cùng
    size và nội dung giống hệt, để file không bị kẹt lại và quét lại mỗi lượt.

    Trả về:
        "removed"   — đã xóa nguồn
        "changed"   — nguồn đổi so với signature (FTP vẫn đang ghi), để lần sau
        "different" — cùng tên nhưng khác nội dung, giữ nguyên cả hai
    """

    if file_signature(os.stat(source)) != signature:
        return "changed"

    # Ảnh ở đích phải cùng size với nguồn mới được coi là trùng
    if os.path.getsize(destination) != signature[0]:
        return "different"

    # shallow=False: so từng byte — size bằng nhau chưa đủ để chắc là cùng ảnh
    if not filecmp.cmp(source, destination, shallow=False):
        return "different"

    os.remove(source)
    return "removed"


def remove_quietly(path):
    try:
        os.remove(path)
    except OSError:
        pass


def process_device_folder(device_path, dest_device_path, previous_signatures, current_signatures, stats):
    """
    Chỉ xử lý file nằm trực tiếp trong:
        {ROOT_DIR}/{imei}/

    Không đi xuống các folder ngày đã tạo.
    Ảnh được chuyển vào {dest_device_path}/{yy-mm-dd}/.

    previous_signatures: size + mtime của file ở lần quét trước.
    current_signatures: ghi lại size + mtime lần quét này cho lần sau so sánh.
    stats: cộng dồn số ảnh đã chuyển / đang chờ / lỗi của lần quét.
    """

    device_name = os.path.basename(device_path)

    try:
        entries = os.scandir(device_path)
    except (PermissionError, FileNotFoundError) as e:
        logging.error("Cannot scan %s: %s", device_path, e)
        return

    stats.devices_scanned += 1

    with entries:
        for entry in entries:

            # Bỏ qua folder ngày và các directory khác
            if not entry.is_file(follow_symlinks=False):
                continue

            filename = entry.name

            # Chỉ xử lý JPG/JPEG
            if not filename.lower().endswith(IMAGE_EXTENSIONS):
                continue

            image_time = parse_image_time(filename)

            if image_time is None:
                logging.warning(
                    "Invalid filename format: %s",
                    entry.path
                )
                continue

            # -------------------------------------------
            # Tránh xử lý file đang được FTP upload
            # -------------------------------------------

            try:
                stat = entry.stat(follow_symlinks=False)
            except FileNotFoundError:
                continue

            source = entry.path
            signature = file_signature(stat)
            current_signatures[source] = signature

            # File rỗng: FTP mới tạo, chưa đẩy dữ liệu
            if stat.st_size == 0:
                stats.waiting += 1
                continue

            file_age = time.time() - stat.st_mtime

            if file_age < MIN_FILE_AGE_SECONDS:
                stats.waiting += 1
                continue

            # Lần đầu thấy file, hoặc size/mtime khác lần quét trước:
            # có thể vẫn đang được đẩy lên — chờ lần quét sau
            if previous_signatures.get(source) != signature:
                stats.waiting += 1
                continue

            date_folder = image_time.strftime(DATE_FOLDER_FORMAT)

            destination_dir = os.path.join(
                dest_device_path,
                date_folder
            )

            try:
                os.makedirs(
                    destination_dir,
                    exist_ok=True
                )
            except OSError as e:
                logging.error(
                    "Cannot create folder %s: %s",
                    destination_dir,
                    e
                )
                stats.failed += 1
                continue

            destination = os.path.join(
                destination_dir,
                filename
            )

            # Không overwrite nếu file đã tồn tại. Thiết bị upload lại ảnh
            # đã có ở đích thì xóa bản ở nguồn
            if os.path.exists(destination):
                try:
                    result = remove_duplicate_source(source, destination, signature)

                except FileNotFoundError:
                    continue

                except OSError as e:
                    logging.error(
                        "Cannot remove duplicate %s: %s",
                        source,
                        e
                    )
                    stats.failed += 1
                    continue

                if result == "removed":
                    stats.duplicates += 1
                    logging.info(
                        "Duplicate removed: %s (already at %s)",
                        source,
                        destination
                    )
                elif result == "changed":
                    stats.waiting += 1
                else:
                    logging.warning(
                        "Destination already exists with different content: %s -> %s",
                        source,
                        destination
                    )
                    stats.failed += 1

                continue

            try:
                if not move_file(source, destination, signature):
                    logging.info(
                        "File still being uploaded, retry later: %s",
                        source
                    )
                    stats.waiting += 1
                    continue

                stats.add_moved(device_name)

                logging.info(
                    "Moved: %s -> %s",
                    source,
                    destination
                )

            except FileNotFoundError:
                # Có thể process khác hoặc FTP đã thay đổi file
                continue

            except Exception as e:
                logging.error(
                    "Move failed %s -> %s: %s",
                    source,
                    destination,
                    e
                )
                stats.failed += 1


def scan(root_dir, dest_root_dir, previous_signatures, current_signatures, stats):
    if not os.path.isdir(root_dir):
        logging.error(
            "Root directory does not exist: %s",
            root_dir
        )
        return

    try:
        devices = os.scandir(root_dir)
    except Exception as e:
        logging.error(
            "Cannot scan root directory: %s",
            e
        )
        return

    with devices:
        for device in devices:

            if not device.is_dir(follow_symlinks=False):
                continue

            process_device_folder(
                device.path,
                os.path.join(dest_root_dir, device.name),
                previous_signatures,
                current_signatures,
                stats
            )


def parse_date_folder(name):
    try:
        return datetime.strptime(name, DATE_FOLDER_FORMAT).date()
    except ValueError:
        return None


def list_subdirs(path):
    try:
        with os.scandir(path) as entries:
            return [entry for entry in entries if entry.is_dir(follow_symlinks=False)]
    except OSError as e:
        logging.error("Cannot scan %s: %s", path, e)
        return []


def iter_date_folders(root_dir):
    """
    (imei, ngày, DirEntry) của mọi thư mục {root_dir}/{imei}/{yy-mm-dd}/, mỗi imei cũ nhất trước.
    Bỏ qua thư mục tên không đúng format ngày.
    """

    for device in list_subdirs(root_dir):
        date_folders = []

        for date_entry in list_subdirs(device.path):
            folder_date = parse_date_folder(date_entry.name)

            if folder_date is not None:
                date_folders.append((folder_date, date_entry))

        date_folders.sort(key=lambda item: item[0])

        for folder_date, date_entry in date_folders:
            yield device.name, folder_date, date_entry


def remove_expired_folders(root_dir, retention_cutoff, stats):
    for _, folder_date, date_entry in iter_date_folders(root_dir):
        if folder_date >= retention_cutoff:
            continue

        try:
            shutil.rmtree(date_entry.path)
            stats.expired_folders += 1
            logging.info("Expired folder removed: %s", date_entry.path)
        except OSError as e:
            logging.error("Cannot remove expired folder %s: %s", date_entry.path, e)
            stats.failed += 1


def archive_file(source, destination, stats):
    try:
        signature = file_signature(os.stat(source))

        if os.path.exists(destination):
            result = remove_duplicate_source(source, destination, signature)

            if result == "removed":
                stats.duplicates += 1
                logging.info("Duplicate removed: %s (already at %s)", source, destination)
            elif result == "different":
                logging.warning(
                    "Archive already has different content: %s -> %s",
                    source,
                    destination
                )
                stats.failed += 1

            # "changed": file vừa bị ghi lại — để lượt sau
            return

        if move_file(source, destination, signature):
            stats.archived += 1
            logging.info("Archived: %s -> %s", source, destination)

    except FileNotFoundError:
        # Tiến trình khác vừa xóa/chuyển file
        return

    except OSError as e:
        # Ổ 2 đầy thì mọi file sau cũng lỗi — dừng cả lượt thay vì ghi hàng nghìn dòng lỗi
        if e.errno == errno.ENOSPC:
            raise

        logging.error("Archive failed %s -> %s: %s", source, destination, e)
        stats.failed += 1


def archive_date_folder(source_dir, dest_dir, stats):
    """
    Chuyển từng ảnh — hai ổ khác filesystem nên không rename được cả thư mục.
    move_file copy ra file tạm rồi mới xóa nguồn: ảnh luôn có ở ít nhất một ổ,
    media server đọc cả hai ổ nên không lúc nào mất ảnh.
    """

    try:
        os.makedirs(dest_dir, exist_ok=True)

        with os.scandir(source_dir) as entries:
            images = [
                entry for entry in entries
                if entry.is_file(follow_symlinks=False)
                and entry.name.lower().endswith(IMAGE_EXTENSIONS)
            ]
    except OSError as e:
        logging.error("Cannot archive %s -> %s: %s", source_dir, dest_dir, e)
        stats.failed += 1
        return

    for entry in images:
        archive_file(entry.path, os.path.join(dest_dir, entry.name), stats)

    try:
        os.rmdir(source_dir)
    except OSError:
        # Còn file chưa chuyển được (lỗi, file tạm đang ghi...) — lượt sau thử lại
        pass


def is_archive_root_usable(primary_root, archive_root):
    if not os.path.isdir(archive_root):
        logging.error("Archive directory does not exist (second disk not mounted?): %s", archive_root)
        return False

    # Cùng ổ với ổ chính (vd ổ 2 chưa mount) thì chuyển chỉ tốn IO, không giải phóng được chỗ
    if os.stat(archive_root).st_dev == os.stat(primary_root).st_dev:
        logging.error("Archive directory is on the same disk as %s, skip archiving: %s", primary_root, archive_root)
        return False

    return True


def run_archive(primary_root, archive_root, archive_after_days, retention_days, stats):
    """Xóa phần quá hạn trước để giải phóng chỗ, rồi mới chuyển ảnh cũ sang ổ 2."""

    today = date.today()

    if retention_days > 0:
        retention_cutoff = today - timedelta(days=retention_days)

        for root_dir in (primary_root, archive_root):
            if root_dir and os.path.isdir(root_dir):
                remove_expired_folders(root_dir, retention_cutoff, stats)

    if not archive_root or not is_archive_root_usable(primary_root, archive_root):
        return

    archive_cutoff = today - timedelta(days=archive_after_days)

    for device_name, folder_date, date_entry in iter_date_folders(primary_root):
        if folder_date >= archive_cutoff:
            continue

        archive_date_folder(
            date_entry.path,
            os.path.join(archive_root, device_name, date_entry.name),
            stats
        )


def archive_loop(primary_root, archive_root, archive_after_days, retention_days):
    while True:
        stats = ArchiveStats()

        try:
            run_archive(primary_root, archive_root, archive_after_days, retention_days, stats)

        except Exception:
            logging.exception("Unexpected error while archiving")

        summary = stats.summary()
        print(
            "%s Archive: %s" % (datetime.now().strftime(CONSOLE_TIME_FORMAT), summary),
            flush=True
        )
        logging.info("Archive summary: %s", summary)

        time.sleep(ARCHIVE_INTERVAL_SECONDS)


def parse_args():
    parser = argparse.ArgumentParser(
        description="Chuyển ảnh Cambox từ {source}/{imei}/ vào {dest}/{imei}/{yy-mm-dd}/"
    )
    parser.add_argument(
        "--source-dir",
        default=ROOT_DIR,
        help="Thư mục FTP upload ảnh (mặc định: %(default)s)"
    )
    parser.add_argument(
        "--dest-dir",
        default=DEST_ROOT_DIR,
        help="Thư mục đích; bỏ trống = sắp xếp tại chỗ trong --source-dir"
    )
    parser.add_argument(
        "--archive-dir",
        default=ARCHIVE_ROOT_DIR,
        help="Ổ thứ 2 nhận thư mục ngày cũ (mặc định: %(default)s); bỏ trống = không chuyển ổ"
    )
    parser.add_argument(
        "--archive-after-days",
        type=int,
        default=ARCHIVE_AFTER_DAYS,
        help="Chuyển thư mục ngày cũ hơn số ngày này sang --archive-dir (mặc định: %(default)s)"
    )
    parser.add_argument(
        "--retention-days",
        type=int,
        default=RETENTION_DAYS,
        help="Xóa thư mục ngày cũ hơn số ngày này trên cả hai ổ; 0 = không xóa (mặc định: %(default)s)"
    )
    return parser.parse_args()


def main():

    args = parse_args()
    root_dir = os.path.abspath(args.source_dir)
    dest_root_dir = os.path.abspath(args.dest_dir or root_dir)
    archive_root_dir = os.path.abspath(args.archive_dir) if args.archive_dir else None

    setup_logging()

    logging.info(
        "QCVN image sorter started — root=%s dest=%s archive=%s (after %d days) retention=%d days log=%s",
        root_dir,
        dest_root_dir,
        archive_root_dir,
        args.archive_after_days,
        args.retention_days,
        LOG_DIR
    )

    # Lượt archive đầu chép nhiều GB sang ổ khác — chạy thread riêng để không chặn việc xếp ảnh FTP
    if archive_root_dir or args.retention_days > 0:
        threading.Thread(
            target=archive_loop,
            args=(dest_root_dir, archive_root_dir, args.archive_after_days, args.retention_days),
            name="archiver",
            daemon=True
        ).start()

    # Chỉ giữ signature của file còn thấy ở lần quét gần nhất —
    # file đã move/xóa tự rơi khỏi dict, bộ nhớ không tăng dần
    previous_signatures = {}

    while True:

        current_signatures = {}
        stats = ScanStats()

        try:
            scan(root_dir, dest_root_dir, previous_signatures, current_signatures, stats)

        except Exception:
            # Không để service chết chỉ vì một lỗi ngoài dự kiến
            logging.exception(
                "Unexpected error while scanning"
            )

        # Vẫn báo cáo khi scan lỗi giữa chừng — số liệu là phần đã xử lý được
        report_scan(stats)

        previous_signatures = current_signatures

        time.sleep(SCAN_INTERVAL_SECONDS)


if __name__ == "__main__":
    main()