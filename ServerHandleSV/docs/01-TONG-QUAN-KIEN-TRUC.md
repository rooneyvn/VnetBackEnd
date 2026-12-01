# ServerHandleSV (VNET_AT_Backend) — Tổng quan kiến trúc

> Tài liệu dựng lại từ code dịch ngược (ILSpy) của `VNET_AT_Backend.dll` – phiên bản `2.3.2-tcp-common` (`Constants.APP_VERSION`).
> Các tài liệu liên quan:
> - [02-LUONG-TCP-THIET-BI.md](02-LUONG-TCP-THIET-BI.md) – luồng socket TCP từ thiết bị
> - [03-API-HTTP.md](03-API-HTTP.md) – danh sách API và luồng xử lý qua HTTP (Kafka/Rabbit/Aithings/Smbox…)
> - [04-JOB-NEN-VA-DATABASE.md](04-JOB-NEN-VA-DATABASE.md) – job chạy nền, ghi DB, history pool
> - [05-HUONG-DAN-SUA-CODE.md](05-HUONG-DAN-SUA-CODE.md) – muốn sửa X thì vào đâu, cách thêm giao thức mới
> - [06-VAN-DE-DA-BIET.md](06-VAN-DE-DA-BIET.md) – các điểm nghi lỗi / rủi ro (CHƯA sửa)
> - [00-SUA-LOI-DICH-NGUOC.md](00-SUA-LOI-DICH-NGUOC.md) – những gì đã sửa để build/chạy được

---

## 1. Service này làm gì?

Đây là **server trung tâm nhận dữ liệu định vị (GPS tracker / hộp đen xe)**, chuẩn hoá về một model chung
(`DeviceInfo`), tính toán trạng thái xe (chạy/dừng, quãng đường, thời gian lái xe liên tục, quá tốc độ…),
rồi ghi xuống:

| Đích | Dữ liệu |
|---|---|
| **MongoDB** | Lộ trình (`tbl_zdata_yyyyMMdd`), tốc độ từng giây (`tbl_zspeed_yyyyMMdd`), lịch sử tài xế (`tbl_zdrivers`), vi phạm tài xế |
| **MySQL** | Thông tin thiết bị (`tbl_devices`), dữ liệu cuối cùng (`tbl_lastdata_topgps`), tài xế (`tbl_driver_logout`, `tbl_drivers`), SIM/VIN… |
| **PostGIS** | Chỉ để tra địa chỉ (reverse geocoding) |
| **Kafka C08** (tuỳ chọn) | Đẩy dữ liệu sang hệ thống Bộ GTVT/C08 (topic `GSHT_<ProviderID>`, `MEDIA_…`) |

Dữ liệu vào có **2 cửa**:

1. **Socket TCP trực tiếp từ thiết bị** (TG102, EV04/Concox, Protrack, cổng "common" tự nhận diện).
2. **HTTP API** `v1/handle/*` – do các service khác (Kafka consumer, RabbitMQ consumer, Aithings, Smbox…) đẩy sang dưới dạng batch JSON.

Ngoài ra có API đọc dữ liệu (`v1/data/*`), giám sát (`v1/system/status`, `ping`), C08 (`v1/c08/*`).

---

## 2. Sơ đồ tổng thể

```mermaid
flowchart LR
    subgraph Devices["Thiết bị GPS"]
        TG102["TG102 / VNETGPS<br/>(frame 0x2424 '$$')"]
        EV04["EV04 / Concox<br/>(frame 0x7878 / 0x7979)"]
        PT["Protrack<br/>(Concox 7878)"]
    end

    subgraph Upstream["Service khác (HTTP push)"]
        KAFKA["Kafka consumer<br/>(sub_gps, sub_sleep...)"]
        RABBIT["RabbitMQ consumer<br/>(TopGPS hex / EV04 / WeTrack)"]
        AIT["Aithings"]
        SMB["Smbox"]
    end

    subgraph SV["ServerHandleSV (process duy nhất)"]
        direction TB
        TCP1["TG102ServerHandler :13579"]
        TCP2["EV04ServerHandler :13580"]
        TCP3["ProtrackServerHandler :13582"]
        TCP4["TCPServerHandler (common) :12345<br/>tự nhận diện byte đầu"]
        API["ASP.NET Core MVC<br/>:API_PORT  v1/handle/*"]
        PROC["Processors<br/>(parse gói → DeviceInfo.ApplyXxx)"]
        DEV[("DataPool.listDevices<br/>DeviceInfo trong RAM")]
        Q[("Hàng đợi:<br/>queueDeviceData<br/>queueDeviceHistoryData<br/>listMysqlQueries")]
        HP[("History pools<br/>(gói đến trễ)")]
        JOB["JobSchedule<br/>(Timer 1s)"]
    end

    TG102 --> TCP1
    EV04 --> TCP2
    PT --> TCP3
    TG102 & EV04 --> TCP4
    KAFKA & RABBIT & AIT & SMB --> API

    TCP1 & TCP2 & TCP3 & TCP4 & API --> PROC
    PROC -->|gói realtime| DEV
    PROC -->|gói cũ > 5 phút| HP
    DEV -->|CheckAndPushPackageToDataPool| Q
    HP -->|JobSchedule mỗi 30s| Q
    JOB --> Q

    Q -->|database-upsert 2s| MONGO[("MongoDB")]
    Q -->|database-upsert-mysql 10s| MYSQL[("MySQL")]
    DEV -->|database-upsert-lastdata 10s| MYSQL
    MONGO -.->|nếu C08 bật| C08["Kafka C08"]
    MYSQL -->|load-device-state 1 phút| DEV
```

