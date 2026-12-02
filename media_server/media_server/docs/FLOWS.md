# VNET_MEDIA_SERVER — Flow chi tiết

Tài liệu này đi **theo luồng chạy thực tế của code**, từng bước tới mức *hàm + dòng*, để biết: request đi qua những đâu, dữ liệu biến đổi thế nào, lỗi nào ném ở đâu, và **muốn sửa hành vi X thì đặt tay vào chỗ nào**.

- Tổng quan hệ thống, config, format file, API: xem [README.md](README.md).
- Từng file làm gì / ai gọi / sửa thì ảnh hưởng gì: xem [CODE_MAP.md](CODE_MAP.md).

> Số dòng (`#L..`) đúng tại thời điểm viết tài liệu. Sửa code làm lệch dòng thì tìm theo tên hàm.

---

## Mục lục

0. [Bức tranh chung: 1 request đi qua những lớp nào](#0-bức-tranh-chung-1-request-đi-qua-những-lớp-nào)
1. [Flow khởi động (`Program.Main`)](#1-flow-khởi-động-programmain)
2. [Flow chung của mọi request (middleware → controller → lỗi)](#2-flow-chung-của-mọi-request)
3. [Flow `GET /images`](#3-flow-get-images)
4. [Flow `GET /image`](#4-flow-get-image)
5. [Flow `DELETE /image`](#5-flow-delete-image)
6. [Flow `GET /latest-images`](#6-flow-get-latest-images)
7. [Flow `GET /lastphoto`](#7-flow-get-lastphoto)
8. [Flow cache `LatestImageIndex` (dùng chung cho 6 & 7)](#8-flow-cache-latestimageindex)
9. [Flow parse tên file ảnh (`ImageFileName`)](#9-flow-parse-tên-file-ảnh)
10. [Flow lấy GPS / tài xế (`ExifInfoReader`)](#10-flow-lấy-gps--tài-xế)
11. [Flow gửi file (`MediaFileResponder`)](#11-flow-gửi-file)
12. [Flow video: `/download-video`, `/video-status`](#12-flow-video)
13. [Flow `/debug-scan`](#13-flow-debug-scan)
14. [Flow thống kê request](#14-flow-thống-kê-request)
15. [Bảng tra: thông báo lỗi → chỗ ném ra](#15-bảng-tra-thông-báo-lỗi--chỗ-ném-ra)

---

## 0. Bức tranh chung: 1 request đi qua những lớp nào

```mermaid
flowchart LR
    REQ([HTTP request]) --> MW["RequestStatsMiddleware<br/>(đo thời gian, nếu bật)"]
    MW --> RT[ASP.NET routing<br/>theo attribute Route]
    RT --> CTRL["Controller.Action<br/>→ MediaControllerBase.Execute(...)"]
    CTRL --> SVC[Service<br/>validate + nghiệp vụ]
    SVC --> UTIL["Utils<br/>PathGuard / ImageFileName /<br/>TimestampParser / ChannelName..."]
    SVC --> IDX[LatestImageIndex<br/>cache RAM]
    SVC --> DAO[ImageStorage<br/>đọc đĩa]
    IDX --> DAO
    SVC --> EXIF[ExifInfoReader]
    CTRL --> FR["MediaFileResponder<br/>(endpoint trả file)"]
    CTRL --> JSON["Ok(obj) → JSON<br/>(endpoint trả JSON)"]
```

Quy tắc chung xuyên suốt:

| Quy tắc | Ở đâu |
|---|---|
| Controller **không chứa logic**, chỉ lấy query → gọi service → bọc trong `Execute` | `VNET_MEDIA_SERVER.Controllers/*` |
| Lỗi nghiệp vụ = `throw new MediaRequestException(code, msg)` → client nhận `code` + `msg` dạng `text/plain` | [MediaControllerBase.cs#L21-L36](../VNET_MEDIA_SERVER.Controllers/MediaControllerBase.cs#L21-L36) |
| Mọi tham số `imei` / `filename` dùng làm đường dẫn đều qua `PathGuard.IsUnsafePathPart` | [PathGuard.cs#L11](../VNET_MEDIA_SERVER.Utils/PathGuard.cs#L11) |
| Mọi thao tác ổ đĩa đi qua `ImageStorage` (trừ `File.GetLastWriteTimeUtc` trong `MediaFileResponder`) | [ImageStorage.cs](../VNET_MEDIA_SERVER.DAO/ImageStorage.cs) |
| Tất cả service là **Singleton** → không lưu state theo request trong field | [Program.cs#L38-L58](../VNET_MEDIA_SERVER/Program.cs#L38-L58) |

---

## 1. Flow khởi động (`Program.Main`)

File: [Program.cs#L20-L36](../VNET_MEDIA_SERVER/Program.cs#L20-L36)

```mermaid
flowchart TD
    A["SystemConfig.Load(BaseDirectory/config.txt)<br/>Program.cs#L22"] --> A1{file tồn tại?}
    A1 -- không --> A2["In '[SystemConfig] Khong thay...'<br/>dùng giá trị mặc định"]
    A1 -- có --> A3["ReadKeyValues: KEY=VALUE, bỏ # và dòng trống<br/>Apply: gán từng key (SystemConfig.cs#L88)"]
    A2 --> B
    A3 --> B["ConfigureThreadPool<br/>minWorker = max(hiện tại, cores × 8)"]
    B --> C["builder.WebHost.UseUrls(listen_url)<br/>→ ghi đè launchSettings.json"]
    C --> D["ConfigureLogging<br/>LOG_LEVEL, Microsoft.AspNetCore ≥ Warning,<br/>LOG_COLOR → ConsoleColorizer.enabled"]
    D --> E["RegisterServices: AddSingleton toàn bộ<br/>+ RequestStatsCollector/Reporter nếu interval > 0<br/>+ JSON PropertyNamingPolicy = null"]
    E --> F[builder.Build]
    F --> G["ImageStorage.LogConfiguredDirs<br/>log [OK] / [KHONG TON TAI] / [KHONG DOC DUOC]"]
    G --> H{"REQUEST_STATS_INTERVAL_SECONDS > 0?"}
    H -- có --> I[UseMiddleware RequestStatsMiddleware]
    H -- không --> J
    I --> J[MapControllers] --> K[app.Run]
```

**Sửa ở đâu:**

| Muốn | Chỗ sửa |
|---|---|
| Đổi tên/vị trí file config | `Program.cs#L22` + `SystemConfig.CONFIG_FILE_NAME` |
| Thêm key config | property trong `SystemConfig` + 1 khối `if (values.TryGetValue(...))` trong `Apply` ([SystemConfig.cs#L88](../VNET_MEDIA_SERVER.Utils/SystemConfig.cs#L88)) |
| Thêm service mới | `RegisterServices` ([Program.cs#L38](../VNET_MEDIA_SERVER/Program.cs#L38)) — nhớ là Singleton |
| Thêm middleware (CORS, auth…) | giữa `Build()` và `MapControllers()` trong `Main` |
| Đổi chính sách JSON | `AddJsonOptions` ([Program.cs#L54](../VNET_MEDIA_SERVER/Program.cs#L54)) — **cẩn thận**: đổi sẽ vỡ client cũ |

---

## 2. Flow chung của mọi request

```mermaid
sequenceDiagram
    autonumber
    participant Cl as Client
    participant MW as RequestStatsMiddleware
    participant C as XxxController
    participant B as MediaControllerBase.Execute
    participant S as XxxService
    Cl->>MW: HTTP request
    MW->>MW: startTimestamp = Stopwatch.GetTimestamp()
    MW->>C: await _next(context)
    C->>B: Execute(() => ...)
    B->>S: action()
    alt OK
        S-->>B: kết quả
        B-->>C: IActionResult (Ok/Json/File)
    else throw MediaRequestException(code, msg)
        B-->>C: ContentResult code, text/plain, msg
    else Exception khác
        B->>B: _logger.LogError(...)
        B-->>C: 500 "Internal Server Error"
    end
    C-->>MW: response
    MW->>MW: finally: collector.Record(routePattern, status, elapsedMs)
    MW-->>Cl: response
```

- Middleware: [RequestStatsMiddleware.cs#L26-L40](../VNET_MEDIA_SERVER.Utils/RequestStatsMiddleware.cs#L26-L40). Tên endpoint = `RoutePattern.RawText` (vd `/images`); không khớp route → `(unmatched)`.
- `Execute`: [MediaControllerBase.cs#L21](../VNET_MEDIA_SERVER.Controllers/MediaControllerBase.cs#L21).
- Lưu ý: exception ném **sau** khi `Execute` trả kết quả (vd lúc `PhysicalFileResult` thực sự stream file) **không** đi qua `Execute` mà lên middleware ASP.NET → 500 mặc định.

---

## 3. Flow `GET /images`

Entry: [ImageController.ListImages#L53](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L53) → [ImageService.ListImages#L105](../VNET_MEDIA_SERVER.Services/ImageService.cs#L105)

```mermaid
flowchart TD
    Q["[FromQuery] ImageListRequest<br/>(mọi field là string?)"] --> P

    subgraph P["ImageListQueryParser.Parse (Utils/ImageListQueryParser.cs#L22)"]
      P1[imei/from/to rỗng → 400 Missing ...] --> P2[PathGuard imei → 400 Invalid imei]
      P2 --> P3["order_by ∉ asc/desc → 400"]
      P3 --> P4["page_no: parse int, mặc định 1, <1 → 400"]
      P4 --> P5["from/to: TryParseExact 'yyyy-M-d H:m:s' → sai 400"]
      P5 --> P6["(to.Date - from.Date) + 1 > IMAGES_MAX_DAYS → 400"]
      P6 --> P7["→ ImageListQuery<br/>page_size = int? (null nếu không parse được)"]
    end

    P --> E{"ImageStorage.ImeiDirExistsInAnyBase(imei)"}
    E -- không --> R0["return response rỗng (200)<br/>images=[], count=0, total_pages=0"]
    E -- có --> CC

    subgraph CC["CollectCandidates (#L125)"]
      C1["DateDirsInRange(from,to)<br/>mỗi ngày → ['yy-MM-dd','yyyy-MM-dd']"] --> C2["for baseDir in base_dirs (THỨ TỰ CONFIG)<br/>  for dateDir in list"]
      C2 --> C3["AddCandidatesFromDir (#L140)<br/>ListImageFileNames(dir): *.jpg/*.jpeg, bỏ '.'"]
      C3 --> C4{"tên đã có trong dict?"}
      C4 -- có --> C4a[bỏ qua: bản gặp trước thắng]
      C4 -- chưa --> C5["ImageFileName.Parse(name, prefix)<br/>null → bỏ"]
      C5 --> C6{"from ≤ timestamp ≤ to?"}
      C6 -- có --> C7[thêm ImageCandidate]
    end

    CC --> SN["SortAndNumber (#L160)<br/>OrderBy timestamp (asc/desc) ThenBy channel (Ordinal)<br/>id = 1..N"]
    SN --> PG

    subgraph PG["Paginate (#L172)"]
      G1["count = tổng"] --> G2{"page_size > 0?"}
      G2 -- không --> G3["total_pages = count>0 ? 1 : 0<br/>trả TOÀN BỘ"]
      G2 -- có --> G4["total_pages = ceil(count/page_size)"]
      G4 --> G5{"page_no > total_pages && total_pages > 0"}
      G5 -- có --> G6[400 page_no exceeds total_pages]
      G5 -- không --> G7[Skip/Take]
    end

    PG --> BI

    subgraph BI["BuildItem cho từng ảnh trong trang (#L198)"]
      B1["ExifInfoReader.Resolve(parsed, path)<br/>định dạng mới: lấy từ tên; cũ: đọc EXIF"] --> B2["time_stamp_utc = VnTime.ToUnixUtc(timestamp)"]
      B2 --> B3["update_time_utc = File.GetLastWriteTimeUtc → unix"]
      B3 --> B4["image_url = ImageUrl.Build(imei, name) (đã encode)"]
    end

    BI --> OUT[ImageListResponse → JSON snake_case]
```

**Điểm quan trọng khi sửa:**
- Ưu tiên khi trùng tên file giữa các base dir / 2 dạng thư mục ngày: **base dir đứng trước trong config thắng** (vòng ngoài là base dir).
- Lọc `prefix` diễn ra ngay trong `ImageFileName.Parse` (tham số `channelFilter`) — không phải sau.
- EXIF chỉ đọc **sau** phân trang → muốn thêm lọc theo GPS/tài xế phải đọc EXIF trước phân trang (rất tốn IO với ảnh định dạng cũ).
- Muốn thêm tham số query mới: thêm property vào [ImageListRequest](../VNET_MEDIA_SERVER.Models.Image/ImageListRequest.cs) (tên = tên query string) → parse trong `ImageListQueryParser.Parse` → thêm field vào [ImageListQuery](../VNET_MEDIA_SERVER.Models.Image/ImageListQuery.cs) → dùng trong `ImageService`.

---

## 4. Flow `GET /image`

Entry: [ImageController.GetImage#L33](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L33)

```mermaid
sequenceDiagram
    autonumber
    participant C as ImageController.GetImage
    participant S as ImageService
    participant N as ImageFileName
    participant D as ImageStorage
    participant F as MediaFileResponder
    C->>S: FindImagePath(imei, filename)
    S->>S: ParseImageRequest (#L82)<br/>rỗng→400, Uri.UnescapeDataString(filename),<br/>PathGuard filename/imei→400
    S->>N: Parse(filename)
    N-->>S: ParsedImageName (null → 400 Cannot parse filename format...)
    S->>D: FindImagePath(imei, parsed.date_dir /*yy-MM-dd*/, filename)
    Note over D: DateDirCandidates: [dateDir, dạng còn lại]<br/>× base_dirs (thứ tự config)<br/>→ path đầu tiên File.Exists
    D-->>S: path | null (→ 404 Image file not found)
    S-->>C: path
    C->>F: Send(Response, path, "image/jpeg",<br/>"public, max-age=31536000, immutable")
    F-->>C: PhysicalFileResult (Range, Last-Modified) | X-Accel-Redirect
```

- `parsed.date_dir` luôn là dạng ngắn `yy-MM-dd` ([ParsedImageName.cs#L26](../VNET_MEDIA_SERVER.Models/ParsedImageName.cs#L26)); dạng dài được thử nhờ `DateDirCandidates` ([ImageStorage.cs#L89](../VNET_MEDIA_SERVER.DAO/ImageStorage.cs#L89)).
- Thứ tự thử: **dạng thư mục ngày ở vòng ngoài, base dir ở vòng trong** (khác với `/images`).
- Cache 1 năm `immutable` → nếu sau này cho phép **ghi đè** ảnh cùng tên thì phải đổi header này.

---

## 5. Flow `DELETE /image`

Entry: [ImageController.DeleteImage#L41](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L41)

```mermaid
flowchart TD
    A["AdminKeyGuard.Require(Request, config)<br/>ADMIN_API_KEY rỗng → bỏ qua<br/>sai/thiếu X-Api-Key → 401"] --> B["ImageService.ParseImageRequest<br/>(giống /image)"]
    B --> C["ImageStorage.SoftDeleteImage (#L106)"]
    C --> D["for baseDir in base_dirs<br/>  for dir in DateDirCandidates(dateDir)"]
    D --> E{File.Exists?}
    E -- có --> F["target = {cha baseDir}/deleted_images/{imei}/{dir}/<br/>CreateDirectory + File.Move(overwrite: true)<br/>deletedCount++"]
    E -- không --> D
    F --> D
    D --> G{deletedCount == 0}
    G -- có --> H[404 Image file not found]
    G -- không --> I["LogInformation 'Da xoa mem...'<br/>→ JSON {imei, filename, deleted_count}"]
```

- Xoá **mọi bản** tìm thấy ở mọi base dir (khác `/image` chỉ lấy bản đầu).
- Thư mục xoá mềm: [ImageStorage.GetDeletedImagesDir#L126](../VNET_MEDIA_SERVER.DAO/ImageStorage.cs#L126).
- Cache `LatestImageIndex` **không bị xoá chủ động**: `File.Move` làm đổi mtime thư mục ngày → lần refresh sau (≤ `LATEST_CACHE_SECONDS`) tự quét lại. Trong khoảng đó `/latest-images` có thể vẫn trỏ tới ảnh đã xoá → nhưng `FindLatestImagePath` kiểm tra lại `File.Exists` nên trả 404 thay vì lỗi.

---

## 6. Flow `GET /latest-images`

Entry: [ImageController.GetLatestImage#L25](../VNET_MEDIA_SERVER.Controllers/ImageController.cs#L25) → [ImageService.FindLatestImagePath#L40](../VNET_MEDIA_SERVER.Services/ImageService.cs#L40)

```mermaid
flowchart TD
    A["RequireSafeImei: rỗng → 400, PathGuard → 400"] --> B["LatestImageIndex.GetLatestForImei(imei, prefix)<br/>→ Dictionary channel → LatestImageEntry<br/>(xem §8)"]
    B --> C["Chọn entry IsNewerThan lớn nhất<br/>(so sort_key, bằng thì so file_name)"]
    C --> D{null?}
    D -- có --> E[404 No file found]
    D -- không --> F["dateDir = tên thư mục cha của entry.file_path"]
    F --> G["ImageStorage.FindImagePath(imei, dateDir, file_name)<br/>(kiểm tra lại file còn tồn tại)"]
    G -- null --> E
    G -- path --> H["MediaFileResponder.Send(..., 'image/jpeg', 'no-cache')"]
```

- Nếu cùng tên file có ở nhiều base dir, `FindImagePath` trả bản theo thứ tự config, có thể khác base dir của `entry.file_path` (nội dung thường giống nhau nên không ảnh hưởng).

---

## 7. Flow `GET /lastphoto`

Entry: [LastPhotoController.GetLastPhotos#L18](../VNET_MEDIA_SERVER.Controllers/LastPhotoController.cs#L18) → [LastPhotoService.GetLastPhotos#L31](../VNET_MEDIA_SERVER.Services/LastPhotoService.cs#L31)

```mermaid
flowchart TD
    A["imeis rỗng ? dùng imei"] --> B{"vẫn rỗng?"}
    B -- có --> B1["LastPhotoResponse{status=400, message='imeis parameter required'}<br/>→ controller: StatusCode(400, json)"]
    B -- không --> C["Split ',' (RemoveEmpty, Trim)"]
    C --> D["Parallel.For (MaxDegree = LASTPHOTO_MAX_PARALLELISM)<br/>photosByImei[i] = BuildPhotosForImei(imei_i)"]

    subgraph BP["BuildPhotosForImei (#L58)"]
      E1{PathGuard imei?} -- unsafe --> E0["trả [] — bỏ qua im lặng"]
      E1 -- ok --> E2["LatestImageIndex.GetLatestForImei(imei, prefix)<br/>→ mới nhất mỗi channel (§8)"]
      E2 --> E3["Gom theo camera:<br/>key = camera_id>0 ? '#'+id : channel<br/>mỗi key giữ entry mới nhất"]
      E3 --> E4["OrderBy channel (Ordinal)"]
      E4 --> E5["ImageFileName.Parse(file_name)<br/>null → bỏ"]
      E5 --> E6["BuildPhoto (#L87)<br/>info = entry.cached_info ??= ExifInfoReader.Resolve(...)"]
    end

    D --> BP
    BP --> F["SelectMany theo đúng thứ tự IMEI đầu vào"]
    F --> G["LastPhotoResponse{Status=200, Message='OK', Data=[...]}<br/>JSON PascalCase qua [JsonPropertyName]"]
```

- `cached_info` được gắn vào `LatestImageEntry` nằm **trong cache** → lần sau cùng ảnh khỏi đọc EXIF. Cache này mất khi thư mục ngày bị quét lại (mtime đổi) vì entry mới được tạo.
- Gom camera theo **chữ số trong tên channel** ([ChannelName.ExtractCameraId](../VNET_MEDIA_SERVER.Utils/ChannelName.cs#L10)): `CH1` và `CAM1` coi là cùng camera 1 → chỉ giữ 1 ảnh.
- Field không có dữ liệu luôn trả mặc định (`Id`, `UserId`, `DeviceId`, `Address`, `DeviceName`…) — muốn điền thì phải lấy từ nguồn khác (DB), server này không có.

---

## 8. Flow cache `LatestImageIndex`

File: [LatestImageIndex.cs](../VNET_MEDIA_SERVER.Dataflows/LatestImageIndex.cs). Cấu trúc dữ liệu trong RAM:

```mermaid
classDiagram
    class LatestImageIndex {
      _states : ConcurrentDictionary imeiDir → ImeiIndexState
      _ttl_ms : long
      GetLatestForImei(imei, filter)
      GetLatestByChannel(imeiDir)
      -Refresh(imeiDir, state)
      -ScanDateDir(dirPath, mtime)
      -MergeLatest(entries)
    }
    class ImeiIndexState {
      snapshot : IndexSnapshot (volatile)
      sync_root : object
      date_dirs : Dictionary dateDirName → DateDirSummary
      Publish(snapshot)
      TryGetFresh(now, ttl, out latest)
    }
    class IndexSnapshot {
      latest_by_channel : Dictionary channel → LatestImageEntry
      refreshed_at_ms : long
    }
    class DateDirSummary {
      last_write_utc : DateTime
      latest_by_channel : Dictionary channel → LatestImageEntry
    }
    class LatestImageEntry {
      file_path, file_name, channel, sort_key
      cached_info : ImageInfo
      IsNewerThan(other)
    }
    LatestImageIndex "1" --> "*" ImeiIndexState : key = baseDir/imei
    ImeiIndexState --> IndexSnapshot
    ImeiIndexState "1" --> "*" DateDirSummary
    DateDirSummary --> LatestImageEntry
    IndexSnapshot --> LatestImageEntry
```

Luồng xử lý:

```mermaid
sequenceDiagram
    autonumber
    participant Svc as ImageService / LastPhotoService
    participant I as LatestImageIndex
    participant St as ImeiIndexState
    participant D as ImageStorage
    Svc->>I: GetLatestForImei(imei, prefix) (#L28)
    loop mỗi baseDir
        I->>I: GetLatestByChannel(baseDir/imei) (#L41)
        I->>St: TryGetFresh(now, ttl) — KHÔNG lock
        alt còn hạn
            St-->>I: snapshot.latest_by_channel
        else hết hạn
            I->>St: lock(sync_root), TryGetFresh lần 2
            I->>I: Refresh (#L58)
            alt thư mục imei không tồn tại
                I->>I: _states.TryRemove → trả EMPTY
            else
                I->>D: ListSubdirectoryNames(imeiDir)
                loop mỗi thư mục ngày
                    I->>D: GetLastWriteTimeUtc(dir)
                    alt mtime == lần trước
                        I->>I: dùng lại DateDirSummary cũ
                    else
                        I->>D: ListImageFileNames(dir)
                        I->>I: ScanDateDir: TryGetSortKey → giữ mới nhất mỗi channel
                    end
                end
                I->>I: MergeLatest tất cả thư mục ngày
                I->>St: Publish(new IndexSnapshot{..., refreshed_at_ms=now})
            end
        end
    end
    I->>I: MergeLatest giữa các baseDir
    I->>I: lọc prefix bằng ChannelName.Matches (SAU cache)
    I-->>Svc: Dictionary channel → entry
```

**Khi sửa cần biết:**
- Thời gian dùng `Environment.TickCount64` (monotonic) → không bị ảnh hưởng khi đổi giờ hệ thống.
- Mọi thư mục con của `imeiDir` đều bị coi là "thư mục ngày" (không kiểm tra tên có đúng `yy-MM-dd`).
- So sánh "mới hơn" dùng `sort_key` 14 số — muốn thêm định dạng tên file mới **phải** sinh được sort_key cùng dạng ([TimestampParser](../VNET_MEDIA_SERVER.Utils/TimestampParser.cs)).
- Muốn dọn RAM (state không bao giờ bị xoá nếu thư mục còn tồn tại): thêm `last_access` vào `ImeiIndexState` + 1 `BackgroundService` quét `_states`.
- Muốn **xoá cache chủ động** sau khi DELETE: thêm hàm `Invalidate(imeiDir)` gọi `_states.TryRemove`, gọi từ `ImageService.DeleteImage`.

---

## 9. Flow parse tên file ảnh

File: [ImageFileName.cs](../VNET_MEDIA_SERVER.Utils/ImageFileName.cs) + [TimestampParser.cs](../VNET_MEDIA_SERVER.Utils/TimestampParser.cs)

```mermaid
flowchart TD
    N["fileName"] --> S["SplitParts: bỏ đuôi, Split('_')"]
    S --> CA{"IsChannelAccepted:<br/>parts ≥ 2 && ChannelName.Matches(parts[0], filter)"}
    CA -- không --> NULL[null / false]
    CA -- có --> OF{"IsOldFormatParts:<br/>parts[1].Length == 13 && parts[1][6] == '-'"}
    OF -- cũ --> PO["TimestampParser.TryParseOld(parts[1])<br/>yyMMdd-HHmmss, yy<69 → 20yy else 19yy<br/>sort_key = yyyyMMddHHmmss"]
    PO --> RO["ParsedImageName{channel, timestamp, is_old_format=true}<br/>(GPS/tài xế đọc EXIF sau)"]
    OF -- mới --> PL{"parts ≥ 6?"}
    PL -- không --> NULL
    PL -- có --> PN["TimestampParser.TryParseNew(parts[1])<br/>đúng 14 chữ số, sort_key = chính nó"]
    PN -- sai --> NULL
    PN -- đúng --> RN["ParsedImageName{<br/>lat=parts[2], lon=parts[3], speed=parts[4],<br/>driver_name=parts[5] ('-'→' '),<br/>driver_license=parts[6]?}<br/>'None'/rỗng → null"]
```

Ba hàm công khai và ai dùng:

| Hàm | Trả | Dùng bởi |
|---|---|---|
| `IsImageFile(name)` | đuôi `.jpg`/`.jpeg` (phân biệt hoa thường), không bắt đầu `.` | `ImageStorage.ListImageFileNames` |
| `TryGetSortKey(name, filter, out channel, out sortKey)` | nhẹ, không tạo object, không parse GPS | `LatestImageIndex.ScanDateDir` |
| `Parse(name, filter)` | `ParsedImageName` đầy đủ | `ImageService` (list/get/delete), `LastPhotoService`, `DebugScanService` |

> Thêm định dạng mới → sửa **cả** `Parse` và `TryGetSortKey` cho nhất quán, rồi kiểm bằng `/debug-scan?imei=...`.

---

## 10. Flow lấy GPS / tài xế

File: [ExifInfoReader.cs](../VNET_MEDIA_SERVER.Utils/ExifInfoReader.cs), [ExifValueParser.cs](../VNET_MEDIA_SERVER.Utils/ExifValueParser.cs)

```mermaid
flowchart TD
    R["Resolve(parsed, filePath)"] --> O{parsed.is_old_format?}
    O -- không --> NEW["ImageInfo từ tên file<br/>(lat, lon, driver_name, driver_license)"]
    O -- có --> EX["JpegMetadataReader.ReadMetadata(file, [ExifReader])<br/>chỉ đọc segment EXIF"]
    EX -- exception --> EMPTY["LogDebug + ImageInfo rỗng"]
    EX --> GPS["GpsDirectory: tag 2/1 (lat, ref), 4/3 (lon, ref)<br/>ExifValueParser.ToDecimalDegrees: D + M/60 + S/3600,<br/>S/W → âm, làm tròn 8 số"]
    GPS --> DESC["ExifIfd0 tag 270 ImageDescription<br/>ExifValueParser.ParseDriverInfo: JSON<br/>{driver_name, driver_code}"]
    DESC --> OUT[ImageInfo]
```

- `driver_license` trả ra lấy từ key JSON **`driver_code`**.
- Số `0` trong JSON → coi như rỗng (null).

---

## 11. Flow gửi file

File: [MediaFileResponder.Send#L27](../VNET_MEDIA_SERVER.Utils/MediaFileResponder.cs#L27)

```mermaid
flowchart TD
    A["Send(response, path, contentType, cacheControl, downloadName?)"] --> B{cacheControl != null}
    B -- có --> B1[set header Cache-Control]
    B --> C{USE_X_ACCEL_REDIRECT}
    B1 --> C
    C -- false --> D["PhysicalFileResult<br/>LastModified = mtime, EnableRangeProcessing<br/>FileDownloadName nếu có (→ attachment)"]
    C -- true --> E["Header X-Accel-Redirect = X_ACCEL_PREFIX + path (encode từng segment)<br/>ContentType, Content-Disposition nếu có<br/>→ EmptyResult (nginx gửi file)"]
```

Ai gọi: `/image` (cache 1 năm), `/latest-images` (`no-cache`), `/download-video` (không đặt cache, có `downloadName`).

---

## 12. Flow video

File: [VideoService.cs](../VNET_MEDIA_SERVER.Services/VideoService.cs)

```mermaid
flowchart TD
    V["ValidateVideoParams: rỗng → 400,<br/>PathGuard filename/imei → 400"] --> G["ImageStorage.GetVideoFile<br/>{VIDEO_BASE_DIR}/{imei}/{filename}"]

    G --> DL{"/download-video"}
    DL -- null --> D404[404 Video file not found]
    DL -- có --> CU{"ClassifyUpload == uploading?"}
    CU -- có --> D409[409 Video is still uploading]
    CU -- không --> DS["content_type theo đuôi (VIDEO_CONTENT_TYPES)<br/>→ MediaFileResponder.Send(..., downloadName=filename)"]

    G --> ST{"/video-status"}
    ST -- null --> S0["{status:'not_found', size:0, last_modified:null}"]
    ST -- có --> S1["status = ClassifyUpload<br/>size = Length<br/>last_modified = LastWriteTimeUtc + 7h"]
```

`ClassifyUpload` ([#L75](../VNET_MEDIA_SERVER.Services/VideoService.cs#L75)): `size == 0` hoặc `mtime > now - VIDEO_STABLE_SECONDS` → `uploading`, còn lại `ready`.

Lưu ý: video **không** gọi `Uri.UnescapeDataString` như ảnh, và chỉ có **1** thư mục gốc.

---

## 13. Flow `/debug-scan`

File: [DebugScanService.Scan#L32](../VNET_MEDIA_SERVER.Services/DebugScanService.cs#L32)

```mermaid
flowchart TD
    A[AdminKeyGuard.Require] --> B["imei trim, PathGuard; limit mặc định 5"]
    B --> C["for baseDir: ScanBaseDir<br/>exists? → TryListSortedEntries → child_count, children_sample"]
    C --> D{imei có?}
    D -- có --> E["ScanImeiDir: liệt kê thư mục ngày (limit đầu tiên theo tên)"]
    E --> F["ScanDateDir: file_count_all, file_count_matched_patterns,<br/>files_sample, parse_check"]
    F --> G["DescribeFileName: format 'cu'/'moi',<br/>Parse ok → ParseCheckSucceeded (date_dir_mong_doi...)<br/>fail → ParseCheckFailed (reason)"]
```

Dùng khi: ảnh có trên đĩa nhưng không hiện ở `/images` → xem `parse_check` có fail không, `date_dir_mong_doi` có khớp tên thư mục thật không.

---

## 14. Flow thống kê request

```mermaid
sequenceDiagram
    participant MW as RequestStatsMiddleware
    participant Co as RequestStatsCollector
    participant E as EndpointRequestStats
    participant Rp as RequestStatsReporter (BackgroundService)
    MW->>Co: Record(endpoint, status, ms) mỗi request
    Co->>E: GetOrAdd(endpoint).Record — Interlocked
    Note over E: total++, success/failed/error++ (2xx3xx/4xx/5xx),<br/>cộng ms, CAS max, status_counts[code]++
    loop PeriodicTimer mỗi REQUEST_STATS_INTERVAL_SECONDS
        Rp->>Co: TakeSnapshot() = Interlocked.Exchange(bảng mới)
        Rp->>Rp: Report: log tổng + từng endpoint (sort theo total giảm dần), tô màu ConsoleColorizer
    end
```

File: [RequestStatsMiddleware.cs](../VNET_MEDIA_SERVER.Utils/RequestStatsMiddleware.cs), [RequestStatsCollector.cs](../VNET_MEDIA_SERVER.Dataflows/RequestStatsCollector.cs), [EndpointRequestStats.cs](../VNET_MEDIA_SERVER.Dataflows/EndpointRequestStats.cs), [RequestStatsReporter.cs](../VNET_MEDIA_SERVER.Services/RequestStatsReporter.cs).

Muốn xuất thống kê ra chỗ khác (Prometheus, file…): sửa `RequestStatsReporter.Report` — dữ liệu đã có sẵn trong `snapshot`.

---

## 15. Bảng tra: thông báo lỗi → chỗ ném ra

Gặp lỗi phía client, tra message ở đây để biết code nào trả về.

| HTTP | Message | Ném ở |
|---|---|---|
| 400 | `Missing imei parameter` | `ImageService.ParseImageRequest` / `RequireSafeImei`, `ImageListQueryParser.Parse`, `VideoService.ValidateVideoParams` |
| 400 | `Missing filename parameter` | `ImageService.ParseImageRequest`, `VideoService.ValidateVideoParams` |
| 400 | `Missing from parameter` / `Missing to parameter` | `ImageListQueryParser.Parse` |
| 400 | `Invalid imei` / `Invalid filename` | `PathGuard` được gọi trong các hàm trên + `DebugScanService.Scan` |
| 400 | `Invalid order_by parameter...` | `ImageListQueryParser.Parse` |
| 400 | `page_no must be greater than or equal to 1` | `ImageListQueryParser.Parse` |
| 400 | `Invalid date format. Use yyyy-MM-dd HH:mm:ss` | `ImageListQueryParser.ParseQueryDateTime` |
| 400 | `Time range too long. Maximum is N days` | `ImageListQueryParser.Parse` |
| 400 | `page_no exceeds total_pages (N)` | `ImageService.Paginate` |
| 400 | `Cannot parse filename format...` | `ImageService.ParseImageRequest` |
| 400 (JSON) | `imeis parameter required` | `LastPhotoService.GetLastPhotos` |
| 401 | `Unauthorized` | `AdminKeyGuard.Require` |
| 404 | `Image file not found` | `ImageService.FindImagePath` / `DeleteImage` |
| 404 | `No file found` | `ImageService.FindLatestImagePath` |
| 404 | `Video file not found` | `VideoService.FindVideo` |
| 409 | `Video is still uploading` | `VideoService.FindVideo` |
| 500 | `Internal Server Error` | `MediaControllerBase.Execute` (exception không lường trước — xem log `Loi xu ly ...`) |
