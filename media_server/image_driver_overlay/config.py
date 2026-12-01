"""Cấu hình và đọc connection string cho script image_driver_overlay."""

import shlex
from dataclasses import dataclass, field
from pathlib import Path
from urllib.parse import urlsplit

CONFIG_FILE_PATH = Path(__file__).resolve().parent / "config.txt"
# Nhiều folder nguồn: ảnh của mọi group được gom về cùng một DEST_DIR. Không xung đột
# vì cấu trúc đích là {device_imei}/{yy-MM-dd}/ mà imei là duy nhất toàn hệ thống.
SOURCE_DIRS = [
    "/data/media/vnet-images/group1",
    "/data/media/vnet-images/group2",
    "/data/media/vnet-images/group3",
    "/data/media/vnet-images/group4",
    "/data/media/vnet-images/group5",
    "/data/media/vnet-images/vnetgps",
    "/data/media/picture"
]
DEST_DIR = "/data/media/images"
# Ảnh hỏng (không đọc được) được cách ly ở đây để không bị quét lại mỗi lượt.
# Suy ra từ DEST_DIR để chỉ cần sửa DEST_DIR khi triển khai lên server khác.
CORRUPT_DIR = DEST_DIR + "_corrupt"
# Ảnh không xử lý được (imei không có trong DB, tên file/đường dẫn không parse được) được
# chuyển ra đây để không bị quét lại mỗi lượt: {SKIP_DIR}/{device_imei}/... hoặc
# {SKIP_DIR}/unknown_imei/ nếu ảnh không nằm trong folder imei nào.
SKIP_DIR = DEST_DIR + "-skip"
FONT_PATH = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
JPEG_QUALITY = 95
MIN_FILE_AGE_SECONDS = 5
DEFAULT_MYSQL_PORT = 3306

MYSQL_CONFIG_KEY = "MYSQL_CONNECTION_STRING"
MONGODB_CONFIG_KEY = "MONGODB_CONNECTION_STRING"
MONGODB_BACKUP_CONFIG_KEY = "MONGODB_BACKUP_CONNECTION_STRING"
REQUIRED_CONFIG_KEYS = (MYSQL_CONFIG_KEY, MONGODB_CONFIG_KEY)

MYSQL_OPTION_ALIASES = {
    "server": "host",
    "host": "host",
    "datasource": "host",
    "address": "host",
    "addr": "host",
    "networkaddress": "host",
    "port": "port",
    "database": "database",
    "initialcatalog": "database",
    "uid": "user",
    "userid": "user",
    "user": "user",
    "username": "user",
    "password": "password",
    "pwd": "password",
    "charset": "charset",
    "characterset": "charset",
}
REQUIRED_MYSQL_OPTIONS = ("host", "database", "user", "password")


class ConfigError(Exception):
    """Cấu hình thiếu hoặc không hợp lệ."""


@dataclass
class Config:
    source_dirs: list = field(default_factory=lambda: list(SOURCE_DIRS))
    dest_dir: str = DEST_DIR
    corrupt_dir: str = CORRUPT_DIR
    skip_dir: str = SKIP_DIR
    mysql_connection_string: str = field(default="", repr=False)
    mongodb_connection_string: str = field(default="", repr=False)
    mongodb_backup_connection_string: str = field(default="", repr=False)
    font_path: str = FONT_PATH
    jpeg_quality: int = JPEG_QUALITY
    min_file_age_seconds: int = MIN_FILE_AGE_SECONDS

    @property
    def has_backup_mongo(self) -> bool:
        return bool(self.mongodb_backup_connection_string)

    @property
    def mysql_connection_options(self) -> dict:
        return parse_mysql_connection_string(self.mysql_connection_string)


def normalize_mysql_key(key: str) -> str:
    """Chuan hoa ten option cua connection string de ho tro alias .NET."""
    return "".join(char for char in key.lower() if char not in " _-")


def split_connection_string(connection_string: str) -> list:
    """Tach cac cap key=value, van ho tro dau cham phay trong gia tri co quote."""
    parser = shlex.shlex(connection_string, posix=True)
    parser.whitespace = ";"
    parser.whitespace_split = True
    parser.commenters = ""
    parser.escape = ""
    try:
        return [part.strip() for part in parser if part.strip()]
    except ValueError as error:
        raise ConfigError("MYSQL_CONNECTION_STRING co gia tri quote chua dong") from error


