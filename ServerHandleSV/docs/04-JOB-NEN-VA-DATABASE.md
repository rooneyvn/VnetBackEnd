# Job nền, hàng đợi và ghi Database

## 1. Cơ chế lập lịch

- `Program.CreateTimer()` tạo `System.Timers.Timer` 1000 ms → `TimerAction` duyệt `JobSchedule.taskList`.
- Task nào **không ở trạng thái `Running`** thì gọi `JobSchedule.RunTask(name)`; `RunTask` kiểm tra điều kiện giờ
  (`DateTime.Now` – **giờ máy chủ**) và nếu khớp thì `taskList[name] = Task.Run(...)`.
- Nhờ vậy **một task không bao giờ chạy chồng chính nó** (trừ `DatabaseUpsert` – xem [06](06-VAN-DE-DA-BIET.md)).
- Đăng ký task: `JobSchedule.Init()`; lịch: `JobSchedule.RunTask()` (đã viết lại dạng `switch` dễ đọc, có comment từng task).

### Bảng task

| Task | Lịch | Hàm | Làm gì |
|---|---|---|---|
| `database-upsert` | mỗi 2s | `DatabaseUpsert` | Lấy `queueDeviceData` ⇒ ZData → Mongo `tbl_zdata_yyyyMMdd`, ZSpeed → `tbl_zspeed_yyyyMMdd`; sinh query SIM/VIN/DRIVER cho MySQL; gửi C08 GSHT |
| `database-upsert-history` | giây x3, mỗi 10s | `DatabaseUpsertHistory` | Như trên cho `queueDeviceHistoryData` |
| `database-upsert-mysql` | giây x7 | `DatabaseUpsertMysql` | Chạy các query trong `listMysqlQueries` (ZSIM, VIN, DRIVER) |
| `database-upsert-lastdata` | giây x5 | `DatabaseUpsertLastData` | Thiết bị có `need_to_update` ⇒ `INSERT … ON DUPLICATE KEY UPDATE tbl_lastdata_topgps` (batch 5000) |
| `database-upsert-driver-lastdata` | giây x0 | `DatabaseUpsertDriverData` | `tbl_driver_logout` (MySQL) + `tbl_zdrivers` (Mongo) + C08 driver |
| `database-insert-driver-violations` | giây x0 | `DatabaseInsertDriverViolations` | Mongo `tbl_driver_violations` |
| `database-upsert-storageid` | mỗi 30s | `DatabaseUpsertStorageId` | `UPDATE tbl_devices SET storage_id` cho thiết bị có `is_changed_storageid = 1` |
| `load-device-state` | phút chẵn, giây 5/35 | `LoadDeviceStateFromDB` | `DataPool.SyncDeviceInfoWithDatabase`: so `tbl_devices.updated_at`, nạp xe mới / cập nhật xe sửa (+ C08 vehicle) |
| `load-driver-rfid-cache` | phút lẻ, giây 25 | `DriverRfidCache.LoadFromDB` | Map thẻ RFID → tài xế |
| `update-device-state` | giây x7 | `CheckAndUpdateDeviceState` | Không nhận gói quá `max(TimeoutGprs*60, 1200s)` ⇒ `LOST_GPRS` |
| `disable-view-log` | mỗi 30 phút | `DisableViewLog` | Tắt `IsLog` bật quá 1 ngày |
| `delete-outdate-collections` | 03:00:00 | `DeleteOutdateCollections` | Xoá collection `tbl_zdata_*`/`tbl_zspeed_*` cũ hơn **3 tháng** |
| `database-update` | phút 15 mỗi giờ | `UpdateDatabaseFrombackupFile` | ⚠ Xem mục 4 |
| `process-<x>-history` (10 cái) | mỗi 30s | `Process<X>HistoryPool` | Xử lý gói đến trễ – mục 3 |
| `cleanup-<x>-history` (10 cái) | mỗi 5 phút | `<X>HistoryPool.CleanupIdleEntries` | Dọn entry rỗng |
| `tcp-connection-status-snapshot` | mỗi 10s | `TcpConnectionStats.RefreshSnapshot` | Thống kê kết nối cho `v1/system/status` |
| `tcp-os-status-snapshot` | mỗi 30s | `TcpOsSocketStats.RefreshSnapshot` | Thống kê socket cấp OS |
| `cleanup-idle-tcp-connections` | mỗi 5 phút, giây 50 | `TcpIdleConnectionReaper.Run` | Đóng kết nối idle |
| `schedule-log` | mỗi 10s | `PrintScheduleLog` | In log |
| `check-mqtt` | mỗi 10s | `CheckMQTT` | Chỉ khi bật MQTT |
| `tct-connect`, `trackingvn-connect` | | | Có lịch trong `RunTask` nhưng **không được `Init` đăng ký ⇒ không chạy** |

