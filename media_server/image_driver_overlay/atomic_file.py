"""Ghi và di chuyển file nguyên tử sang folder đích.

Media server đọc folder đích liên tục và chọn đúng ảnh mới nhất — nếu ghi thẳng vào tên
cuối cùng, API có thể trả về ảnh đang ghi dở. Ở đây file luôn được ghi ra tên tạm cùng thư
mục rồi os.replace() sang tên thật: rename trong cùng filesystem là thao tác nguyên tử, bên
đọc chỉ thấy "chưa có file" hoặc "file hoàn chỉnh".

Tên tạm bắt đầu bằng "." và kết thúc ".tmp" nên không khớp glob "*.jpg" / "*.jpeg" của
server ảnh.
"""

import errno
import os
import shutil

TEMP_FILE_PREFIX = "."
TEMP_FILE_SUFFIX = ".tmp"


def temp_path_for(dest_path: str) -> str:
    """File tạm nằm cùng thư mục đích để os.replace() không phải chuyển khác filesystem."""
    directory, name = os.path.split(dest_path)
    return os.path.join(directory, TEMP_FILE_PREFIX + name + TEMP_FILE_SUFFIX)


def remove_if_exists(path: str):
    try:
        os.remove(path)
    except FileNotFoundError:
        pass


def save_atomically(write_to, dest_path: str):
    """Gọi write_to(temp_path) rồi đổi tên sang dest_path. Lỗi thì dọn file tạm và raise lại."""
    temp_path = temp_path_for(dest_path)
    try:
        write_to(temp_path)
        os.replace(temp_path, dest_path)
    except BaseException:
        remove_if_exists(temp_path)
        raise


def move_atomically(source_path: str, dest_path: str):
    """Chuyển file sang dest_path mà bên đọc không bao giờ thấy file dở.

    Cùng filesystem: os.replace() nguyên tử. Khác filesystem (EXDEV): shutil.move sẽ copy
    thẳng vào tên đích — thay bằng copy ra file tạm rồi os.replace(), xong mới xóa nguồn.
    """
    try:
        os.replace(source_path, dest_path)
        return
    except OSError as error:
        if error.errno != errno.EXDEV:
            raise

    save_atomically(lambda temp_path: shutil.copy2(source_path, temp_path), dest_path)
    os.remove(source_path)
