# 01 — Kiến trúc & khởi động

## Cấu trúc thư mục

Mỗi thư mục tương ứng một namespace (tên thư mục = tên namespace).

| Thư mục | Vai trò | File quan trọng |
|---|---|---|
| `VNET_REPORT_APIS/` | Entry point, cấu hình, **toàn bộ logic báo cáo**, hằng số | `Program.cs`, `Startup.cs`, `ReportLogic.cs` (~3000 dòng), `Constants.cs` |
| `VNET_REPORT_APIS.Controllers/` | HTTP endpoint | `DataController.cs` (mọi báo cáo), `PingController.cs` |
| `VNET_REPORT_APIS.Middlewares/` | Xác thực token | `TokenVerifier.cs` |
| `VNET_REPORT_APIS.Dao/` | Truy cập DB | `MysqlCommon.cs`, `MongoCommon.cs`, `PostgisCommon.cs` |
| `VNET_REPORT_APIS.Dataflows/` | Job chạy nền | `JobSchedule.cs` |
| `VNET_REPORT_APIS.Connectors/` | Tra địa chỉ từ toạ độ | `AddressLookup.cs`, `CommuneLocator.cs` |
| `VNET_REPORT_APIS.Models/` | Entity đọc từ MySQL + khuôn trả về | `DeviceInfo.cs`, `VitriotoUser.cs`, `VitriotoLocation.cs`, `ReportTemplate.cs` |
| `VNET_REPORT_APIS.Models.Common/` | Bản ghi dữ liệu thô từ Mongo | `ZData.cs` |
| `VNET_REPORT_APIS.Models.DeviceData/` | ZSpeed, ZDriver, trạm thu phí | |
| `VNET_REPORT_APIS.Models.ReportModel/` | **Một class / báo cáo**, tính chỉ số | `BC01DataModel.cs` … `BC48DataModel.cs`, `ReportDataModelAbstract.cs` |
| `VNET_REPORT_APIS.Models.Others/` | Model phụ (phần lớn ít dùng, kế thừa từ dự án khác) | |
| `VNET_REPORT_APIS.Utils/` | Hàm tiện ích | `FuelUtils.cs`, `ReportUtils.cs`, `DeviceDataProcess.cs`, `MF.cs`, `AES.cs`, `TollStationUtils.cs`, `GeoLocationUtils.cs` |

## Flow khởi động (`Program.Main`)

```mermaid
flowchart TD
    A[Main] --> B[Tạo thư mục logs/]
    B --> C[ReadConfig<br/>đọc config.txt]
    C --> D{CheckAllConnection<br/>MySQL, Mongo, Mongo backup, PostGIS}
    D -- MySQL / Mongo lỗi --> X[Environment.Exit 0]
    D -- OK<br/>PostGIS lỗi chỉ log, không thoát --> E[MysqlCommon.MigrateCreateTableDB<br/>MigrateAlterTableDB<br/>hiện đang rỗng]
    E --> F[MongoCommon.CreateMongoDBCollectionsIfNotExist<br/>tạo tbl_bc01/03/25/26_date_reports + unique index]
    F --> G[Khởi tạo AddressLookup._communeLocator<br/>từ Data/vn_communes.geojson<br/>+ test tra 1 địa chỉ]
    G --> H[CreateTimer: mỗi 1 giây gọi TimerAction]
    H --> I[Chạy Web host trên http://HOST:API_PORT]
    H -.-> J[TimerAction → JobSchedule.RunTask<br/>xem 05-cache-va-job.md]
```

Điểm cần biết:
- **`Data/vn_communes.geojson`** phải nằm cạnh file chạy (thư mục làm việc). Nếu thiếu, chỉ log đỏ và chạy tiếp, nhưng `AddressLookup.TakeAddress` sẽ ném `NullReferenceException` khi cần tra địa chỉ (vì `_communeLocator` null).
- Các kết nối DB được lưu vào **biến static** trong `Program` (`Program.mongoDb`, `Program.backupMongoDb`, `Program.MYSQL_CONNECTION_STRING`, `Program.POSTGIS_CONNECTION_STRING`). Không dùng DI. MySQL/PostGIS mở connection mới mỗi lần query.
- Tên database Mongo lấy từ **phần cuối của connection string** sau dấu `/` (vd `.../vnet_data` → DB `vnet_data`). Không được thêm `?authSource=...` vào cuối, vì sẽ thành tên DB.

## `config.txt`

Định dạng `KEY=VALUE`, dòng bắt đầu bằng `#` là comment.

| Key | Bắt buộc | Ý nghĩa |
|---|---|---|
| `HOST` | ✔ | IP bind (vd `0.0.0.0`) |
| `API_PORT` | ✔ | Cổng HTTP |
| `MYSQL_CONNECTION_STRING` | ✔ | DB `vitrioto`: thiết bị, user, sensor, địa điểm, trạm thu phí |
| `POSTGIS_CONNECTION_STRING` | ✔ (key phải có) | DB GIS tra tên đường / địa chỉ |
| `MONGODB_CONNECTION_STRING` | ✔ | Dữ liệu thô GPS + cache báo cáo |
| `MONGODB_BACKUP_CONNECTION_STRING` | – | Nếu có: dữ liệu **cũ hơn 3 tháng** sẽ đọc từ DB này |

## Pipeline HTTP (`Startup.Configure`)

```
ForwardedHeaders (X-Forwarded-For/Proto)
  → CORS (AllowAnyOrigin/Header/Method)
  → TokenVerifier (middleware tự viết)
  → MVC (attribute routing)
```

JSON dùng **Newtonsoft** với `DefaultContractResolver` → **giữ nguyên tên property** (không camelCase), cộng `CustomDateTimeConverter` cho DateTime.

## Build & chạy

```powershell
dotnet build VNET_REPORT_APIS.sln -c Release
```

```powershell
dotnet run --project VNET_REPORT_APIS.csproj
```

Kiểm tra sống: `GET /ping` (không cần token) → `{ status, version, whatnews }` lấy từ `Constants.api_version` / `Constants.whatnews`. Nhớ tăng 2 giá trị này khi release.
