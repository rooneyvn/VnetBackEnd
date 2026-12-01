"""Kiểm tra EXIF GPS còn nguyên sau khi ghi text lên ảnh.

Chạy script này trên server TRƯỚC khi chạy main.py diện rộng. Nó xác nhận rằng
scripts/flask_vnet_serve.py vẫn đọc được lat/lon từ ảnh đã xử lý.

Cách dùng:
    python3 verify_exif.py /duong/dan/anh-mau.jpeg
"""

import os
import sys
import tempfile

from PIL import Image
from PIL.ExifTags import GPSTAGS, TAGS

from image_editor import write_driver_overlay
from zdata_repo import DriverData

DEFAULT_FONT_PATH = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
SAMPLE_DRIVER = DriverData(driver_code="TX001", driver_name="Nguyen Van Duc")


def read_gps(file_path: str):
    """Đọc GPSInfo theo đúng cách flask_vnet_serve.get_exif_gps đang làm."""
    with Image.open(file_path) as image:
        exif_data = image._getexif()
    if not exif_data:
        return None
    for tag_id, value in exif_data.items():
        if TAGS.get(tag_id) == "GPSInfo":
            return {GPSTAGS.get(k, k): v for k, v in value.items()}
    return None


def read_description(file_path: str) -> str:
    with Image.open(file_path) as image:
        exif_data = image._getexif()
    if not exif_data:
        return ""
    for tag_id, value in exif_data.items():
        if TAGS.get(tag_id) == "ImageDescription":
            return value if isinstance(value, str) else value.decode("ascii", "ignore")
    return ""


def main() -> int:
    if len(sys.argv) < 2:
        print("Thieu tham so. Cach dung: python3 verify_exif.py /duong/dan/anh.jpeg")
        return 2

    source_path = sys.argv[1]
    if not os.path.isfile(source_path):
        print(f"Khong tim thay file: {source_path}")
        return 2

    font_path = os.getenv("FONT_PATH", "").strip() or DEFAULT_FONT_PATH
    gps_before = read_gps(source_path)
    print(f"GPS truoc khi xu ly : {gps_before}")

    with tempfile.TemporaryDirectory() as temp_dir:
        dest_path = os.path.join(temp_dir, "out.jpeg")
        write_driver_overlay(source_path, dest_path, SAMPLE_DRIVER, font_path, 95)

        gps_after = read_gps(dest_path)
        description = read_description(dest_path)
        print(f"GPS sau khi xu ly   : {gps_after}")
        print(f"ImageDescription    : {description}")

        if gps_before and not gps_after:
            print("\nTHAT BAI: EXIF GPS bi mat — KHONG duoc chay main.py")
            return 1
        if gps_before != gps_after:
            print("\nTHAT BAI: EXIF GPS bi thay doi — KHONG duoc chay main.py")
            return 1
        if not description:
            print("\nTHAT BAI: khong ghi duoc ImageDescription")
            return 1

    if gps_before is None:
        print("\nLUU Y: anh mau khong co san GPS nen chua kiem chung duoc phan GPS.")
        print("Hay chay lai voi mot anh CO GPS truoc khi xu ly dien rong.")
        return 0

    print("\nTHANH CONG: GPS duoc giu nguyen va da ghi duoc thong tin tai xe.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