**Ý tưởng cốt lõi:** mọi nguồn dữ liệu cuối cùng đều làm 1 việc: tìm `DeviceInfo` trong RAM theo IMEI →
`Clone()` trạng thái cũ → áp gói mới (`ApplyXxxPackage`) → tính toán (`CalculateGPSData`, `CalculateDrivingData`,
`CheckResetSummary`) → `CheckAndPushPackageToDataPool()` đẩy 1 bản snapshot vào hàng đợi. **Không có thread nào ghi DB
trực tiếp khi nhận gói** – việc ghi DB là của `JobSchedule` chạy theo chu kỳ.

---

## 3. Trình tự khởi động (`VNET_AT_Backend/Program.cs` → `Main`)

```mermaid
sequenceDiagram
    participant M as Program.Main
    participant DB as MySQL/Mongo/PostGIS
    participant DP as DataPool (RAM)
    participant J as JobSchedule
    participant T as TCP handlers
    participant W as ASP.NET Core

    M->>M: Tự test parse vài gói hex mẫu (TG102, EV04) – chỉ in lỗi nếu có
    M->>M: Tạo thư mục logs/, handle-logs/, error_packages/, device-packages/, device-logs/
    M->>M: ReadConfig() đọc config.txt (KEY=VALUE)
    M->>DB: CheckAllConnection() – MySQL lỗi ⇒ Environment.Exit(0)
    M->>DB: Tạo Mongo time-series collection zdriver, driver_violations nếu chưa có
    M->>DB: MigrateCreateTableDB / MigrateAlterTableDB (CREATE/ALTER TABLE – lỗi "đã tồn tại" bị bỏ qua)
    M->>DB: UpsertDriverFromLastData
    M->>DP: LoadDeviceFromDB() – nạp toàn bộ tbl_devices + tbl_lastdata_topgps + tbl_sensors vào RAM
    M->>DP: LoadDriverLogoutFromDB(), DriverRfidCache.LoadFromDB()
    M->>J: JobSchedule.Init() – đăng ký ~38 task
    M->>T: StartTCPServer() – mở 4 cổng TCP
    M->>M: (MQTT – mặc định TẮT, mqtt_disable = true)
    M->>J: CreateTimer() – System.Timers.Timer 1000ms gọi JobSchedule.RunTask
    M->>W: Host.CreateDefaultBuilder…UseStartup<Startup>().Run() (chặn tới khi tắt)
```

Lưu ý:
- **MySQL là bắt buộc** (không kết nối được ⇒ thoát ngay, exit code 0). PostGIS lỗi chỉ in cảnh báo.
  Dòng "MONGODB_CONNECTION SUCCESSFULLY!" **không thật sự kiểm tra kết nối** (Mongo driver kết nối lười).
- Toàn bộ thiết bị nằm trong RAM. Thiết bị **không có trong `tbl_devices`** ⇒ gói bị bỏ (đếm vào `*_UNDEFINED`).
  Thiết bị mới thêm vào DB sẽ được nạp bởi job `load-device-state` (≈ mỗi 2 phút).

---

## 4. Cấu hình – `config.txt` (đặt cạnh file chạy / thư mục làm việc)

Định dạng `KEY=VALUE`, dòng bắt đầu `#` là comment. Đọc trong `Program.ReadConfig()`.