---

## 2. Hàng đợi trong RAM (`VNET_AT_Backend.Main/DataPool.cs`)

| Biến | Kiểu | Ghi bởi | Đọc bởi |
|---|---|---|---|
| `listDevices` | `id → DeviceInfo` | `LoadDeviceFromDB`, `SyncDeviceInfoWithDatabase` | Mọi processor, API `v1/data` |
| `deviceImeiMaps` / `devicePlateMaps` | `imei/biển số → id` | như trên | processor |
| `queueDeviceData` | `id → (TimestampUTC → DeviceInfo snapshot)` | `PushDataToQueue` | `DatabaseUpsert` (`TakeQueueDeviceData` – lấy & xoá) |
| `queueDeviceHistoryData` | như trên | `PushHistoryDataToQueue` | `DatabaseUpsertHistory` |
| `listMysqlQueries` | `type → id → [sql]` | `PushMysqlQueryToQueue` | `DatabaseUpsertMysql` |
| `driverLogouts` | `license → DriverModel` | logic tài xế trong `DeviceInfo` | `DatabaseUpsertDriverData` |
| `pendingDriverViolations` | queue | Aithings/Smbox DriverViolation | `DatabaseInsertDriverViolations` |
| `systemLogInfo` | bộ đếm theo processor | `IncrementLogInfo` | log mỗi 2s + `ProcessorPacketRateStats` |

`DeviceInfo.need_to_update = true` được set ở nhiều chỗ khi trạng thái thay đổi ⇒ `TakeDeviceQueryNeedtoUpdate`
sinh dòng VALUES cho `tbl_lastdata_topgps` (chỉ thiết bị có lat/lon ≠ 0 và đã có timestamp).

```mermaid
flowchart LR
    P[Processor] -->|snapshot| Q1[queueDeviceData]
    P -->|need_to_update| D[(DeviceInfo trong RAM)]
    Q1 -->|DatabaseUpsert 2s| Z[(Mongo tbl_zdata_yyyyMMdd<br/>tbl_zspeed_yyyyMMdd)]
    Q1 -->|SIM/VIN/DRIVER| Q2[listMysqlQueries]
    Q2 -->|10s| M[(MySQL)]
    D -->|DatabaseUpsertLastData 10s| L[(MySQL tbl_lastdata_topgps)]
    Z -.->|C08 bật| K[Kafka GSHT_ProviderID]
```

> Hệ quả: dữ liệu nằm trong RAM tối đa vài giây trước khi xuống DB. **Kill process đột ngột sẽ mất phần còn trong hàng đợi**,
> và trạng thái tính toán (quãng đường hôm nay, thời gian lái…) được phục hồi từ `tbl_lastdata_topgps` khi khởi động lại.

---

## 3. History pool – xử lý gói đến trễ

Thiết bị mất sóng thường gửi bù hàng loạt gói cũ. Nếu áp thẳng vào trạng thái realtime sẽ làm sai
vị trí/quãng đường hiện tại, nên:

1. Processor phát hiện gói cũ (TCP: `device.DateTime - ts > TIME_CHECK_PACKAGE_IS_HISTORY = 300s`) ⇒ `<X>HistoryPool.Add(deviceId, item)`
   và set `HistoryTransfering = 1`.
