"""Đọc toạ độ GPS từ EXIF của ảnh gốc.

Toạ độ trong tên file đích lấy từ EXIF của chính ảnh camera (không lấy từ ZData)
— đây là dữ liệu camera burn vào ảnh tại đúng thời điểm chụp.

Dùng piexif thay vì Image.getexif() cho nhất quán với image_editor.py.
"""

import piexif

GPS_NEGATIVE_REFS = ("S", "W")


def to_text(value) -> str:
    """EXIF ref là bytes (b'N'); đổi về str để so sánh."""
    if isinstance(value, bytes):
        return value.decode("ascii", errors="ignore").strip()
    return str(value or "").strip()


def rational_to_float(rational):
    """EXIF lưu số dạng (tử, mẫu). Trả về None nếu mẫu bằng 0 hoặc sai kiểu."""
    try:
        numerator, denominator = rational
        if not denominator:
            return None
        return float(numerator) / float(denominator)
    except (TypeError, ValueError):
        return None


def dms_to_decimal(dms, ref: str):
    """Đổi (độ, phút, giây) của EXIF sang decimal degrees, âm cho S/W."""
    if not dms or len(dms) != 3:
        return None

    parts = [rational_to_float(item) for item in dms]
    if any(part is None for part in parts):
        return None

    degrees, minutes, seconds = parts
    decimal = degrees + minutes / 60.0 + seconds / 3600.0
    if ref.upper() in GPS_NEGATIVE_REFS:
        decimal = -decimal
    return decimal


def read_gps_coordinates(source_path: str):
    """Trả về (latitude, longitude); phần nào không đọc được thì là None."""
    try:
        gps_ifd = piexif.load(source_path).get("GPS") or {}
    except Exception:
        return None, None

    latitude = dms_to_decimal(
        gps_ifd.get(piexif.GPSIFD.GPSLatitude),
        to_text(gps_ifd.get(piexif.GPSIFD.GPSLatitudeRef)),
    )
    longitude = dms_to_decimal(
        gps_ifd.get(piexif.GPSIFD.GPSLongitude),
        to_text(gps_ifd.get(piexif.GPSIFD.GPSLongitudeRef)),
    )
    return latitude, longitude
