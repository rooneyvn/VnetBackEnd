"""Vẽ thông tin tài xế lên ảnh và ghi vào EXIF.

Text hiển thị thành 2 dòng riêng biệt ở góc dưới bên phải: dòng 1 là driver_code,
dòng 2 là driver_name. Lề đáy được chừa rộng hơn lề phải vì camera đã burn sẵn
dòng imei ở góc dưới bên phải (xem BOTTOM_RESERVED_LINES).

EXIF gốc phải được giữ nguyên — scripts/flask_vnet_serve.py đang đọc EXIF GPS từ
chính những ảnh này để trả lat/lon cho client. Dùng piexif thay vì Image.getexif()
vì piexif round-trip đầy đủ từng IFD (gồm GPS), còn Pillow có thể làm rơi sub-IFD.
"""

import json
import logging
import os

import piexif
from PIL import Image, ImageDraw, ImageFile, ImageFont, UnidentifiedImageError

from atomic_file import save_atomically
from text_utils import to_ascii_safe

# Camera đôi khi upload JPEG thiếu phần đuôi. Cho Pillow giải mã phần còn lại (phần
# thiếu tô xám) thay vì raise "image file is truncated" — không thì ảnh có thông tin
# tài xế bị giữ ở folder nguồn và retry, query ZData lại mỗi lượt.
ImageFile.LOAD_TRUNCATED_IMAGES = True

# Cỡ chữ bằng chiều cao ảnh chia hệ số này, kẹp trong [MIN, MAX]
FONT_SIZE_DIVISOR = 28
MIN_FONT_SIZE = 14
MAX_FONT_SIZE = 72

# Dùng khi FONT_PATH trong config không mở được (máy chủ chưa cài font đó).
# Vừa có đường dẫn tuyệt đối của các distro phổ biến, vừa có tên thuần để Pillow
# tự dò trong các thư mục font hệ thống.
FALLBACK_FONT_PATHS = (
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
    "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
    "/usr/share/fonts/truetype/freefont/FreeSansBold.ttf",
    "/usr/share/fonts/dejavu/DejaVuSans-Bold.ttf",
    "/usr/share/fonts/liberation-sans/LiberationSans-Bold.ttf",
    "C:/Windows/Fonts/arialbd.ttf",
    "DejaVuSans-Bold.ttf",
    "DejaVuSans.ttf",
    "LiberationSans-Bold.ttf",
    "arialbd.ttf",
)

MARGIN_RATIO = 0.02
MIN_MARGIN = 8
LINE_SPACING_RATIO = 0.25

# Camera burn sẵn dòng imei ở góc dưới bên phải. Chừa đáy một khoảng bằng số lần
# cỡ chữ overlay này để text tài xế không đè lên dòng đó — tính theo cỡ chữ nên
# tự co giãn theo mọi độ phân giải ảnh (~9% chiều cao ảnh).
BOTTOM_RESERVED_LINES = 2.5

TEXT_COLOR = (255, 255, 255)
STROKE_COLOR = (0, 0, 0)
STROKE_WIDTH_RATIO = 0.08
MIN_STROKE_WIDTH = 1

JPEG_EXTENSIONS = (".jpg", ".jpeg")
# 4:4:4 — không giảm mẫu màu, hạn chế mất chi tiết khi re-encode
SUBSAMPLING_444 = 0


class ImageEditError(Exception):
    """Không xử lý được ảnh."""


class UnreadableImageError(ImageEditError):
    """File nguồn không phải ảnh đọc được: rỗng, hỏng header hoặc không phải JPEG."""


# Font đã nạp theo (đường dẫn, cỡ chữ), dùng lại giữa các ảnh — đồng thời tránh
# lặp lại warning font hỏng cho từng ảnh
_font_cache = {}


def open_truetype(font_path: str, font_size: int):
    """Mở font TrueType, trả về None nếu không mở được."""
    if not font_path:
        return None
    try:
        return ImageFont.truetype(font_path, font_size)
    except (OSError, IOError):
        return None