def read_connection_string_pairs(connection_string: str) -> dict:
    """Doc connection string .NET thanh dict voi key da chuan hoa."""
    pairs = {}
    for part in split_connection_string(connection_string):
        if "=" not in part:
            raise ConfigError("MYSQL_CONNECTION_STRING co thanh phan khong dung key=value")
        key, value = part.split("=", 1)
        normalized_key = normalize_mysql_key(key.strip())
        if not normalized_key:
            raise ConfigError("MYSQL_CONNECTION_STRING co ten option rong")
        pairs[normalized_key] = value.strip()
    return pairs


def apply_mysql_ssl_mode(options: dict, pairs: dict) -> None:
    """Chuyen SslMode cua MySqlConnector .NET sang option gan nhat cua Python."""
    ssl_mode = normalize_mysql_key(pairs.get("sslmode", ""))
    if not ssl_mode:
        return
    if ssl_mode in ("none", "disabled"):
        options["ssl_disabled"] = True
    elif ssl_mode in ("preferred", "required"):
        options["ssl_disabled"] = False
    elif ssl_mode in ("verifyca", "verifyfull"):
        options["ssl_disabled"] = False
        options["ssl_verify_cert"] = True
        options["ssl_verify_identity"] = ssl_mode == "verifyfull"
    else:
        raise ConfigError(f"SslMode khong duoc ho tro: {pairs['sslmode']!r}")


def parse_mysql_connection_string(connection_string: str) -> dict:
    """Chuyen connection string dang config.txt sang kwargs cho mysql.connector."""
    pairs = read_connection_string_pairs(connection_string)
    options = {
        target: pairs[source]
        for source, target in MYSQL_OPTION_ALIASES.items()
        if source in pairs and pairs[source]
    }
    try:
        options["port"] = int(options.get("port", DEFAULT_MYSQL_PORT))
    except ValueError as error:
        raise ConfigError("PORT trong MYSQL_CONNECTION_STRING phai la so nguyen") from error
    if not 1 <= options["port"] <= 65535:
        raise ConfigError("PORT trong MYSQL_CONNECTION_STRING phai nam trong 1..65535")
    missing = [key for key in REQUIRED_MYSQL_OPTIONS if not options.get(key)]
    if missing:
        raise ConfigError(
            "MYSQL_CONNECTION_STRING thieu option: " + ", ".join(missing)
        )
    apply_mysql_ssl_mode(options, pairs)
    return options


def read_config_file(config_path: Path = CONFIG_FILE_PATH) -> dict:
    """Đọc config.txt dạng key=value; chỉ tách tại dấu bằng đầu tiên."""
    if not config_path.is_file():
        raise ConfigError(f"Khong tim thay file cau hinh: {config_path}")
    values = {}
    try:
        config_lines = config_path.read_text(encoding="utf-8-sig").splitlines()
    except (OSError, UnicodeError) as error:
        raise ConfigError(f"Khong doc duoc file cau hinh: {config_path}") from error
    for raw_line in config_lines:
        line = raw_line.strip()
        if not line or line.startswith(("#", ";")) or "=" not in line:
            continue
        key, value = line.split("=", 1)
        values[key.strip()] = value.strip().strip('"')
    missing = [key for key in REQUIRED_CONFIG_KEYS if not values.get(key)]
    if missing:
        raise ConfigError("config.txt thieu key bat buoc: " + ", ".join(missing))
    return values


def validate_mongodb_uri(key: str, connection_string: str) -> None:
    """Đảm bảo MongoDB URI có database ngay trong path."""
    try:
        parsed = urlsplit(connection_string)
    except ValueError as error:
        raise ConfigError(f"{key} khong phai MongoDB URI hop le") from error
    database_name = parsed.path.strip("/")
    if (parsed.scheme not in ("mongodb", "mongodb+srv")
            or not parsed.netloc or not database_name):
        raise ConfigError(f"{key} phai chua database o cuoi URI, vi du /vnet_data")


def load_config(config_path: Path = CONFIG_FILE_PATH) -> Config:
    """Dựng Config từ hằng số trong module và connection string trong config.txt."""
    values = read_config_file(config_path)
    mysql_connection_string = values[MYSQL_CONFIG_KEY]
    mongodb_connection_string = values[MONGODB_CONFIG_KEY]
    mongodb_backup_connection_string = values.get(MONGODB_BACKUP_CONFIG_KEY, "")
    parse_mysql_connection_string(mysql_connection_string)
    validate_mongodb_uri(MONGODB_CONFIG_KEY, mongodb_connection_string)
    if mongodb_backup_connection_string:
        validate_mongodb_uri(MONGODB_BACKUP_CONFIG_KEY, mongodb_backup_connection_string)
    return Config(
        mysql_connection_string=mysql_connection_string,
        mongodb_connection_string=mongodb_connection_string,
        mongodb_backup_connection_string=mongodb_backup_connection_string,
    )
