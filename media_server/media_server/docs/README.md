# VNET_MEDIA_SERVER — Tài liệu hệ thống

API phục vụ **ảnh camera** và **video** của thiết bị GPS (TopGPS V3), viết bằng ASP.NET Core 8.
Đây là bản thay thế cho `flask_media_server.py` (cùng thư mục cha) — giữ nguyên đường dẫn API và format JSON để client cũ không phải sửa.

Source trong thư mục này được **dịch ngược bằng ILSpy** từ `media_server_release/VNET_MEDIA_SERVER.dll`, đã được sửa để build/chạy lại được (xem [§1](#1-những-gì-đã-sửa-sau-khi-dịch-ngược)).

**Bộ tài liệu:**

| File | Đọc khi |
|---|---|
| `README.md` (file này) | Tổng quan: build/deploy, config, quy ước file trên đĩa, API, lưu ý |
| [FLOWS.md](FLOWS.md) | Muốn biết **code chạy thế nào**: sơ đồ flow từng endpoint tới mức hàm/dòng, cache, parse tên file, bảng tra lỗi → chỗ ném ra |
| [CODE_MAP.md](CODE_MAP.md) | Muốn **sửa code**: từng file làm gì, ai gọi, sửa X ảnh hưởng tới API nào, checklist trước deploy |

---

## Mục lục
1. [Những gì đã sửa sau khi dịch ngược](#1-những-gì-đã-sửa-sau-khi-dịch-ngược)
2. [Build, chạy, deploy](#2-build-chạy-deploy)
3. [Cấu hình `config.txt`](#3-cấu-hình-configtxt)
4. [Kiến trúc & cấu trúc thư mục code](#4-kiến-trúc--cấu-trúc-thư-mục-code)
5. [Quy ước lưu file trên đĩa](#5-quy-ước-lưu-file-trên-đĩa)
6. [API chi tiết + flow từng endpoint](#6-api-chi-tiết--flow-từng-endpoint)
7. [Cơ chế cache ảnh mới nhất (`LatestImageIndex`)](#7-cơ-chế-cache-ảnh-mới-nhất-latestimageindex)
8. [Thống kê request & log](#8-thống-kê-request--log)
9. [Những điểm cần lưu ý](#9-những-điểm-cần-lưu-ý)
10. [Cẩm nang sửa code thường gặp](#10-cẩm-nang-sửa-code-thường-gặp)

---

## 1. Những gì đã sửa sau khi dịch ngược

Chỉ sửa lỗi do công cụ dịch ngược, **không đổi logic nghiệp vụ**.

| File | Vấn đề | Đã sửa |
|---|---|---|
| `VNET_MEDIA_SERVER.csproj` | `TargetFramework=netcoreapp8.0` (tên cũ), `LangVersion 11`, tham chiếu `MetadataExtractor.dll` bằng `HintPath` (thiếu `XmpCore.dll` khi chạy), không bật nullable → hàng loạt warning CS8632 | `net8.0`, `LangVersion latest`, `Nullable=annotations`, dùng `PackageReference MetadataExtractor 2.8.1` (đúng version trong `deps.json` bản release, tự kéo `XmpCore 6.1.10.1`). Thêm `ServerGarbageCollection`, `InvariantGlobalization` giống `runtimeconfig.json` bản release. Tự copy `config.txt` ra thư mục build nếu có. |
| `Properties/AssemblyInfo.cs` | `[module: RefSafetyRules(11)]` — attribute do compiler tự sinh, không được viết tay → **lỗi CS8335** | Xoá dòng đó. |
| `VNET_MEDIA_SERVER.DAO/ImageStorage.cs` | ILSpy không dịch được `yield return` (`//yield-return decompiler failed`) → sinh ra class state machine `_003CDateDirCandidates_003Ed__14` khó đọc | Viết lại `DateDirCandidates()` bằng `yield return`, logic tương đương 1-1. |
| `config.example.txt` (mới) | — | Copy từ `media_server_release/config.txt` làm mẫu. |

Các dấu vết vô hại khác của ILSpy vẫn còn (có thể dọn dần khi sửa):
- Biến copy trước lambda: `string imei2 = imei;` … — do compiler tạo closure, xoá đi dùng thẳng `imei` vẫn đúng.
- Tuple `request.Item1/Item2/Item3` trong `ImageService` — vốn là `request.imei / request.file_name / request.parsed`.
- Hằng số đã được inline (ví dụ `"image/jpeg"` thay vì `MediaConstants.JPEG_MIME_TYPE`, `"\u001b[36m"` thay vì `ConsoleColorizer.CYAN`). Khai báo hằng vẫn còn, có thể thay ngược lại.
- Comment gốc bị mất hoàn toàn.

Đã chạy thử (smoke test) cả 7 endpoint với dữ liệu giả → đều trả kết quả đúng.

### 1b. Các sửa đổi logic sau đó (sửa rủi ro mục 9)

| # | Sửa | File | Ảnh hưởng tới client cũ |
|---|---|---|---|
| 1 | `DELETE /image` và `/debug-scan` yêu cầu header `X-Api-Key` **khi** đặt `ADMIN_API_KEY`. Sai/thiếu → `401 Unauthorized` | `Utils/AdminKeyGuard.cs` (mới), `ImageController`, `DebugScanController`, `SystemConfig` | Không, nếu để trống `ADMIN_API_KEY`. Đặt khoá thì client gọi DELETE phải gửi header |
| 2 | `/images` giới hạn khoảng `from..to` tối đa `IMAGES_MAX_DAYS` ngày (mặc định 366). Vượt → `400 Time range too long. Maximum is N days` | `ImageListQueryParser.Parse`, `ImageService`, `SystemConfig` | Chỉ request quá dài mới bị chặn |
| 3 | `image_url` (cả `/images` và `/lastphoto`) URL-encode `imei` và `filename` | `Utils/ImageUrl.cs` (mới) | Tên file thường không đổi; tên có `&`, `#`, `+`, dấu cách… giờ mới mở được |
| 4 | `update_time_utc` dùng giờ UTC thật của file; `last_modified` (video) luôn hiển thị giờ VN | `ImageStorage.GetUpdateTimeUnixUtc`, `VideoService.GetVideoStatus` | Server đặt giờ VN → kết quả y hệt cũ; server đặt UTC → hết lệch 7 tiếng |

---

## 2. Build, chạy, deploy

Yêu cầu: .NET SDK 8 trở lên (máy đang có 8.0.407).

```powershell
dotnet build
```

Chạy local: tạo `config.txt` cạnh `.csproj` (copy từ `config.example.txt`, sửa `MEDIA_BASE_DIRS`, `VIDEO_BASE_DIR` trỏ vào thư mục trên máy), rồi:

```powershell
dotnet run
```

> `config.txt` được đọc từ **thư mục chứa file chạy** (`AppContext.BaseDirectory`), không phải thư mục hiện hành. Khi `dotnet run` thì là `bin/Debug/net8.0/` — csproj đã cấu hình tự copy `config.txt` vào đó. Không có file → dùng giá trị mặc định trong `SystemConfig.cs` (cổng **5556**).
> `launchSettings.json` có cổng 38252/38253 nhưng **bị ghi đè** bởi `LISTEN_URL` (`UseUrls` trong `Program.cs`).

Build bản deploy giống bản release đang chạy (Linux x64, cần runtime ASP.NET Core 8 trên server):

```powershell
dotnet publish -c Release -r linux-x64 --self-contained false -o publish
```

Copy thư mục `publish/` + `config.txt` lên server, chạy `./VNET_MEDIA_SERVER` (thường dưới systemd). Có thể đặt nginx phía trước (xem `USE_X_ACCEL_REDIRECT`).

---

## 3. Cấu hình `config.txt`

Format `KEY=VALUE`, dòng bắt đầu `#` là comment, key không phân biệt hoa thường. Đọc trong [SystemConfig.cs](../VNET_MEDIA_SERVER.Utils/SystemConfig.cs).

| Key | Mặc định | Ý nghĩa |
|---|---|---|
| `LISTEN_URL` | `http://0.0.0.0:5556` | Địa chỉ Kestrel lắng nghe (bản release đang dùng 5555). |
| `MEDIA_BASE_DIRS` | `/data/media/images,/data/media1/images` | Danh sách thư mục gốc chứa ảnh, cách nhau dấu phẩy. **Thứ tự có ý nghĩa** (xem §5). |
| `VIDEO_BASE_DIR` | `/data/media/qcvn-videos` | Thư mục gốc video. |
| `VIDEO_STABLE_SECONDS` | `30` | Video sửa đổi trong N giây gần nhất coi là "đang upload".  |
| `LATEST_CACHE_SECONDS` | `10` | TTL cache ảnh mới nhất của mỗi IMEI. `0` = luôn kiểm tra lại. |
| `LASTPHOTO_MAX_PARALLELISM` | `8` | Số IMEI xử lý song song trong 1 request `/lastphoto`. |
| `USE_X_ACCEL_REDIRECT` | `false` | `true` → không tự gửi file mà trả header `X-Accel-Redirect` để nginx gửi. |
| `X_ACCEL_PREFIX` | `/internal-files` | Tiền tố location `internal` của nginx. |
| `LOG_LEVEL` | `Information` | `Trace/Debug/Information/Warning/Error`. Log của `Microsoft.AspNetCore` luôn ≥ Warning. |
| `REQUEST_STATS_INTERVAL_SECONDS` | `10` | Chu kỳ in thống kê request. `0` = tắt hẳn (không đăng ký middleware). |
| `LOG_COLOR` | `auto` | `true/false` ép bật/tắt màu console; `auto` = chỉ màu khi output không bị redirect. |
| `ADMIN_API_KEY` | *(trống)* | Khoá bảo vệ `DELETE /image` và `/debug-scan` (header `X-Api-Key`). Trống = không kiểm tra. **Nên đặt khi chạy thật.** |
| `IMAGES_MAX_DAYS` | `366` | Số ngày tối đa của khoảng `from..to` trong `/images`. `0` = không giới hạn. |

---

## 4. Kiến trúc & cấu trúc thư mục code

Kiến trúc 3 lớp đơn giản, **không có DB** — "database" chính là cây thư mục file. Tất cả service đăng ký **Singleton** (`Program.RegisterServices`).

```mermaid
flowchart LR
    Client -->|HTTP| MW[RequestStatsMiddleware]
    MW --> C[Controllers<br/>ImageController / LastPhotoController<br/>VideoController / DebugScanController]
    C -->|Execute: bắt lỗi -> text/plain| S[Services<br/>ImageService / LastPhotoService<br/>VideoService / DebugScanService]
    S --> IDX[LatestImageIndex<br/>cache ảnh mới nhất]
    S --> DAO[ImageStorage<br/>truy cập file system]
    IDX --> DAO
    S --> EXIF[ExifInfoReader<br/>MetadataExtractor]
    C --> FR[MediaFileResponder<br/>gửi file / X-Accel-Redirect]
    DAO --> FS[(Ổ đĩa<br/>MEDIA_BASE_DIRS<br/>VIDEO_BASE_DIR)]
```

| Thư mục (namespace) | Vai trò | File chính |
|---|---|---|
| `VNET_MEDIA_SERVER/` | Entry point: đọc config, thread pool, logging, DI, map controller | `Program.cs` |
| `.Controllers/` | Định nghĩa route, nhận query string, gọi service. `MediaControllerBase.Execute()` chuyển exception thành HTTP response | `ImageController`, `LastPhotoController`, `VideoController`, `DebugScanController` |
| `.Services/` | Logic nghiệp vụ từng nhóm API | `ImageService`, `LastPhotoService`, `VideoService`, `DebugScanService`, `RequestStatsReporter` (background) |
| `.DAO/` | Mọi thao tác đọc/ghi thư mục, file | `ImageStorage` |
| `.Dataflows/` | Cấu trúc dữ liệu trong RAM: cache index ảnh, bộ đếm thống kê | `LatestImageIndex`, `ImeiIndexState`, `IndexSnapshot`, `DateDirSummary`, `RequestStatsCollector`, `EndpointRequestStats` |
| `.Models/`, `.Models.*` | DTO request/response, hằng số | `MediaConstants`, `ParsedImageName`, `LatestImageEntry`, `ImageInfo`, … |
| `.Exceptions/` | `MediaRequestException(statusCode, message)` — ném ra là trả về đúng mã HTTP đó | |
| `.Utils/` | Parse tên file, timestamp, query, EXIF, chống path traversal, gửi file, màu console, config | `ImageFileName`, `TimestampParser`, `ImageListQueryParser`, `ChannelName`, `ExifInfoReader`, `ExifValueParser`, `PathGuard`, `MediaFileResponder`, `VnTime`, `SystemConfig` |

**Xử lý lỗi thống nhất** ([MediaControllerBase.cs](../VNET_MEDIA_SERVER.Controllers/MediaControllerBase.cs)):
- `MediaRequestException` → trả `status_code` + message dạng `text/plain`.
- Exception khác → log error, trả `500 Internal Server Error`.

**JSON**: `PropertyNamingPolicy = null` → tên field giữ nguyên tên property (snake_case), riêng `/lastphoto` dùng `[JsonPropertyName]` PascalCase.

---

## 5. Quy ước lưu file trên đĩa

### 5.1. Ảnh

```
{MEDIA_BASE_DIR}/{imei}/{thư mục ngày}/{tên file}.jpg|.jpeg
```

- Có nhiều `MEDIA_BASE_DIRS`; một IMEI có thể có ảnh rải ở nhiều base dir.
- Thư mục ngày chấp nhận **2 dạng**: `yy-MM-dd` (vd `25-12-01`, chuẩn) và `yyyy-MM-dd` (vd `2025-12-01`).
- Chỉ nhận file đuôi **`.jpg` / `.jpeg` chữ thường**, bỏ file/thư mục bắt đầu bằng `.`.
- Khi tìm 1 file cụ thể (`ImageStorage.FindImagePath`): thử lần lượt `[thư mục ngày tính từ tên file, dạng còn lại]` × `[base dir theo thứ tự config]`, trả về file **đầu tiên tồn tại**.
- Ảnh xoá mềm được chuyển sang `{cha của base dir}/deleted_images/{imei}/{thư mục ngày}/` (vd `/data/media/images` → `/data/media/deleted_images`).

### 5.2. Hai định dạng tên file ảnh ([ImageFileName.cs](../VNET_MEDIA_SERVER.Utils/ImageFileName.cs))

Tên file (bỏ đuôi) được tách theo dấu `_`. `parts[0]` luôn là **channel** (tên camera, vd `CH1`).

| | Định dạng **mới** | Định dạng **cũ** |
|---|---|---|
| Mẫu | `{channel}_{yyyyMMddHHmmss}_{lat}_{lon}_{speed}_{driver_name}_{driver_license}.jpg` | `{channel}_{yyMMdd-HHmmss}[_...].jpeg` |
| Ví dụ | `CH1_20251201083000_21.0285_105.8542_40_Nguyen-Van-A_B2123.jpg` | `CH1_251201-100000.jpeg` |
| Nhận diện | `parts[1]` dài 14, toàn số, có ≥ 6 phần | `parts[1]` dài 13 và ký tự thứ 7 là `-` |
| GPS, tài xế | Lấy từ tên file. `None`/rỗng → null. `-` trong tên tài xế → dấu cách. `driver_license` có thể thiếu | **Đọc EXIF** trong file: GPS từ GPS IFD, tài xế từ `ImageDescription` dạng JSON `{"driver_name":..., "driver_code":...}` |
| Tốc độ | `parts[4]` (int) | Không có (null) |

- Năm 2 số (định dạng cũ): `< 69` → 20xx, ngược lại 19xx.
- **sort_key** = chuỗi 14 số `yyyyMMddHHmmss` (cả 2 định dạng quy về cùng dạng) → so sánh chuỗi để biết ảnh nào mới hơn; bằng nhau thì so tên file ([LatestImageEntry.IsNewerThan](../VNET_MEDIA_SERVER.Models/LatestImageEntry.cs)).
- Thời gian trong tên file được hiểu là **giờ Việt Nam (UTC+7)**; `VnTime.ToUnixUtc` đổi ra Unix timestamp.

### 5.3. Channel / camera ([ChannelName.cs](../VNET_MEDIA_SERVER.Utils/ChannelName.cs))

- `camera_id` = **tất cả chữ số** trong tên channel ghép lại (`CH1` → 1, `cam02` → 2, không có số → 0).
- Lọc theo `prefix` (tham số query): có thể nhiều giá trị cách dấu phẩy; khớp khi **trùng tên** hoặc **trùng camera_id** (vd `prefix=1` khớp `CH1`, `CAM1`).

### 5.4. Video

```
{VIDEO_BASE_DIR}/{imei}/{filename}
```
Trạng thái ([VideoService.ClassifyUpload](../VNET_MEDIA_SERVER.Services/VideoService.cs)):
- `not_found`: không có file.
- `uploading`: size = 0 **hoặc** sửa đổi trong `VIDEO_STABLE_SECONDS` giây gần đây.
- `ready`: còn lại.

---

## 6. API chi tiết + flow từng endpoint

Tóm tắt:

| Method | Route | Mục đích | Trả về |
|---|---|---|---|
| GET/HEAD | `/images` | Danh sách ảnh của 1 IMEI trong khoảng thời gian, có phân trang | JSON |
| GET/HEAD | `/image` | Lấy file ảnh theo tên | `image/jpeg` (cache 1 năm) |
| DELETE | `/image` | Xoá mềm 1 ảnh | JSON |
| GET/HEAD | `/latest-images` | File ảnh mới nhất của 1 IMEI | `image/jpeg` (`no-cache`) |
| GET/HEAD | `/lastphoto` | Ảnh mới nhất mỗi camera của nhiều IMEI | JSON PascalCase |
| GET/HEAD | `/download-video` | Tải file video | file (attachment) |
| GET | `/video-status` | Trạng thái video | JSON |
| GET/HEAD | `/debug-scan` | Debug: liệt kê thư mục, thử parse tên file | JSON |

`DELETE /image` và `/debug-scan` cần header `X-Api-Key: <ADMIN_API_KEY>` nếu đã đặt khoá trong config (sai/thiếu → `401 Unauthorized`).

Mọi lỗi nghiệp vụ trả **`text/plain`** (vd `400 Missing imei parameter`), riêng `/lastphoto` thiếu tham số trả JSON `{"Status":400,...}`.
`imei` và `filename` chứa `..`, `/`, `\` → `400 Invalid imei` / `Invalid filename` ([PathGuard](../VNET_MEDIA_SERVER.Utils/PathGuard.cs)).

### 6.1. `GET /images` — danh sách ảnh

Query:

| Tham số | Bắt buộc | Ghi chú |
|---|---|---|
| `imei` | ✔ | |
| `from`, `to` | ✔ | Định dạng `yyyy-M-d H:m:s` (vd `2025-12-01 00:00:00`), giờ VN, **bao gồm 2 đầu**. Tối đa `IMAGES_MAX_DAYS` ngày |
| `prefix` | | Lọc channel (§5.3) |
| `page_size` | | Không có / không phải số / ≤ 0 → trả **toàn bộ** |
| `page_no` | | Mặc định 1; < 1 → 400; > `total_pages` → 400 |
| `order_by` | | `asc` (mặc định) / `desc` theo thời gian, cùng thời gian thì theo channel |

Flow ([ImageService.ListImages](../VNET_MEDIA_SERVER.Services/ImageService.cs)):

```mermaid
flowchart TD
    A[ImageListQueryParser.Parse<br/>validate + parse tham số] --> B{IMEI có thư mục<br/>ở base dir nào?}
    B -- không --> R0[Trả danh sách rỗng 200]
    B -- có --> C[DateDirsInRange: mọi ngày from..to<br/>x 2 định dạng yy-MM-dd / yyyy-MM-dd]
    C --> D[Duyệt base dir x thư mục ngày<br/>liệt kê *.jpg/*.jpeg]
    D --> E[Parse tên file + lọc channel + lọc from..to<br/>trùng tên file: giữ bản gặp trước]
    E --> F[Sắp xếp theo timestamp asc/desc, rồi channel<br/>đánh id = 1..N]
    F --> G[Phân trang]
    G --> H[Mỗi ảnh trong trang: lấy GPS/tài xế<br/>từ tên file hoặc EXIF]
    H --> R[JSON]
```

Response mẫu:
```json
{
  "images": [{
    "id": 1, "filename": "CH1_20251201083000_21.0285_105.8542_40_Nguyen-Van-A_B2123.jpg",
    "timestamp": "2025-12-01 08:30:00", "time_stamp_utc": 1764552600,
    "update_time_utc": 1764552610,
    "latitude": 21.0285, "longitude": 105.8542, "speed": 40,
    "camera_name": "CH1", "driver_name": "Nguyen Van A", "driver_license": "B2123",
    "image_url": "/image?imei=123456&filename=CH1_2025...jpg"
  }],
  "count": 3, "page_size": 2, "page_no": 1, "total_pages": 2
}
```
- `count` = tổng số ảnh khớp (trước phân trang). `id` là số thứ tự trong toàn bộ kết quả.
- `update_time_utc` = thời điểm sửa file trên đĩa (Unix timestamp UTC thật).
- `image_url` đã được URL-encode — client dùng nguyên chuỗi này, không encode thêm.
- EXIF chỉ đọc cho ảnh **trong trang hiện tại** (đỡ tốn IO).

### 6.2. `GET /image` — lấy file ảnh

Query: `imei`, `filename` (bắt buộc). Flow:
1. Validate, `Uri.UnescapeDataString(filename)`, chặn path traversal.
2. Parse tên file (§5.2) → không parse được → `400 Cannot parse filename format...`.
3. Tính thư mục ngày từ timestamp trong tên → `ImageStorage.FindImagePath` (thử 2 dạng thư mục ngày × các base dir).
4. Không thấy → `404 Image file not found`. Thấy → `MediaFileResponder.Send` với `Cache-Control: public, max-age=31536000, immutable` (hỗ trợ Range, Last-Modified).

### 6.3. `DELETE /image` — xoá mềm

Query giống `/image`. Với **mọi** base dir × dạng thư mục ngày, nếu file tồn tại → `File.Move` sang `deleted_images/...` (ghi đè nếu đã có). Trả:
```json
{"imei":"123456","filename":"CH2_....jpg","deleted_count":1}
```
`deleted_count = 0` → `404`.

### 6.4. `GET /latest-images` — file ảnh mới nhất

Query: `imei` (bắt buộc), `prefix` (lọc channel).
1. `LatestImageIndex.GetLatestForImei(imei, prefix)` → ảnh mới nhất **từng channel** (gộp mọi base dir, dùng cache §7).
2. Chọn ảnh mới nhất trong các channel.
3. Kiểm tra lại file còn tồn tại (`FindImagePath`) → gửi file với `Cache-Control: no-cache`. Không có → `404 No file found`.

### 6.5. `GET /lastphoto` — ảnh mới nhất mỗi camera, nhiều IMEI

Query: `imeis` (danh sách cách dấu phẩy) hoặc `imei`; `prefix` (lọc channel).

Flow ([LastPhotoService](../VNET_MEDIA_SERVER.Services/LastPhotoService.cs)):
1. Thiếu cả 2 → HTTP 400, JSON `{"Status":400,"Message":"imeis parameter required","Data":[]}`.
2. Xử lý các IMEI **song song** (`Parallel.For`, tối đa `LASTPHOTO_MAX_PARALLELISM`). IMEI không hợp lệ → bỏ qua, không báo lỗi.
3. Mỗi IMEI: lấy ảnh mới nhất mỗi channel từ `LatestImageIndex` → **gom theo camera_id** (`#1`, `#2`…; channel không có số thì giữ theo tên) → mỗi camera giữ 1 ảnh mới nhất → sắp theo tên channel.
4. Lấy GPS/tài xế (cache vào `entry.cached_info` để lần sau khỏi đọc EXIF lại).
5. Gộp kết quả theo thứ tự IMEI truyền vào.

Response (PascalCase — format của hệ thống cũ, nhiều field luôn mặc định 0/""):
```json
{"Status":200,"Message":"OK","Data":[{
  "Id":0,"UserId":0,"DeviceId":0,"CameraId":1,"TimestampUtc":1764558000,
  "Latitude":0,"Longitude":0,"Address":"",
  "ImageUrl":"/image?imei=123456&filename=CH1_251201-100000.jpeg",
  "CameraName":"CH1","DeviceImei":"123456","DeviceName":"",
  "DriverName":"","DriverLicense":"","Speed":0}]}
```
Không có GPS → `0`; không có tài xế → `""`; không có speed → `0`.

### 6.6. `GET /download-video`

Query: `imei`, `filename`. Không có → `404 Video file not found`; đang upload → `409 Video is still uploading`; ngược lại gửi file với `Content-Disposition: attachment`, content-type theo đuôi (`.mp4 .avi .mkv .mov .wmv .flv .webm`, khác → `application/octet-stream`).

### 6.7. `GET /video-status`

```json
{"imei":"123456","filename":"a.mp4","status":"ready","size":2048,"last_modified":"2025-12-01 16:21:37"}
```
`status`: `ready | uploading | not_found` (§5.4). `last_modified` theo giờ VN (GMT+7).

### 6.8. `GET /debug-scan`

Query: `imei` (tuỳ chọn), `limit` (mặc định 5). Với mỗi base dir: tồn tại không, số thư mục con, mẫu tên; nếu có `imei`: liệt kê thư mục ngày, file, và **thử parse** từng tên file (`format: "moi"/"cu"`, `parsed`, `date_dir_mong_doi`…). Dùng để kiểm tra vì sao một ảnh không hiện ra.

---

## 7. Cơ chế cache ảnh mới nhất (`LatestImageIndex`)

Dùng cho `/latest-images` và `/lastphoto` — 2 API bị gọi nhiều nhất (polling) nên không thể quét đĩa mỗi lần. File: [LatestImageIndex.cs](../VNET_MEDIA_SERVER.Dataflows/LatestImageIndex.cs).

```mermaid
flowchart TD
    Q[GetLatestByChannel imeiDir] --> F{Snapshot còn hạn?<br/>now - refreshed_at < LATEST_CACHE_SECONDS}
    F -- có --> RET[Trả snapshot<br/>không khoá, không IO]
    F -- không --> L[lock theo từng imeiDir<br/>kiểm tra lại lần 2]
    L --> E{imeiDir tồn tại?}
    E -- không --> RM[Xoá state, trả rỗng]
    E -- có --> S[Liệt kê thư mục ngày]
    S --> M{mtime thư mục ngày<br/>như lần trước?}
    M -- giống --> KEEP[Dùng lại DateDirSummary cũ]
    M -- khác/mới --> SCAN[Quét file trong thư mục ngày<br/>giữ ảnh mới nhất mỗi channel]
    KEEP --> MERGE[Gộp mọi thư mục ngày<br/>-> mới nhất mỗi channel]
    SCAN --> MERGE
    MERGE --> PUB[Publish snapshot mới volatile]
```

Điểm chính:
- State lưu **theo đường dẫn** `{base_dir}/{imei}` (`ConcurrentDictionary`); nhiều base dir thì mỗi cái 1 state, gộp ở `GetLatestForImei`.
- **2 tầng cache**: (1) snapshot TTL `LATEST_CACHE_SECONDS`; (2) khi hết hạn, chỉ quét lại thư mục ngày có **mtime thay đổi** (thêm/xoá/đổi tên file làm đổi mtime thư mục) — thư mục ngày cũ gần như không bao giờ quét lại.
- Double-checked locking: đọc snapshot không cần lock; chỉ 1 thread refresh mỗi IMEI.
- Tên file không khớp định dạng nào → bị bỏ qua trong index.
- Lọc `prefix` áp dụng **sau** khi lấy từ cache.

---

## 8. Thống kê request & log

- `RequestStatsMiddleware` đo mỗi request: tên endpoint (route pattern, không match → `(unmatched)`), status code, thời gian xử lý.
- `RequestStatsCollector` đếm bằng `Interlocked`; mỗi chu kỳ `RequestStatsReporter` (BackgroundService) **đổi bảng mới** (`Interlocked.Exchange`) rồi in:
  ```
  [RequestStats] 10s qua: tong 10 request | thanh cong 8 | that bai 2 | loi 0
  [RequestStats]   /image: 3 request | ... | avg 2ms max 3ms | status 200=2 400=1
  ```
  thành công = 2xx/3xx, thất bại = 4xx, lỗi = 5xx.
- Khởi động: log danh sách base dir và trạng thái `[OK]` / `[KHONG TON TAI]` / `[KHONG DOC DUOC]`.
- `Program.ConfigureThreadPool`: min worker threads = số core × 8 (vì code IO đồng bộ, tránh thread pool starvation).

---

## 9. Những điểm cần lưu ý

Phát hiện khi đọc code. Mục 1–4 đã sửa (xem §1b), các mục còn lại **chưa sửa**:

1. ✅ **Đã sửa (cần bật):** ~~Không có xác thực.~~ Đặt `ADMIN_API_KEY` để khoá `DELETE /image` và `/debug-scan`. Các API đọc ảnh/video vẫn mở — nên chặn cổng bằng firewall/nginx, chỉ cho hệ thống nội bộ gọi.
2. ✅ **Đã sửa (`IMAGES_MAX_DAYS`):** ~~Khoảng thời gian `/images` không giới hạn.~~ `from=0001-01-01...&to=9999-12-31...` → `DateDirsInRange` sinh ~7 triệu tên thư mục × số base dir lần kiểm tra → request rất chậm, có thể làm treo server. Nên giới hạn số ngày tối đa.
3. ✅ **Đã sửa:** ~~`image_url` không URL-encode `filename`.~~ Tên tài xế có ký tự đặc biệt (`&`, `#`, `+`, dấu cách, tiếng Việt) → URL hỏng phía client.
4. ✅ **Đã sửa:** ~~Giờ server phải là giờ VN.~~ `update_time_utc` (`/images`) dùng `File.GetLastWriteTime` (giờ local) rồi coi như UTC+7; `last_modified` của `/video-status` cũng giờ local. Server đặt TZ=UTC → lệch 7 tiếng.
5. **`page_size` không hợp lệ/≤ 0 → trả toàn bộ ảnh** (có thể hàng chục nghìn, mỗi ảnh định dạng cũ còn đọc EXIF).
6. **`from > to`** → trả rỗng, không báo lỗi.
7. **Đuôi file phân biệt hoa thường**: `.JPG` bị bỏ qua.
8. **`camera_id` ghép mọi chữ số**: channel `CH1A2` → 12; `prefix=1` khớp cả `CH1`, `CAM1`, `1`.
9. **`/lastphoto`**: IMEI không hợp lệ bị bỏ qua im lặng; luôn trả HTTP 200 kể cả không có ảnh nào.
10. `DELETE /image` dùng `File.Move(..., overwrite: true)` → xoá 2 lần cùng tên sẽ ghi đè bản trong `deleted_images`.
11. Cache `LatestImageIndex` giữ state của mọi IMEI đã từng được hỏi (miễn thư mục còn tồn tại) → RAM tăng theo số IMEI × số thư mục ngày, không bao giờ dọn.
12. `ImageService.ParseImageRequest` gọi `Uri.UnescapeDataString` trên giá trị ASP.NET đã decode sẵn → decode 2 lần (tên file chứa `%` thật sẽ bị hiểu sai). Không gây lỗ hổng vì `PathGuard` kiểm tra **sau** khi decode.

---

## 10. Cẩm nang sửa code thường gặp

| Muốn… | Sửa ở đâu |
|---|---|
| Thêm endpoint mới | Tạo method trong controller (kế thừa `MediaControllerBase`, bọc trong `Execute(...)`), logic đặt trong service mới/cũ; service mới nhớ `services.AddSingleton<...>()` trong `Program.RegisterServices`. Báo lỗi bằng `throw new MediaRequestException(code, "message")`. |
| Thêm tham số config | Thêm property trong `SystemConfig` + đọc trong `Apply()`; inject `SystemConfig` vào constructor nơi cần dùng. |
| Hỗ trợ định dạng tên file ảnh mới | `ImageFileName` (nhận diện + `Parse` + `TryGetSortKey`) và `TimestampParser`. Nhớ đảm bảo `sort_key` vẫn là 14 số `yyyyMMddHHmmss` để so sánh với định dạng khác. |
| Thêm đuôi ảnh (`.png`, `.JPG`…) | `MediaConstants.IMAGE_EXTENSIONS` (so sánh hiện tại phân biệt hoa thường — `ImageFileName.IsImageFile`). |
| Thêm dạng thư mục ngày | `MediaConstants.DATE_DIR_FORMATS` (dùng cho cả tìm file và `/images`). |
| Đổi field trả về `/images` | `Models.Image/ImageItemResponse` + `ImageService.BuildItem`. |
| Đổi field `/lastphoto` | `Models.LastPhoto/LastPhotoItem` (giữ `[JsonPropertyName]` nếu client cũ cần PascalCase) + `LastPhotoService.BuildPhoto`. |
| Đổi cách đọc tài xế/GPS từ EXIF | `ExifInfoReader.BuildInfo`, `ExifValueParser`. |
| Đổi thư mục xoá mềm | `ImageStorage.GetDeletedImagesDir`, `SoftDeleteImage`. |
| Thêm định dạng video | `VideoService.VIDEO_CONTENT_TYPES`. |
| Gửi file qua nginx | `USE_X_ACCEL_REDIRECT=true`, cấu hình nginx `location /internal-files/ { internal; alias /; }` (prefix + đường dẫn tuyệt đối của file). Code ở `MediaFileResponder.RedirectToNginx`. |

Kiểm tra nhanh sau khi sửa (thay IMEI/thời gian thật):

```powershell
curl "http://localhost:5556/images?imei=123456&from=2025-12-01%2000:00:00&to=2025-12-01%2023:59:59&page_size=10"
```

```powershell
curl "http://localhost:5556/lastphoto?imeis=123456,654321"
```

```powershell
curl "http://localhost:5556/debug-scan?imei=123456"
```