| Key | Bắt buộc | Mặc định | Ý nghĩa |
|---|---|---|---|
| `HOST` | ✔ | | IP bind cho HTTP API (TCP luôn bind `0.0.0.0` bất kể HOST) |
| `API_PORT` | ✔ | | Cổng HTTP API |
| `TCP_PORT` | ✔ | | Đọc nhưng **không dùng** |
| `TCP_TG102_PORT` | ✔ | 13579 | Cổng TCP thiết bị TG102 |
| `TCP_EV04_PORT` | ✔ | 13580 | Cổng TCP thiết bị EV04/Concox |
| `TCP_C05_PORT` | ✔ | 13581 | Đọc + in ra nhưng **C05 server không được khởi động** |
| `TCP_PROTRACK_PORT` | | 13582 | Cổng TCP Protrack |
| `TCP_COMMON_PORT` | | 12345 | Cổng TCP "common" (tự nhận diện TG102/EV04) |
| `MYSQL_CONNECTION_STRING` | ✔ | | MySqlConnector |
| `POSTGIS_CONNECTION_STRING` | ✔ | | Npgsql – tra địa chỉ |
| `MONGODB_CONNECTION_STRING` | ✔ | | Tên DB lấy từ phần path cuối URL (`.../vnet_data`) |
| `TOPGPS_CONNECTION_STRING` | | "" | Chỉ dùng cho các hàm migrate thủ công |
| `DB_UPDATE_PATH` | | "" | ⚠ Thư mục chứa dump `.sql`; job `database-update` sẽ **DROP & import lại bảng** mỗi giờ (xem tài liệu 04) |
| `TCP_IDLE_CLEANUP_ENABLED` | | true | Tự đóng kết nối TCP im lặng quá lâu |
| `TCP_IDLE_TIMEOUT_SECONDS` | | 3600 | Ngưỡng idle |
| `GOOGLE_GEO_API_KEY` | | | Bật định vị WiFi/LBS qua Google (cache vào `tbl_geolocation_cache`) |
| `C08_KAFKA_SERVERS`, `C08_PROVIDER_ID`, `C08_TAX_CODE`, `C08_COMPANY_NAME` | | | Bật đẩy dữ liệu C08 |

Các hằng số nghiệp vụ (ngưỡng history, tốc độ tối đa, 4h lái xe…) nằm trong `VNET_AT_Backend/Constants.cs`.

---

## 5. Bản đồ thư mục code

| Thư mục (namespace) | Vai trò |
|---|---|
| `VNET_AT_Backend/` | `Program` (khởi động, config), `Startup` (ASP.NET), `Constants`, `Logger`, enum |
| `VNET_AT_Backend.Processors.VNETGPS.TG102/` | Server TCP + parser gói TG102 (`TCPxxxPackage`) |
| `VNET_AT_Backend.Processors.Concox7878.EV04/` | Server TCP + parser EV04 (Concox GT06-like) |
| `VNET_AT_Backend.Processors.Concox7878.Protrack/` | Server TCP + parser Protrack (Concox), tách gọn theo Parser/Applier |
| `VNET_AT_Backend.Processors.Concox7878/` | `WetrackProcessor` (WeTrack qua Rabbit) |
| `VNET_AT_Backend.Processors.Common/` | Cổng TCP "common" tự nhận diện giao thức theo byte đầu |
| `VNET_AT_Backend.Processors.Aithings(.C05)/` | Gói JSON Aithings (HTTP); C05 vòng đeo tay (TCP – hiện không bật) |
| `VNET_AT_Backend.Processors.VNETGPS.Smbox/` | Gói Smbox (HTTP, cùng format Aithings) |
| `VNET_AT_Backend.Processors.VNETGPS/OBDProcessor.cs` | Gói OBD của TG102 |
| `VNET_AT_Backend.Processors.Kafka/` | Gói JSON từ Kafka (sub_gps, sub_sleep, sub_card, sub_driving_status…) |
| `VNET_AT_Backend.Processors.RabbitMQ/` | Gói hex TG102 đi qua RabbitMQ (`RABBIT_TCP`) |
| `VNET_AT_Backend.Processors.TCT/`, `.Trackingvn/` | Kéo dữ liệu từ API bên thứ ba (hiện **không** được lập lịch) |
| `VNET_AT_Backend.Models/` | **`DeviceInfo`** (model trung tâm, ~2900 dòng), `DeviceClient` (1 kết nối TCP) |
| `VNET_AT_Backend.Models.Others/` | Các model con: `GPSModel`, `GeneralModel`, `MeasurementModel`, `LastDataModel`, `DriverModel`… |
| `VNET_AT_Backend.Models.Common/` | `ZData` (điểm lộ trình lưu Mongo), `DevicePackage`, `SensorData` |
| `VNET_AT_Backend.Models.DeviceData/` | `ZSpeed`, `ZDriver`, `ZSim`, `DriverViolation` |
| `VNET_AT_Backend.Main/` | **`DataPool`** (RAM + hàng đợi), **`JobSchedule`** (job nền), các `*HistoryPool`, thống kê TCP |
| `VNET_AT_Backend.DAO/` | `MysqlCommon`, `MongoDbCommon`, `PostgisCommon` |
| `VNET_AT_Backend.Controllers/` | HTTP API |
| `VNET_AT_Backend.TransferModule.C08/` | Đẩy dữ liệu sang Kafka C08 |
| `VNET_AT_Backend.Connectors/` | Google Geolocation, TCT, Trackingvn |
| `VNET_AT_Backend.Handlers/HandleMQTT.cs` | MQTT (mặc định tắt) |
| `VNET_AT_Backend.Ultils(.Helpers)/` | `MF` (hàm tiện ích: hex, ngày giờ, mã hoá…), `AES`, `Global` |
| `SEHO_RENEW_BACKEND.Middlewares/TokenVerifier.cs` | Middleware "xác thực" – **hiện không kiểm tra gì** |