def load_default_font(font_size: int):
    """Font mặc định của Pillow.

    Từ Pillow 10.1 truyền size sẽ nhận về font TrueType (Aileron) — vẫn vẽ được
    viền chữ. Pillow cũ hơn chỉ có font bitmap, khi đó vẽ không viền (xem
    measure_line / draw_line) thay vì để Pillow raise.
    """
    try:
        return ImageFont.load_default(size=font_size)
    except (TypeError, OSError, IOError, ImportError):
        return ImageFont.load_default()


def load_font(font_path: str, font_size: int):
    """Nạp font theo config, lần lượt fallback sang font hệ thống rồi font mặc định."""
    cache_key = (font_path, font_size)
    if cache_key in _font_cache:
        return _font_cache[cache_key]

    font = open_truetype(font_path, font_size)
    if font is None:
        for fallback_path in FALLBACK_FONT_PATHS:
            if fallback_path == font_path:
                continue
            font = open_truetype(fallback_path, font_size)
            if font is not None:
                logging.warning("khong mo duoc font %s, dung tam %s",
                                font_path, fallback_path)
                break

    if font is None:
        font = load_default_font(font_size)
        logging.warning(
            "khong mo duoc font %s va khong tim thay font TrueType thay the, "
            "dung font mac dinh cua Pillow — nen cai goi font (vi du: "
            "apt-get install fonts-dejavu-core)", font_path,
        )

    _font_cache[cache_key] = font
    return font


def is_truetype(font) -> bool:
    """Chỉ font TrueType mới dùng được textbbox và stroke_width của Pillow."""
    return isinstance(font, ImageFont.FreeTypeFont)


def measure_line(draw, line: str, font, stroke_width: int):
    """(rộng, cao) của một dòng — dùng được cho cả font TrueType lẫn font bitmap."""
    if is_truetype(font):
        bbox = draw.textbbox((0, 0), line, font=font, stroke_width=stroke_width)
        return bbox[2] - bbox[0], bbox[3] - bbox[1]

    # Font bitmap: draw.textbbox raise "Only supported for TrueType fonts",
    # phải hỏi trực tiếp font.
    try:
        bbox = font.getbbox(line)
        return bbox[2] - bbox[0], bbox[3] - bbox[1]
    except AttributeError:
        return font.getsize(line)


def draw_line(draw, position, line: str, font, stroke_width: int):
    """Vẽ một dòng; font bitmap không hỗ trợ viền nên bỏ tham số stroke."""
    stroke_options = {}
    if is_truetype(font):
        stroke_options = {"stroke_width": stroke_width, "stroke_fill": STROKE_COLOR}
    draw.text(position, line, font=font, fill=TEXT_COLOR, **stroke_options)


