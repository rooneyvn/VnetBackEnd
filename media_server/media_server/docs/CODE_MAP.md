# VNET_MEDIA_SERVER — Bản đồ code

Tra cứu **từng file**: làm gì, hàm chính, ai gọi nó, và **sửa nó thì ảnh hưởng tới đâu**.
Luồng chạy chi tiết theo từng endpoint: [FLOWS.md](FLOWS.md). Tổng quan + config + API: [README.md](README.md).

---

## Mục lục
1. [Sơ đồ phụ thuộc giữa các class](#1-sơ-đồ-phụ-thuộc-giữa-các-class)
2. [Endpoint → Controller → Service → hàm](#2-endpoint--controller--service--hàm)
3. [Chi tiết từng file](#3-chi-tiết-từng-file)
4. [Sửa X thì ảnh hưởng gì (impact)](#4-sửa-x-thì-ảnh-hưởng-gì)
5. [Checklist trước khi deploy bản sửa](#5-checklist-trước-khi-deploy-bản-sửa)

---

## 1. Sơ đồ phụ thuộc giữa các class

Mũi tên `A --> B` = A gọi/inject B. Tất cả class có constructor đều là Singleton trong DI.

```mermaid
flowchart TD
    subgraph Controllers
      IC[ImageController]
      LC[LastPhotoController]
      VC[VideoController]
      DC[DebugScanController]
      MCB[MediaControllerBase]
    end
    subgraph Services
      IS[ImageService]
      LS[LastPhotoService]
      VS[VideoService]
      DS[DebugScanService]
      RR[RequestStatsReporter]
    end
    subgraph Data
      LII[LatestImageIndex]
      RSC[RequestStatsCollector]
      ST[ImageStorage]
    end
    subgraph Utils
      MFR[MediaFileResponder]
      EIR[ExifInfoReader]
      AKG[AdminKeyGuard]
      IQP[ImageListQueryParser]
      IFN[ImageFileName]
      TP[TimestampParser]
      CN[ChannelName]
      PG[PathGuard]
      IU[ImageUrl]
      VT[VnTime]
      EVP[ExifValueParser]
      CFG[SystemConfig]
      RSM[RequestStatsMiddleware]
    end

    IC & LC & VC & DC -.kế thừa.-> MCB
    IC --> IS & MFR & AKG
    LC --> LS
    VC --> VS & MFR
    DC --> DS & AKG

    IS --> ST & LII & EIR & IQP & IFN & PG & IU & VT
    LS --> LII & EIR & IFN & CN & PG & IU & VT
    VS --> ST & PG
    DS --> ST & IFN & PG
    RR --> RSC

    LII --> ST & IFN & CN
    ST --> IFN
    IQP --> PG
    IFN --> TP & CN
    EIR --> EVP
    RSM --> RSC

    CFG -.config.-> ST & LII & IS & LS & VS & MFR & RR & AKG
```

---

## 2. Endpoint → Controller → Service → hàm

| Endpoint | Controller action | Service | Hàm nặng nhất (chỗ thường cần tối ưu/sửa) |
|---|---|---|---|
| `GET /images` | [ImageController.ListImages](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L53) | [ImageService.ListImages](../VNET_MEDIA_SERVER.Services/ImageService.cs#L105) | `CollectCandidates` (quét đĩa), `BuildItem` (EXIF) |
| `GET /image` | [ImageController.GetImage](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L33) | [ImageService.FindImagePath](../VNET_MEDIA_SERVER.Services/ImageService.cs#L59) | `ImageStorage.FindImagePath` |
| `DELETE /image` | [ImageController.DeleteImage](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L41) | [ImageService.DeleteImage](../VNET_MEDIA_SERVER.Services/ImageService.cs#L65) | `ImageStorage.SoftDeleteImage` |
| `GET /latest-images` | [ImageController.GetLatestImage](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L25) | [ImageService.FindLatestImagePath](../VNET_MEDIA_SERVER.Services/ImageService.cs#L40) | `LatestImageIndex.Refresh` |
| `GET /lastphoto` | [LastPhotoController.GetLastPhotos](../VNET_MEDIA_SERVER.Controllers/LastPhotoController.cs#L18) | [LastPhotoService.GetLastPhotos](../VNET_MEDIA_SERVER.Services/LastPhotoService.cs#L31) | `LatestImageIndex.Refresh`, `ExifInfoReader.Resolve` |
| `GET /download-video` | [VideoController.DownloadVideo](../VNET_MEDIA_SERVER.Controllers/VideoController.cs#L22) | [VideoService.FindVideo](../VNET_MEDIA_SERVER.Services/VideoService.cs#L38) | — |
| `GET /video-status` | [VideoController.GetVideoStatus](../VNET_MEDIA_SERVER.Controllers/VideoController.cs#L34) | [VideoService.GetVideoStatus](../VNET_MEDIA_SERVER.Services/VideoService.cs#L55) | — |
| `GET /debug-scan` | [DebugScanController.Scan](../VNET_MEDIA_SERVER.Controllers/DebugScanController.cs#L21) | [DebugScanService.Scan](../VNET_MEDIA_SERVER.Services/DebugScanService.cs#L32) | — |

---

## 3. Chi tiết từng file

Ký hiệu cột **Gọi bởi**: ai dùng file này. **Sửa cẩn thận** = thay đổi lan rộng / vỡ client cũ.

### 3.1. Entry point

| File | Làm gì | Hàm chính | Ghi chú khi sửa |
|---|---|---|---|
| [Program.cs](../VNET_MEDIA_SERVER/Program.cs) | Khởi động: đọc config, thread pool, logging, DI, middleware, route | `Main`, `RegisterServices`, `ConfigureLogging`, `ConfigureThreadPool` | Thêm service/middleware ở đây. `PropertyNamingPolicy = null` là **sửa cẩn thận** (đổi tên field JSON của mọi API) |

### 3.2. Controllers (`VNET_MEDIA_SERVER.Controllers/`)

| File | Làm gì | Gọi | Ghi chú khi sửa |
|---|---|---|---|
| [MediaControllerBase.cs](../VNET_MEDIA_SERVER.Controllers/MediaControllerBase.cs) | Base class: `Execute(action)` bắt `MediaRequestException` → text/plain, exception khác → log + 500 | — | Muốn đổi format lỗi (vd JSON) sửa **duy nhất** `TextResult` — **sửa cẩn thận**: client cũ đang đọc text |
| [ImageController.cs](../VNET_MEDIA_SERVER.Controllers/ImageController.cs) | Route `/images`, `/image` (GET/HEAD/DELETE), `/latest-images` | `ImageService`, `MediaFileResponder`, `AdminKeyGuard` | Header cache của từng route đặt ở đây (tham số thứ 4 của `Send`) |
| [LastPhotoController.cs](../VNET_MEDIA_SERVER.Controllers/LastPhotoController.cs) | Route `/lastphoto`; `imeis` ưu tiên hơn `imei` | `LastPhotoService` | Status HTTP lấy từ `response.status` |
| [VideoController.cs](../VNET_MEDIA_SERVER.Controllers/VideoController.cs) | Route `/download-video`, `/video-status` | `VideoService`, `MediaFileResponder` | `/video-status` chỉ GET (không HEAD) |
| [DebugScanController.cs](../VNET_MEDIA_SERVER.Controllers/DebugScanController.cs) | Route `/debug-scan`, có `AdminKeyGuard` | `DebugScanService` | |

> Biến kiểu `string imei2 = imei;` trong controller là dấu vết ILSpy, xoá được.

### 3.3. Services (`VNET_MEDIA_SERVER.Services/`)

| File | Làm gì | Hàm public | Hàm private quan trọng | Gọi bởi |
|---|---|---|---|---|
| [ImageService.cs](../VNET_MEDIA_SERVER.Services/ImageService.cs) | Nghiệp vụ ảnh: tìm, xoá mềm, liệt kê, ảnh mới nhất | `FindLatestImagePath`, `FindImagePath`, `DeleteImage`, `ListImages` | `ParseImageRequest` (validate imei/filename + parse tên), `CollectCandidates`, `AddCandidatesFromDir`, `SortAndNumber`, `Paginate`, `BuildItem`, `RequireSafeImei` | `ImageController` |
| [LastPhotoService.cs](../VNET_MEDIA_SERVER.Services/LastPhotoService.cs) | Ảnh mới nhất mỗi camera cho nhiều IMEI, chạy song song | `GetLastPhotos` | `BuildPhotosForImei` (gom theo camera_id), `BuildPhoto` (cache EXIF vào entry) | `LastPhotoController` |
| [VideoService.cs](../VNET_MEDIA_SERVER.Services/VideoService.cs) | Tìm video, trạng thái upload, content-type | `FindVideo`, `GetVideoStatus` | `ClassifyUpload`, `ValidateVideoParams`; bảng `VIDEO_CONTENT_TYPES` | `VideoController` |
| [DebugScanService.cs](../VNET_MEDIA_SERVER.Services/DebugScanService.cs) | Liệt kê thư mục + thử parse tên file để debug | `Scan` | `ScanBaseDir`, `ScanImeiDir`, `ScanDateDir`, `DescribeFileName` | `DebugScanController` |
| [RequestStatsReporter.cs](../VNET_MEDIA_SERVER.Services/RequestStatsReporter.cs) | `BackgroundService`: mỗi chu kỳ lấy snapshot thống kê và log | (`ExecuteAsync`) | `Report`, `FormatStatusCounts` | Host (`AddHostedService`) |

### 3.4. DAO (`VNET_MEDIA_SERVER.DAO/`)

| File | Hàm | Làm gì | Gọi bởi |
|---|---|---|---|
| [ImageStorage.cs](../VNET_MEDIA_SERVER.DAO/ImageStorage.cs) | `base_dirs` | = `config.media_base_dirs` | khắp nơi |
| | `ImeiDirExistsInAnyBase` | Có `{base}/{imei}` ở base dir nào không | `ImageService.ListImages` |
| | `ListSubdirectoryNames` | Thư mục con, bỏ ẩn; lỗi IO → `[]` + warning | `LatestImageIndex.Refresh` |
| | `ListImageFileNames` | File ảnh (`ImageFileName.IsImageFile`); lỗi IO → `[]` | `ImageService`, `LatestImageIndex`, `DebugScanService` |
| | `TryListSortedEntries` | Mọi entry, sort Ordinal, trả lỗi dạng text | `DebugScanService`, `LogConfiguredDirs` |
| | `GetLastWriteTimeUtc` | mtime thư mục | `LatestImageIndex.Refresh` |
| | `FindImagePath` | Thử `[dateDir, dạng còn lại] × base_dirs`, trả file đầu tiên tồn tại | `ImageService` |
| | `DateDirCandidates` *(private)* | Sinh 2 tên thư mục ngày cho cùng 1 ngày | `FindImagePath`, `SoftDeleteImage` |
| | `SoftDeleteImage` | Move mọi bản sang `deleted_images` | `ImageService.DeleteImage` |
| | `GetDeletedImagesDir` | `{cha base dir}/deleted_images` | `SoftDeleteImage` |
| | `GetVideoFile` | `FileInfo` của `{VIDEO_BASE_DIR}/{imei}/{file}` hoặc null | `VideoService` |
| | `GetUpdateTimeUnixUtc` | mtime file → Unix UTC | `ImageService.BuildItem` |
| | `LogConfiguredDirs` | Log trạng thái base dir lúc khởi động | `Program.Main` |

> Muốn chuyển sang lưu ảnh trên S3/MinIO… thì đây là lớp cần thay. Nhưng `LatestImageIndex` đang dựa vào **mtime thư mục** để biết có thay đổi — storage khác phải có cơ chế tương đương.

### 3.5. Dataflows (`VNET_MEDIA_SERVER.Dataflows/`) — dữ liệu sống trong RAM

| File | Làm gì | Thread-safety |
|---|---|---|
| [LatestImageIndex.cs](../VNET_MEDIA_SERVER.Dataflows/LatestImageIndex.cs) | Cache "ảnh mới nhất mỗi channel" theo `{base}/{imei}`. Xem [FLOWS §8](FLOWS.md#8-flow-cache-latestimageindex) | `ConcurrentDictionary` + lock theo IMEI + snapshot `volatile` |
| [ImeiIndexState.cs](../VNET_MEDIA_SERVER.Dataflows/ImeiIndexState.cs) | State 1 IMEI/1 base dir: snapshot + summary từng thư mục ngày + `sync_root` | `snapshot` đọc không lock; `date_dirs` chỉ sửa trong lock |
| [IndexSnapshot.cs](../VNET_MEDIA_SERVER.Dataflows/IndexSnapshot.cs) | Kết quả bất biến đã publish + thời điểm refresh | immutable sau khi publish |
| [DateDirSummary.cs](../VNET_MEDIA_SERVER.Dataflows/DateDirSummary.cs) | mtime thư mục ngày + ảnh mới nhất mỗi channel trong thư mục đó | chỉ dùng trong lock |
| [RequestStatsCollector.cs](../VNET_MEDIA_SERVER.Dataflows/RequestStatsCollector.cs) | Bảng thống kê hiện tại; `TakeSnapshot` đổi bảng mới | `Volatile.Read` / `Interlocked.Exchange` |
| [EndpointRequestStats.cs](../VNET_MEDIA_SERVER.Dataflows/EndpointRequestStats.cs) | Bộ đếm 1 endpoint: total/success/failed/error/avg/max/status | `Interlocked`, CAS cho max |

### 3.6. Utils (`VNET_MEDIA_SERVER.Utils/`)

| File | Làm gì | Hàm chính | Gọi bởi |
|---|---|---|---|
| [SystemConfig.cs](../VNET_MEDIA_SERVER.Utils/SystemConfig.cs) | Đọc `config.txt` → object cấu hình + giá trị mặc định | `Load`, `Apply` | `Program`, inject khắp nơi |
| [ImageFileName.cs](../VNET_MEDIA_SERVER.Utils/ImageFileName.cs) | Nhận diện / parse tên file ảnh 2 định dạng | `IsImageFile`, `IsOldFormat`, `TryGetSortKey`, `Parse` | `ImageStorage`, `LatestImageIndex`, các service |
| [TimestampParser.cs](../VNET_MEDIA_SERVER.Utils/TimestampParser.cs) | Parse `yyyyMMddHHmmss` / `yyMMdd-HHmmss` → `DateTime` + `sort_key` | `TryParseNew`, `TryParseOld` | `ImageFileName` |
| [ChannelName.cs](../VNET_MEDIA_SERVER.Utils/ChannelName.cs) | camera_id = các chữ số; lọc `prefix` (nhiều giá trị, theo tên hoặc id) | `ExtractCameraId`, `Matches` | `ImageFileName`, `LatestImageIndex`, `LastPhotoService` |
| [ImageListQueryParser.cs](../VNET_MEDIA_SERVER.Utils/ImageListQueryParser.cs) | Validate + parse query `/images`; sinh danh sách thư mục ngày | `Parse`, `DateDirsInRange` | `ImageService` |
| [ExifInfoReader.cs](../VNET_MEDIA_SERVER.Utils/ExifInfoReader.cs) | Lấy GPS/tài xế: từ tên (định dạng mới) hoặc EXIF (định dạng cũ) | `Resolve` | `ImageService`, `LastPhotoService` |
| [ExifValueParser.cs](../VNET_MEDIA_SERVER.Utils/ExifValueParser.cs) | DMS → độ thập phân; JSON ImageDescription → tài xế | `ToDecimalDegrees`, `ParseDriverInfo` | `ExifInfoReader` |
| [MediaFileResponder.cs](../VNET_MEDIA_SERVER.Utils/MediaFileResponder.cs) | Trả file: `PhysicalFileResult` hoặc `X-Accel-Redirect` | `Send` | `ImageController`, `VideoController` |
| [PathGuard.cs](../VNET_MEDIA_SERVER.Utils/PathGuard.cs) | Chặn `..`, `/`, `\` | `IsUnsafePathPart` | mọi service — **không được bỏ** |
| [AdminKeyGuard.cs](../VNET_MEDIA_SERVER.Utils/AdminKeyGuard.cs) | Kiểm tra `X-Api-Key` (so sánh thời gian cố định) | `Require` | `ImageController.DeleteImage`, `DebugScanController` |
| [ImageUrl.cs](../VNET_MEDIA_SERVER.Utils/ImageUrl.cs) | Tạo `/image?imei=..&filename=..` đã encode | `Build` | `ImageService`, `LastPhotoService` |
| [VnTime.cs](../VNET_MEDIA_SERVER.Utils/VnTime.cs) | Giờ VN (trong tên file) → Unix UTC | `ToUnixUtc` | `ImageService`, `LastPhotoService` |
| [RequestStatsMiddleware.cs](../VNET_MEDIA_SERVER.Utils/RequestStatsMiddleware.cs) | Đo thời gian + status mỗi request | `InvokeAsync` | pipeline ASP.NET |
| [ConsoleColorizer.cs](../VNET_MEDIA_SERVER.Utils/ConsoleColorizer.cs) | Tô màu ANSI cho log thống kê | `Paint`, `PaintCount`, `PaintStatusCode` | `RequestStatsReporter` |

### 3.7. Models & Exceptions

| File | Dùng cho | Ghi chú |
|---|---|---|
| [Models/MediaConstants.cs](../VNET_MEDIA_SERVER.Models/MediaConstants.cs) | Định dạng thư mục ngày, đuôi ảnh, offset VN, mime | `DEBUG_*` hiện không dùng |
| [Models/ParsedImageName.cs](../VNET_MEDIA_SERVER.Models/ParsedImageName.cs) | Kết quả parse tên file; `date_dir` (luôn `yy-MM-dd`), `timestamp_text` | |
| [Models/LatestImageEntry.cs](../VNET_MEDIA_SERVER.Models/LatestImageEntry.cs) | 1 phần tử trong cache; `IsNewerThan` quyết định "mới hơn" | Đổi `IsNewerThan` ảnh hưởng `/latest-images`, `/lastphoto` |
| [Models/ImageInfo.cs](../VNET_MEDIA_SERVER.Models/ImageInfo.cs) | GPS + tài xế | |
| [Models.Image/ImageListRequest.cs](../VNET_MEDIA_SERVER.Models.Image/ImageListRequest.cs) | Bind query `/images` (tên property = tên query) | Đổi tên = **vỡ client** |
| [Models.Image/ImageListQuery.cs](../VNET_MEDIA_SERVER.Models.Image/ImageListQuery.cs) | Query đã validate | |
| [Models.Image/ImageCandidate.cs](../VNET_MEDIA_SERVER.Models.Image/ImageCandidate.cs) | Ảnh trung gian khi liệt kê | |
| [Models.Image/ImageItemResponse.cs](../VNET_MEDIA_SERVER.Models.Image/ImageItemResponse.cs), [ImageListResponse.cs](../VNET_MEDIA_SERVER.Models.Image/ImageListResponse.cs) | JSON `/images` | Đổi tên field = **vỡ client** |
| [Models.Image/ImageDeleteResponse.cs](../VNET_MEDIA_SERVER.Models.Image/ImageDeleteResponse.cs) | JSON `DELETE /image` | |
| [Models.LastPhoto/LastPhotoItem.cs](../VNET_MEDIA_SERVER.Models.LastPhoto/LastPhotoItem.cs), [LastPhotoResponse.cs](../VNET_MEDIA_SERVER.Models.LastPhoto/LastPhotoResponse.cs) | JSON `/lastphoto` PascalCase qua `[JsonPropertyName]` | Giữ nguyên attribute |
| [Models.Video/*](../VNET_MEDIA_SERVER.Models.Video/) | `VideoFileResponse` (nội bộ), `VideoStatusResponse` (JSON), `VideoUploadStatus` (hằng) | `status` mặc định `not_found` |
| [Models.DebugScan/*](../VNET_MEDIA_SERVER.Models.DebugScan/) | JSON `/debug-scan` | Field tiếng Việt không dấu (`date_dir_mong_doi`) |
| [Exceptions/MediaRequestException.cs](../VNET_MEDIA_SERVER.Exceptions/MediaRequestException.cs) | `throw` để trả mã HTTP + message | Cách báo lỗi duy nhất nên dùng |

---

## 4. Sửa X thì ảnh hưởng gì

Bảng này để đánh giá **phạm vi ảnh hưởng** trước khi sửa.

| Thay đổi | Ảnh hưởng tới | Cần kiểm tra lại |
|---|---|---|
| `ImageFileName.Parse` / `TimestampParser` | `/images`, `/image`, `DELETE /image`, `/lastphoto`, `/debug-scan` | Cả 2 định dạng tên file, `/debug-scan` `parse_check` |
| `ImageFileName.TryGetSortKey` | Cache → `/latest-images`, `/lastphoto` | Ảnh mới nhất đúng khi trộn 2 định dạng |
| `ImageFileName.IsImageFile` / `MediaConstants.IMAGE_EXTENSIONS` | Mọi chỗ liệt kê ảnh (cache, `/images`, debug) | `MediaFileResponder` đang hardcode `image/jpeg` |
| `MediaConstants.DATE_DIR_FORMATS` | `FindImagePath`, `SoftDeleteImage`, `DateDirsInRange` (`/images` quét gấp N lần) | Hiệu năng `/images` |
| `ChannelName.Matches` / `ExtractCameraId` | Lọc `prefix` ở mọi API, gom camera `/lastphoto` | `prefix=1`, `prefix=CH1,CH2` |
| `LatestImageEntry.IsNewerThan` | `/latest-images`, `/lastphoto` | |
| `LatestImageIndex` (TTL, refresh) | `/latest-images`, `/lastphoto` — 2 API bị polling nhiều nhất | Tải CPU/IO, độ trễ ảnh mới |
| `ImageStorage.FindImagePath` (thứ tự thử) | `/image`, `/latest-images` | Trùng tên ở nhiều base dir |
| `ImageStorage.ListImageFileNames` | `/images`, cache, debug | |
| `ExifInfoReader` / `ExifValueParser` | GPS/tài xế ảnh định dạng **cũ** trong `/images`, `/lastphoto` | Ảnh cũ có/không có EXIF |
| `MediaControllerBase.Execute` | Format lỗi **mọi** API | Client cũ đọc text lỗi |
| `PropertyNamingPolicy` trong `Program` | Tên field JSON **mọi** API (trừ field có `[JsonPropertyName]`) | Không nên đổi |
| `ImageUrl.Build` | `image_url` / `ImageUrl` trong `/images`, `/lastphoto` | Client mở được URL |
| `VnTime` / `MediaConstants.VN_UTC_OFFSET` | `time_stamp_utc`, `TimestampUtc` | |
| `MediaFileResponder` | `/image`, `/latest-images`, `/download-video` | Range request, chế độ nginx |
| `SystemConfig` default | Server chạy **không có** `config.txt` | |
| `PathGuard` | **Bảo mật** — mọi API nhận đường dẫn | Thử `imei=..`, `filename=../../etc/passwd` → phải 400 |

---

## 5. Checklist trước khi deploy bản sửa

1. `dotnet build` không lỗi.
2. Chạy local với `config.txt` trỏ vào thư mục ảnh mẫu (có cả tên file định dạng mới và cũ, thư mục ngày cả 2 dạng).
3. Gọi lại các endpoint bị ảnh hưởng theo [bảng §4](#4-sửa-x-thì-ảnh-hưởng-gì) (lệnh `curl` mẫu ở cuối [README §10](README.md#10-cẩm-nang-sửa-code-thường-gặp)).
4. So JSON với bản đang chạy (cùng tham số) để chắc **không đổi format** ngoài ý muốn.
5. Thử path traversal: `/image?imei=..&filename=x.jpg` → `400 Invalid imei`.
6. Xem log `[RequestStats]` — không có `loi` (5xx) bất thường.
7. `dotnet publish -c Release -r linux-x64 --self-contained false -o publish`, copy kèm `config.txt`.
