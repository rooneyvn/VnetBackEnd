# HTTP API

- Host: `http://<HOST>:<API_PORT>/` (cấu hình trong `config.txt`, cài đặt tại `Program.CreateApiHostBuilder`).
- ASP.NET Core MVC kiểu cũ (`AddMvc` + `UseMvc`, `EnableEndpointRouting = false`), JSON bằng **Newtonsoft**
  với `DefaultContractResolver` (giữ nguyên tên property, không camelCase) + `CustomDateTimeConverter`.
- CORS mở hoàn toàn. Middleware `TokenVerifier` **không kiểm tra token** ⇒ mọi API đều không xác thực
  (nên chặn bằng firewall / reverse proxy nội bộ).
- Không có Swagger UI được bật (chỉ còn attribute `ApplicationPart` trong `Properties/AssemblyInfo.cs`).

---

## 1. Nhóm nhận dữ liệu – `v1/handle/*` (`Controllers/HandleController.cs`)

Mọi endpoint ở đây đều:
1. `HandleForwarder.Forward(route, Request)` – nếu bật forward thì **bắn bản sao body** sang server khác (fire-and-forget).
2. Tăng bộ đếm (`DataPool.package_counter`, `IncrementLogInfo`), đo thời gian (`ApiProcessorTimeStats`).
3. Gọi processor tương ứng – xử lý **đồng bộ** trong request (trả 200 khi đã áp xong vào RAM, chưa ghi DB).
4. Lỗi ⇒ HTTP 501 (hoặc 401 nếu message chứa "not logged").

| Method & route | Body | Processor | `processor_model` |
|---|---|---|---|
| `POST v1/handle/kafka?topic=<topic>` | `["<json>", …]` (mỗi phần tử là 1 chuỗi JSON) | `KafkaProcessor.ProcessPackage(topic, messages)` | `KAFKA` |
| `POST v1/handle/kafka/{storage_id}?topic=…` | như trên | như trên + ép `StorageId` | `KAFKA` |
| `POST v1/handle/rabbit` | `["Model,IMEI,HEX", …]` hoặc `["{\"Model\":…,\"IMEI\":…,\"StrHex\":…}", …]` | Tách theo tiền tố: `EV04…` ⇒ `EV04MessageProcessor`; `WeTrack…` ⇒ `WetrackProcessor`; còn lại ⇒ `RabbitProcessor` (hex TG102) | `EV04` / `WETRACK` / `RABBIT_TCP` |
| `POST v1/handle/rabbit-topgps` | `[{"Model","IMEI","StrHex"}, …]` | `RabbitProcessor` | `RABBIT_TCP` |
| `POST v1/handle/aithings` | `[{imei, package_type, timestamp, storage_id?, is_history?, …}, …]` | `AithingsProcessor.ProcessPackage` | `AITHINGS` |
| `POST v1/handle/aithings-history` | 1 object | `AithingsProcessor` | `AITHINGS` |
| `POST v1/handle/aithings-camera` | 1 object | `AithingsProcessor` | `AITHINGS` |
| `POST v1/handle/smbox` | như aithings | `SmboxProcessor.ProcessPackage` | `SMBOX` |

`package_type` (Aithings/Smbox – `Constants.AithingsPackageType`):
`1` GPS, `2` General, `3` Measurement, `4` Driver, `5` Speed, `6` DriverViolation.

Topic Kafka (`KafkaTopicType`): `sub_gps`, `sub_sleep`, `sub_acc`, `sub_state`, `sub_mileage`, `sub_card`,
`sub_driving_status`, `sub_alarm`, `origin_alarm` (acc/state/mileage hiện là hàm rỗng).

### Luồng chung của 1 processor HTTP (ví dụ Kafka `sub_gps`)

```mermaid
flowchart TD
    A[POST v1/handle/kafka?topic=sub_gps] --> B[Deserialize từng phần tử → KafkaGPSPackage<br/>bỏ gói ngày ngoài 2000..2099]
    B --> C{IMEI có trong DataPool?}
    C -- không --> U[KAFKA_UNDEFINED]
    C -- có --> D["lock(device); old = Clone()"]
    D --> E["processor_model=KAFKA, AlterStorageId"]
    E --> F{"IsSourceWinning KAFKA?<br/>xe đang ở Smbox (29) thì thua"}
    F -- thua --> S[KAFKA_SKIPPED_LOSING_SOURCE]
    F -- thắng --> G[ValidatePackage – thời gian]
    G --> H{gói lịch sử?}
    H -- có --> HP[KafkaHistoryPool.Add]
    H -- không --> I[KafkaApplyPackageDateTime<br/>ApplyKafkaGPSPackage / ApplyKafkaSleepPackage]
    I --> J[CalculateGPSData → CalculateDrivingData → CheckResetSummary]
    J --> K[CheckAndPushPackageToDataPool]
```

