"""Preload dữ liệu device từ MySQL vào RAM.

Tương đương MemoryStore bên C#. Cả lần chạy chỉ dùng đúng 2 query rồi đóng
connection — mọi tra cứu sau đó diễn ra trên RAM để không gây tải lên MySQL
production khi xử lý hàng nghìn ảnh.
"""

from dataclasses import dataclass, field
from datetime import date

import mysql.connector


@dataclass
class DeviceDataMapping:
    """Bản ghi tbl_device_data_mapping — redirect dữ liệu giữa 2 thiết bị."""

    source_device_id: int = 0
    source_date: date = None
    source_date_end: date = None
    target_device_id: int = 0
    target_date: date = None
    target_date_end: date = None

    @property
    def day_offset(self) -> int:
        """Số ngày dịch chuyển từ miền source sang miền target."""
        return (self.target_date - self.source_date).days


@dataclass
class DeviceCache:
    """Toàn bộ dữ liệu device cần thiết, đã nạp sẵn trên RAM."""

    device_id_by_imei: dict = field(default_factory=dict)
    mappings_by_target_device: dict = field(default_factory=dict)

    def get_device_id(self, device_imei: str) -> int:
        return self.device_id_by_imei.get(device_imei, 0)

    def get_active_mapping(self, target_device_id: int, target_date: date):
        """Tìm mapping đang hiệu lực cho thiết bị tại ngày chỉ định.

        Replicate MongoDbCommon.GetActiveMapping — khoảng hiệu lực tính theo
        target_date..target_date_end, target_date_end null thì lấy bằng target_date.
        """
        for mapping in self.mappings_by_target_device.get(target_device_id, []):
            range_start = mapping.target_date
            range_end = mapping.target_date_end or mapping.target_date
            if range_start <= target_date <= range_end:
                return mapping
        return None


def to_date(value):
    """Chuẩn hóa giá trị datetime/date từ MySQL về date, giữ None nếu rỗng."""
    if value is None:
        return None
    return value.date() if hasattr(value, "date") else value


def load_device_id_by_imei(cursor) -> dict:
    """Nạp toàn bộ cặp imei -> device_id. Chỉ lấy 2 cột nên rất nhẹ."""
    cursor.execute("SELECT id, imei FROM tbl_devices WHERE imei IS NOT NULL AND imei <> ''")
    result = {}
    for row in cursor.fetchall():
        imei = (row["imei"] or "").strip()
        if imei:
            result[imei] = int(row["id"])
    return result


def load_mappings_by_target_device(cursor) -> dict:
    """Nạp tbl_device_data_mapping, gom theo target_device_id."""
    cursor.execute(
        "SELECT source_device_id, source_date, source_date_end, "
        "target_device_id, target_date, target_date_end FROM tbl_device_data_mapping"
    )
    result = {}
    for row in cursor.fetchall():
        source_date = to_date(row["source_date"])
        target_date = to_date(row["target_date"])
        if source_date is None or target_date is None:
            continue

        mapping = DeviceDataMapping(
            source_device_id=int(row["source_device_id"]),
            source_date=source_date,
            source_date_end=to_date(row["source_date_end"]) or source_date,
            target_device_id=int(row["target_device_id"]),
            target_date=target_date,
            target_date_end=to_date(row["target_date_end"]) or target_date,
        )
        result.setdefault(mapping.target_device_id, []).append(mapping)
    return result


def load_device_cache(config) -> DeviceCache:
    """Mở connection MySQL, nạp device + mapping, đóng connection ngay."""
    connection = mysql.connector.connect(**config.mysql_connection_options)
    try:
        with connection.cursor(dictionary=True) as cursor:
            device_id_by_imei = load_device_id_by_imei(cursor)
            mappings_by_target_device = load_mappings_by_target_device(cursor)
    finally:
        connection.close()

    return DeviceCache(
        device_id_by_imei=device_id_by_imei,
        mappings_by_target_device=mappings_by_target_device,
    )