2. `process-<x>-history` (30s) chọn thiết bị **đã im ≥ `HISTORY_IDLE_SECONDS` (900s)** hoặc tích ≥ `HISTORY_MAX_PACKETS` (1000).
3. Với mỗi thiết bị: lấy hết gói, sắp theo thời gian, đọc ZData trong Mongo khoảng `[min-20 phút, max]`,
   tạo **shadow device** (`CreateHistoryShadowDevice`) từ ZData gần nhất trước gói đầu (hoặc copy từ xe thật).
4. Áp lần lượt từng gói lên shadow (`ProcessHistoryItem`) ⇒ `PushHistoryDataToQueue` ⇒ `DatabaseUpsertHistory` ghi Mongo.
5. Phần tăng `TodayDistance`/`TodayMoving` của ngày hiện tại được cộng dồn vào xe thật (`MergeHistoryDailyTotalsToLiveDevice`).

Có 10 pool: Aithings, Smbox, Kafka, EV04, Protrack, TCT, Trackingvn, Wetrack, Rabbit, TG102 (file `VNET_AT_Backend.Main/*HistoryPool.cs`).

---

## 4. ⚠ `database-update` – import lại DB từ file dump

`UpdateDatabaseFrombackupFile` (phút 15 mỗi giờ), chỉ chạy khi `DB_UPDATE_PATH` tồn tại:
- Giải nén archive trong thư mục, lấy thư mục con mới nhất (so với `lastest.log`).
- Với mỗi file `<table>.sql` (trừ `tbl_lastdata`, `tbl_alerts`, `tbl_alertfuel`, `tbl_device_send_ipport`, `tbl_location_type`, `tbl_norms`):
  **DROP TABLE rồi chạy lại file SQL** trong transaction.

Dùng để đồng bộ DB từ hệ thống khác. **Đừng trỏ `DB_UPDATE_PATH` vào thư mục có dump lạ khi chạy với DB thật.**

---

## 5. Database

### MySQL (`MYSQL_CONNECTION_STRING`)

| Bảng | Đọc/Ghi | Ghi chú |
|---|---|---|
| `tbl_devices` | R + W(`storage_id`) | Danh sách thiết bị; JOIN `tbl_users`, `tbl_dev_type`, `tbl_car_type`… (`DeviceInfo.SELECT_QUERY`) |
| `tbl_lastdata_topgps` | R (khởi động) + W | Trạng thái cuối cùng mỗi xe – dùng phục hồi khi restart |
| `tbl_sensors` | R | Cấu hình cảm biến (nhiên liệu, nhiệt…) |
| `tbl_drivers`, `tbl_driver_logout` | R/W | Tài xế |
| `tbl_users`, `tbl_subuserdevices` | R | Phân quyền xem xe (dashboard) |
| `tbl_geolocation_cache` | R/W | Cache Google Geolocation (tự tạo bảng) |
| `tbl_storages` | R | |

Migration tự chạy khi khởi động: `MysqlCommon.MigrateCreateTableDB`, `MigrateAlterTableDB` (thêm cột; lỗi "đã có cột" chỉ in ra rồi bỏ qua).

### MongoDB (`MONGODB_CONNECTION_STRING`)

| Collection | Nội dung | Tạo bởi |
|---|---|---|
| `tbl_zdata_yyyyMMdd` | Điểm lộ trình (`Models.Common/ZData`) – time-series | `MongoDbCommon.CreateTimeSeriesZdataCollectionByDate` |
| `tbl_zspeed_yyyyMMdd` | Tốc độ từng giây (`ZSpeed`) | `CreateTimeSeriesZspeedCollectionByDate` |
| `tbl_zdrivers` | Lịch sử đăng nhập/xuất tài xế | lúc khởi động |
| `tbl_driver_violations` | Vi phạm tài xế (Aithings/Smbox) | lúc khởi động |

Giữ 3 tháng (xoá bởi `delete-outdate-collections`).

### PostGIS
Chỉ dùng `PostgisCommon` để tra địa chỉ từ toạ độ.
