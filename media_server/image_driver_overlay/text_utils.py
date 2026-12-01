"""Chuẩn hóa text tiếng Việt về dạng không dấu.

Font DejaVuSans không phủ đủ ký tự tiếng Việt có dấu, và EXIF ImageDescription
theo chuẩn là ASCII — nên cả text vẽ lên ảnh lẫn giá trị ghi vào EXIF đều bỏ dấu.
"""

import unicodedata

# NFD tách được hầu hết dấu thanh nhưng không tách được đ/Đ — phải map riêng
SPECIAL_CHAR_MAP = {
    "đ": "d",  # đ
    "Đ": "D",  # Đ
}


def remove_vietnamese_accents(text: str) -> str:
    """Bỏ toàn bộ dấu tiếng Việt, trả về chuỗi ASCII."""
    if not text:
        return ""

    for source_char, replacement in SPECIAL_CHAR_MAP.items():
        text = text.replace(source_char, replacement)

    decomposed = unicodedata.normalize("NFD", text)
    without_marks = "".join(
        char for char in decomposed if not unicodedata.combining(char)
    )
    return unicodedata.normalize("NFC", without_marks)


def to_ascii_safe(text: str) -> str:
    """Bỏ dấu rồi loại nốt ký tự ngoài ASCII còn sót lại."""
    stripped = remove_vietnamese_accents(text)
    return stripped.encode("ascii", errors="ignore").decode("ascii").strip()