Các processor khác (Aithings, Smbox, Rabbit, EV04, Wetrack, TCT, Trackingvn) đi đúng khuôn này; chỉ khác hàm parse/`ApplyXxx`.

### Forward (nhân bản request sang server khác)

| Route | Body | Ý nghĩa |
|---|---|---|
| `POST v1/handle/forward/config` | `{"baseUrl":"http://host:port"}` | Đích forward |
| `GET  v1/handle/forward/config` | | |
| `POST v1/handle/forward/toggle` | `{"route":"kafka","enabled":true}` | Bật/tắt từng route (`HandleForwardState.KNOWN_ROUTES`) |
| `GET  v1/handle/forward/status` | | |

Trạng thái forward chỉ nằm trong RAM (restart là mất).

---

## 2. Nhóm đọc dữ liệu – `v1/data/*` (`Controllers/DataController.cs`)

Đọc thẳng từ RAM (`DataPool.listDevices`) – rất nhanh, không chạm DB (trừ vài endpoint nêu rõ).

| Route | Tham số | Trả về |
|---|---|---|
| `GET v1/data/dashboard` | `username` | Thống kê tổng (chạy/dừng/mất GPS/mất GPRS…) của các xe user được xem |
| `GET v1/data/dashboard/detail` | `username`, `target` | Danh sách xe theo nhóm trạng thái |
| `GET v1/data/processor-count` | | Đếm thiết bị theo `processor_model` |
| `GET v1/data/devices` | `device_id` / `device_imei` / `vehicle_plate` | Object `DeviceInfo` đầy đủ |
| `GET v1/data/devices/recalculate-distance` | `device_id` | Tính lại thống kê ngày (`ReCalculateTodayStats`) |
| `GET v1/data/device-lastdata/getall` | | Lastdata tất cả xe |
| `GET v1/data/device-lastdata` | `user_id`, `device_id`, `check_time` | |
| `POST v1/data/device-lastdata` | `[id, id, …]` | |
| `GET v1/data/get-device-lastdata`, `device-lastdata-by-userid`, `device-lastdata-by-imei` | | biến thể |
| `GET v1/data/device-by`, `device-maps/by` | `device_id` / `vehicle_plate` / `imei` | Tra thông tin / ánh xạ id-imei-biển số |
| `GET v1/data/devices/vnet-aithings` | | Danh sách thiết bị Aithings |
| `GET v1/data/device-packages` | `imei`, `date` (`yyyy-MM-dd`) | Nội dung file log gói thô của thiết bị |
| `GET v1/data/device/set-debug-mode` | `device_id`/`vehicle_plate`/`imei`, `debug` (0/1) | Bật/tắt `IsLog` |
| `POST v1/data/device/logout-driver` | `imei` | Đăng xuất tài xế hiện tại |

---

## 3. Giám sát

| Route | File | Nội dung |
|---|---|---|
| `GET ping`, `GET ping/server-status` | `PingController` | `{status, version, whatnews}` – dùng làm health check |
| `GET v1/system/status` | `SystemController` | uptime, số thiết bị, tốc độ gói/giây theo processor, thời gian xử lý, **thống kê kết nối TCP**, history pool, C08 |
| `GET v1/postgis/address` | `PostgisController` | `latitude`, `longitude` ⇒ địa chỉ |

## 4. C08 – `v1/c08/*` (`Controllers/C08Controller.cs`)

| Route | Ý nghĩa |
|---|---|
| `GET v1/c08/status`, `GET v1/c08/health` | Trạng thái producer Kafka C08 |
| `POST v1/c08/toggle?enabled=true/false` | Bật/tắt thủ công (RAM) |
| `POST v1/c08/resend` | `{device_id, from, to, prev_sent_timestamp_utc}` – đọc lại ZData từ Mongo và gửi lại |

C08 gửi:
- **GSHT** (vị trí) sau mỗi lần ghi ZData realtime (`JobSchedule.DatabaseUpsert`); throttle 15s khi xe chạy, 900s khi đứng.
- **Driver** sau mỗi lần ghi ZDriver; **Vehicle** khi `load-device-state` phát hiện xe mới/sửa.
- Chỉ các `processor_model` trong `C08TransferService.IsProcessorAllowed`.

---

## 5. Ví dụ gọi thử

```powershell
Invoke-RestMethod http://127.0.0.1:3000/ping
Invoke-RestMethod "http://127.0.0.1:3000/v1/data/devices?device_imei=123456789012345"
Invoke-RestMethod -Method Post -ContentType 'application/json' `
  -Uri "http://127.0.0.1:3000/v1/handle/rabbit" `
  -Body '["TG102,123456789012345,2424340000...2323"]'
```