---

## 6. Khái niệm quan trọng

| Khái niệm | Giải thích |
|---|---|
| `DeviceInfo` | Trạng thái sống của 1 xe/thiết bị trong RAM. Key là `Id` (`tbl_devices.id`). Tra từ IMEI qua `DataPool.deviceImeiMaps`. |
| `processor_model` | Chuỗi đánh dấu gói vừa rồi đến từ đâu: `TG102_TCP`, `TG102_TCP_COMMON`, `EV04_TCP`, `EV04_TCP_COMMON`, `EV04` (qua Rabbit), `PROTRACK_TCP`, `RABBIT_TCP`, `KAFKA`, `AITHINGS`, `SMBOX`, `WETRACK`, `TCT`, `TRACKINGVN`, `C05_BRACELET`. Ảnh hưởng tới `StorageId`, logic lưu ZData, C08. |
| `StorageId` | Nguồn dữ liệu "chính" của thiết bị: `0` Unbox (TCP common), `27` Box9 (Kafka), `28` Aithings/TCP trực tiếp, `29` Smbox. Xem `DeviceInfo.AlterStorageId` + `IsSourceWinning` (Kafka bị bỏ qua khi xe đang ở Smbox). |
| Gói realtime vs history | So timestamp gói với `device.DateTime`. Cũ hơn `TIME_CHECK_PACKAGE_IS_HISTORY` (300s) ⇒ đưa vào **history pool**, xử lý sau trên một "shadow device" để không làm hỏng trạng thái realtime. |
| `PackageTypes` | Danh sách loại gói đã áp từ lần push trước (GPS, Speed, SIM, OBD, Driver…) – quyết định có tạo ZData/ZSpeed hay query MySQL không. |
| `IsLog` | Bật ghi log chi tiết cho riêng 1 thiết bị (`v1/data/device/set-debug-mode`); tự tắt sau 1 ngày. Log ở `device-packages/<processor>/<yyyyMMdd>/<imei>.txt`. |
| Múi giờ | Code mặc định **GMT+7** khắp nơi (`DateTime.UtcNow.AddHours(7)`); `DeviceInfo.DateTime` là giờ GMT+7. Lịch job dùng `DateTime.Now` (giờ máy chủ). |

---

## 7. Chạy local

```powershell
cd "D:\MyData\VNET\Projects\TopGPS\V3\New folder\ServerHandleSV"
dotnet build
dotnet run        # thư mục làm việc = thư mục project ⇒ dùng config.txt tại đây
```

Hoặc chạy file đã build (thư mục làm việc phải chứa `config.txt`):

```powershell
cd bin\Debug\net8.0
dotnet VNET_AT_Backend.dll
```

Publish lên Linux (bản gốc chạy Linux – có `librdkafka.so` trong Release):

```powershell
dotnet publish -c Release -r linux-x64 --self-contained false -o publish
```

Nên tạo sẵn thư mục `txt/` cạnh file chạy – `Logger.exLog` ghi vào `txt/exLog.txt` nhưng `Main` không tạo thư mục này (thiếu thì log exception bị nuốt im lặng).