def calculate_font_size(image_height: int) -> int:
    return max(MIN_FONT_SIZE, min(image_height // FONT_SIZE_DIVISOR, MAX_FONT_SIZE))


def build_overlay_lines(driver_data) -> list:
    """Hai dòng text đã bỏ dấu; bỏ qua dòng rỗng để không vẽ khoảng trắng thừa."""
    lines = [
        to_ascii_safe(driver_data.driver_code),
        to_ascii_safe(driver_data.driver_name),
    ]
    return [line for line in lines if line]


def draw_lines_bottom_right(image, lines: list, font_path: str):
    """Vẽ từng dòng căn phải, xếp chồng từ dưới lên ở góc dưới bên phải."""
    draw = ImageDraw.Draw(image)
    image_width, image_height = image.size

    font_size = calculate_font_size(image_height)
    font = load_font(font_path, font_size)
    margin = max(int(image_width * MARGIN_RATIO), MIN_MARGIN)
    bottom_margin = max(int(font_size * BOTTOM_RESERVED_LINES), margin)
    stroke_width = max(int(font_size * STROKE_WIDTH_RATIO), MIN_STROKE_WIDTH)
    line_spacing = int(font_size * LINE_SPACING_RATIO)

    line_sizes = [measure_line(draw, line, font, stroke_width) for line in lines]

    total_height = (sum(height for _, height in line_sizes)
                    + line_spacing * (len(lines) - 1))
    current_y = image_height - bottom_margin - total_height

    for line, (line_width, line_height) in zip(lines, line_sizes):
        current_x = image_width - margin - line_width
        draw_line(draw, (current_x, current_y), line, font, stroke_width)
        current_y += line_height + line_spacing


def build_exif_bytes(source_path: str, driver_data):
    """EXIF gốc + ImageDescription chứa JSON thông tin tài xế.

    Trả về None nếu ảnh không có EXIF hợp lệ để ghi đè.
    """
    description = json.dumps(
        {
            "driver_code": to_ascii_safe(driver_data.driver_code),
            "driver_name": to_ascii_safe(driver_data.driver_name),
        },
        ensure_ascii=True,
        separators=(",", ":"),
    )

    try:
        exif_dict = piexif.load(source_path)
    except Exception:
        exif_dict = {"0th": {}, "Exif": {}, "GPS": {}, "1st": {}, "thumbnail": None}

    exif_dict.setdefault("0th", {})
    exif_dict["0th"][piexif.ImageIFD.ImageDescription] = description.encode("ascii")

    try:
        return piexif.dump(exif_dict)
    except Exception:
        # Thumbnail lỗi là nguyên nhân phổ biến khiến dump thất bại — bỏ thumbnail rồi thử lại
        exif_dict["thumbnail"] = None
        exif_dict["1st"] = {}
        try:
            return piexif.dump(exif_dict)
        except Exception as error:
            raise ImageEditError(f"khong dump duoc EXIF: {error}")


def is_jpeg(file_path: str) -> bool:
    return file_path.lower().endswith(JPEG_EXTENSIONS)


def ensure_readable_image(source_path: str):
    """Raise UnreadableImageError nếu Pillow không nhận diện được file.

    Chỉ đọc header nên rẻ — chạy trước khi query ZData để ảnh hỏng không tốn query.
    Lỗi I/O khác (file biến mất, thiếu quyền) vẫn là OSError để caller xử lý như cũ.

    DecompressionBombError (header hỏng khai kích thước khổng lồ) không phải OSError —
    không bắt ở đây thì nó thoát khỏi vòng lặp ảnh và làm dừng cả lượt chạy.
    """
    try:
        with Image.open(source_path):
            pass
    except UnidentifiedImageError as error:
        raise UnreadableImageError(f"khong nhan dien duoc anh: {error}")
    except Image.DecompressionBombError as error:
        raise UnreadableImageError(f"header anh khai kich thuoc bat thuong: {error}")


def write_driver_overlay(source_path: str, dest_path: str, driver_data,
                         font_path: str, jpeg_quality: int):
    """Vẽ text + ghi EXIF rồi lưu sang dest_path. Không đụng vào file nguồn."""
    lines = build_overlay_lines(driver_data)
    if not lines:
        raise ImageEditError("khong co noi dung tai xe de ghi")

    os.makedirs(os.path.dirname(dest_path), exist_ok=True)

    try:
        with Image.open(source_path) as image:
            image.load()
            rgb_image = image.convert("RGB")
            draw_lines_bottom_right(rgb_image, lines, font_path)

            # Không dùng subsampling="keep": sau convert("RGB") thì im.format là None
            # nên Pillow sẽ raise ValueError.
            save_options = {"quality": jpeg_quality, "subsampling": SUBSAMPLING_444}
            if is_jpeg(source_path):
                exif_bytes = build_exif_bytes(source_path, driver_data)
                if exif_bytes:
                    save_options["exif"] = exif_bytes

            # Ghi ra file tạm rồi rename: media server không bao giờ trả ảnh đang ghi dở
            save_atomically(lambda temp_path: rgb_image.save(temp_path, format="JPEG", **save_options),
                            dest_path)
    except ImageEditError:
        raise
    except Exception as error:
        raise ImageEditError(f"loi xu ly anh: {error}")
