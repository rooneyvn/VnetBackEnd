"""Truy vấn ZData gần nhất so với thời điểm chụp ảnh.

Replicate MongoDbCommon.GetLastestZdataByTimeStamp (DAO/MongoDbCommon.cs) —
giữ nguyên cơ chế Device Data Mapping, fallback MongoDB backup cho dữ liệu cũ
hơn 3 tháng và cửa sổ tìm kiếm 300s trên field timestamp.
"""

import calendar
import json
from dataclasses import dataclass
from datetime import datetime, timedelta, timezone

from pymongo import MongoClient

VN_TIMEZONE = timezone(timedelta(hours=7))

# Chỉ chấp nhận bản ghi trong vòng 300s trước thời điểm ảnh
LOOKBACK_SECONDS = 300
# Dữ liệu cũ hơn ngưỡng này được đọc từ MongoDB backup
BACKUP_THRESHOLD_MONTHS = 3


@dataclass
class DriverData:
    driver_code: str = ""
    driver_name: str = ""
    # None nghĩa là không tra được bản ghi ZData nào — khác với tốc độ bằng 0
    speed: float = None

    @property
    def has_content(self) -> bool:
        """Chỉ dùng để quyết định có vẽ overlay hay không — speed không tính."""
        return bool(self.driver_code or self.driver_name)


def parse_driver_name(driver_info_raw: str) -> str:
    """Trích field Name từ chuỗi JSON driver_info. Tương đương class DriverInfo bên C#."""
    if not driver_info_raw:
        return ""
    try:
        parsed = json.loads(driver_info_raw)
    except (ValueError, TypeError):
        return ""
    if not isinstance(parsed, dict):
        return ""
    return str(parsed.get("Name") or "").strip()


def parse_speed(document) -> float:
    """Tốc độ của bản ghi ZData.

    ZData.speed khai báo [BsonIgnoreIfDefault] nên document thiếu field này
    nghĩa là tốc độ bằng 0 (xe đang dừng), không phải thiếu dữ liệu.
    """
    try:
        return float(document.get("speed") or 0)
    except (TypeError, ValueError):
        return 0.0


def subtract_months(source: datetime, months: int) -> datetime:
    """Lùi lại N tháng, kẹp ngày về cuối tháng khi tháng đích ngắn hơn.

    Tương đương DateTime.AddMonths(-N) của .NET.
    """
    total_months = source.year * 12 + (source.month - 1) - months
    year, month = divmod(total_months, 12)
    month += 1
    day = min(source.day, calendar.monthrange(year, month)[1])
    return source.replace(year=year, month=month, day=day)


def to_vn_date(timestamp_utc: int):
    """Đổi Unix UTC sang ngày theo giờ VN — dùng để suy ra tên collection."""
    return datetime.fromtimestamp(timestamp_utc, VN_TIMEZONE).date()


def to_mongo_timestamp(timestamp_utc: int) -> datetime:
    """Đổi Unix UTC sang giờ VN được lưu trong MongoDB dưới dạng BSON Date UTC."""
    local_time = datetime.fromtimestamp(timestamp_utc, VN_TIMEZONE)
    return local_time.replace(tzinfo=timezone.utc)


def to_vn_midnight(target_date) -> datetime:
    """Nửa đêm của một ngày theo giờ VN, dạng datetime có timezone."""
    return datetime.combine(target_date, datetime.min.time(), tzinfo=VN_TIMEZONE)


class ZDataRepository:
    """Bọc kết nối MongoDB chính + backup, cache danh sách collection."""

    def __init__(self, config):
        self.client = MongoClient(config.mongodb_connection_string)
        self.database = self.client.get_default_database()
        self.collection_names = set(self.database.list_collection_names())
        self.backup_database = None
        self.backup_collection_names = set()
        if config.has_backup_mongo:
            self.backup_client = MongoClient(config.mongodb_backup_connection_string)
            self.backup_database = self.backup_client.get_default_database()
            self.backup_collection_names = set(self.backup_database.list_collection_names())

    def close(self):
        self.client.close()
        if self.backup_database is not None:
            self.backup_client.close()

    def resolve_collection(self, collection_name: str, use_backup: bool):
        """Trả về collection cần query, None nếu collection không tồn tại.

        Kiểm tra collection tồn tại trước khi query là constraint cứng của project
        (xem .ai/instructions/architecture.md).
        """
        if use_backup and self.backup_database is not None:
            if collection_name in self.backup_collection_names:
                return self.backup_database[collection_name]
            return None
        if collection_name in self.collection_names:
            return self.database[collection_name]
        return None

    def get_latest_driver_data(self, device_id: int, timestamp_utc: int,
                               device_cache) -> DriverData:
        """Lấy thông tin tài xế từ bản ghi ZData gần nhất trước thời điểm ảnh."""
        if device_id <= 0 or timestamp_utc <= 0:
            return DriverData()

        target_date = to_vn_date(timestamp_utc)
        date_threshold = subtract_months(datetime.now(VN_TIMEZONE), BACKUP_THRESHOLD_MONTHS)

        mapping = device_cache.get_active_mapping(device_id, target_date)
        query_device_id = device_id
        query_timestamp = to_mongo_timestamp(timestamp_utc)

        if mapping is not None:
            query_device_id = mapping.source_device_id
            query_timestamp -= timedelta(days=mapping.day_offset)

        document = self.find_latest_document(
            query_device_id, query_timestamp, to_vn_midnight(target_date) < date_threshold
        )
        if document is None:
            return DriverData()

        # ZData.ChangeInfoByOtherDevice xóa driver_code khi dữ liệu được redirect —
        # giữ đúng hành vi này để nhất quán với backend.
        driver_code = "" if mapping is not None else str(document.get("driver_code") or "").strip()
        return DriverData(
            driver_code=driver_code,
            driver_name=parse_driver_name(document.get("driver_info") or ""),
            speed=parse_speed(document),
        )

    def find_latest_document(self, device_id: int, query_timestamp: datetime,
                             use_backup: bool):
        """Bản ghi ZData mới nhất trong cửa sổ [timestamp-300, timestamp]."""
        query_date = query_timestamp.date()
        collection = self.resolve_collection(f"tbl_zdata_{query_date:%Y%m%d}", use_backup)
        if collection is None:
            return None

        query_filter = {
            "device_id": device_id,
            "timestamp": {
                "$gte": query_timestamp - timedelta(seconds=LOOKBACK_SECONDS),
                "$lte": query_timestamp,
            },
        }
        #print(f"Querying ZData collection {collection.name} for device_id={device_id}, "
        #      f"timestamp={query_timestamp.isoformat()}, use_backup={use_backup}")

        return collection.find_one(
            query_filter,
            projection={"driver_code": 1, "driver_info": 1},
            sort=[("timestamp", -1)],
        )
