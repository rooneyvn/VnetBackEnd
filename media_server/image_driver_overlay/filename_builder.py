"""Dựng tên file ảnh đích.

Format:
    {channel}_{yyyyMMddHHmmss}_{latitude}_{longitude}_{speed}_{driver_name}_{driver_license}.jpg
Ví dụ:
    chn02_20260819230529_21.111109_106.171803_0_bui-xuan-truong_790183169390.jpg

Giá trị nào thiếu (null, rỗng, không tra được) thì ghi "None" — luôn đủ 7 thành
phần để phía đọc (scripts/flask_media_server.py) parse được bằng split("_").
Vì vậy khoảng trắng và dấu "_" trong text đều được đổi thành "-".
"""

import re

from text_utils import to_ascii_safe

NONE_VALUE = "None"
DEST_EXTENSION = ".jpg"
TIMESTAMP_FORMAT = "%Y%m%d%H%M%S"
COORDINATE_DECIMALS = 6

# Mọi ký tự không phải chữ/số/dấu chấm/dấu trừ đều thành "-" để không phá cấu trúc tên file
UNSAFE_CHARS_PATTERN = re.compile(r"[^A-Za-z0-9.-]+")
REPEATED_DASH_PATTERN = re.compile(r"-{2,}")


def format_text(value) -> str:
    """Bỏ dấu tiếng Việt, đổi khoảng trắng và ký tự lạ thành '-'."""
    ascii_text = to_ascii_safe(value or "")
    cleaned = UNSAFE_CHARS_PATTERN.sub("-", ascii_text)
    cleaned = REPEATED_DASH_PATTERN.sub("-", cleaned).strip("-")
    return cleaned or NONE_VALUE


def format_coordinate(value) -> str:
    """Toạ độ làm tròn 6 chữ số thập phân; 0 cũng coi là không có toạ độ."""
    try:
        coordinate = float(value)
    except (TypeError, ValueError):
        return NONE_VALUE
    if coordinate == 0:
        return NONE_VALUE
    return f"{round(coordinate, COORDINATE_DECIMALS):.{COORDINATE_DECIMALS}f}"


def format_speed(value) -> str:
    """Tốc độ ghi dạng số nguyên; 0 là giá trị hợp lệ (xe đang dừng)."""
    try:
        return str(int(round(float(value))))
    except (TypeError, ValueError):
        return NONE_VALUE


def format_timestamp(captured_at_local) -> str:
    if captured_at_local is None:
        return NONE_VALUE
    return captured_at_local.strftime(TIMESTAMP_FORMAT)


def build_image_filename(channel, captured_at_local, latitude, longitude,
                         speed, driver_name, driver_license) -> str:
    """Ghép 7 thành phần theo đúng thứ tự của format đích."""
    parts = [
        format_text(channel),
        format_timestamp(captured_at_local),
        format_coordinate(latitude),
        format_coordinate(longitude),
        format_speed(speed),
        format_text(driver_name),
        format_text(driver_license),
    ]
    return "_".join(parts) + DEST_EXTENSION
