# VNET_ADDRESS_LOOKUP — Tài liệu hệ thống

> Tài liệu này mô tả lại code dịch ngược (ILSpy) từ `VNET_ADDRESS_LOOKUP.dll` (.NET 8).
> Viết lại để hiểu service làm gì, chạy thế nào, phụ thuộc vào đâu và có rủi ro gì.

## 1. Tóm tắt một câu

Đây là một **Web API reverse-geocoding** (đổi tọa độ GPS → địa chỉ chữ tiếng Việt) dành cho hệ thống TopGPS:
client gửi `latitude/longitude`, service trả về chuỗi kiểu:

```
Đường Tràng Thi, Phường Hoàn Kiếm, Thành phố Hà Nội
```

Nó **không gọi Google/OSM bên ngoài**, mà tự tra trên dữ liệu bản đồ nội bộ:

| Nguồn | Dùng để lấy | Ở đâu |
|---|---|---|
| PostgreSQL + PostGIS, bảng `giaothong` | **Tên đường** gần nhất (cột `tenduong`) | `localhost:13455`, DB `gis` |
| File `Data/vn_communes.geojson` (nạp vào RAM) | **Xã/Phường + Tỉnh** chứa điểm | Thư mục `Data/` cạnh file chạy |
| PostgreSQL + PostGIS, bảng `hanhchinhxa` | Địa chỉ dự phòng (xã, huyện, tỉnh) | Cùng DB `gis` |

## 2. Cấu trúc code

| File | Vai trò |
|---|---|
| [VNET_ADDRESS_LOOKUP/Program.cs](VNET_ADDRESS_LOOKUP/Program.cs) | Điểm khởi động; chứa **toàn bộ logic truy vấn PostGIS**, cache toàn cục, chuỗi kết nối, hàm log |
| [VNET_ADDRESS_LOOKUP/Startup.cs](VNET_ADDRESS_LOOKUP/Startup.cs) | Cấu hình ASP.NET Core: CORS mở toàn bộ, MVC, JSON Newtonsoft |
| [VNET_ADDRESS_LOOKUP/CustomDateTimeConverter.cs](VNET_ADDRESS_LOOKUP/CustomDateTimeConverter.cs) | Định dạng ngày JSON `yyyy-MM-dd HH:mm:ss` (thực tế API không trả ngày nào) |
| [VNET_ADDRESS_LOOKUP.Controllers/AddressController.cs](VNET_ADDRESS_LOOKUP.Controllers/AddressController.cs) | **Endpoint duy nhất** `GET /Address/lookup` — điều phối flow |
| [VNET_ADDRESS_LOOKUP.Models/CommuneLocator.cs](VNET_ADDRESS_LOOKUP.Models/CommuneLocator.cs) | Đọc GeoJSON ranh giới xã, dựng chỉ mục không gian **Quadtree** trong RAM, tìm xã chứa điểm |
| [VNET_ADDRESS_LOOKUP.Models/CommuneInfo.cs](VNET_ADDRESS_LOOKUP.Models/CommuneInfo.cs) | DTO: tên địa chỉ xã + hình học (polygon) |
| [VNET_ADDRESS_LOOKUP.csproj](VNET_ADDRESS_LOOKUP.csproj) | Tham chiếu DLL: Npgsql, NetTopologySuite (+GeoJSON, Features), Newtonsoft |

## 3. Flow khởi động

```mermaid
flowchart TD
    A[Main] --> B["new CommuneLocator('Data/vn_communes.geojson')"]
    B --> B1[Đọc toàn bộ file GeoJSON]
    B1 --> B2["Với mỗi feature: lấy loai, ten_xa, ten_tinh<br/>Name = '{loai} {ten_xa}, {ten_tinh}'"]
    B2 --> B3[Insert bounding box polygon vào Quadtree]
    B3 --> C["Self-test: tra tọa độ Hà Nội (21.0278, 105.8342)<br/>in kết quả màu xanh ra console"]
    B -. lỗi, vd thiếu file .-> E["In lỗi đỏ, _communeLocator = null<br/>(KHÔNG dừng chương trình)"]
    C --> D["Chạy web server http://0.0.0.0:9999"]
    E --> D
```

Lưu ý:
- Cổng **9999 được hard-code** bằng `UseUrls(...)`, nên `launchSettings.json` (13100/13101) không có tác dụng khi chạy bản build này.
- Đường dẫn `Data/vn_communes.geojson` là **tương đối theo thư mục làm việc** (CWD) lúc chạy, không phải thư mục chứa DLL.
- Bước self-test cũng gọi PostGIS — nếu DB chưa lên thì sẽ log lỗi "Error initializing CommuneLocator" (thông báo gây hiểu nhầm, nhưng locator vẫn đã nạp xong).

## 4. API

### `GET /Address/lookup?latitude={lat}&longitude={lon}`

| | |
|---|---|
| Tham số | `latitude`, `longitude` (double, query string). Thiếu tham số → mặc định `0` |
| Thành công | `200 OK`, body là **chuỗi địa chỉ** (có thể là chuỗi rỗng nếu không tìm thấy gì) |
| Lỗi | `400 Bad Request`, body là `ex.Message` |
| CORS | Cho phép mọi origin / header / method |

Ví dụ:

```
GET http://<server>:9999/Address/lookup?latitude=21.0278&longitude=105.8342
→ 200  "Đường Tràng Thi, Phường Hoàn Kiếm, Thành phố Hà Nội"
```

## 5. Flow xử lý một request

```mermaid
flowchart TD
    R["GET /Address/lookup?latitude&longitude"] --> K["key = (round(lat,4), round(lon,4))<br/>≈ ô lưới ~11m"]
    K --> C{key có trong<br/>geo_cache?}
    C -- có --> RET1[Trả địa chỉ từ cache]
    C -- không --> S1["① TakeRoadNameViaPostgis<br/>tên đường gần nhất trong bán kính 0.0008° (~89m)"]
    S1 --> S2["② CommuneLocator.FindCommune<br/>xã/phường + tỉnh chứa điểm (RAM)"]
    S2 --> D{Cả tên đường<br/>VÀ xã đều có?}
    D -- có --> OK["'Đường {road}, {xã}, {tỉnh}'"]
    D -- thiếu 1 trong 2 --> FB["③ TakeAddressViaPostgis (dự phòng)<br/>tra bảng hanhchinhxa + giaothong"]
    OK --> SAVE[Lưu vào geo_cache]
    FB --> SAVE
    SAVE --> RET2[200 OK + chuỗi địa chỉ]
    S1 -. exception .-> ERR[400 BadRequest ex.Message]
    S2 -. exception .-> ERR
    FB -. exception .-> ERR
```

### ① `TakeRoadNameViaPostgis(lat, lon)` — tên đường

```sql
SELECT tenduong FROM giaothong m
WHERE m.tenduong <> ''
  AND ST_DWithin(m.geom, ST_SetSRID(ST_MakePoint(@lon, @lat), 4326), 0.0008)
ORDER BY ST_Distance(m.geom, ST_SetSRID(ST_MakePoint(@lon, @lat), 4326))
LIMIT 1;
```

- Bảng `giaothong` = lớp đường giao thông (line), SRID 4326 (WGS84).
- Lấy đoạn đường **có tên** gần nhất, trong phạm vi `0.0008 độ` (≈ 89 m theo vĩ độ; đơn vị là *độ* chứ không phải mét).
- Có tham số hóa (`@lat`, `@lon`) → an toàn.
- `TakeRoadNameViaPostgisOld` là phiên bản cũ (dùng `ST_Expand` + `&&` + `string.Format`), **không còn được gọi**.

### ② `CommuneLocator.FindCommune(lat, lon)` — xã/phường

- Tạo `Point(lon, lat)`, hỏi Quadtree các xã có bounding box chứa điểm, rồi kiểm tra chính xác `polygon.Contains(point)`.
- Trả `"{loai} {ten_xa}, {ten_tinh}"` (vd. `Phường Hoàn Kiếm, Thành phố Hà Nội`) hoặc `""`.
- Dữ liệu GeoJSON chỉ có **xã + tỉnh (2 cấp)** → khớp với mô hình hành chính mới sau sáp nhập 2025 (bỏ cấp huyện).
- Toàn bộ trong RAM → rất nhanh, không tốn truy vấn DB.

### ③ `TakeAddressViaPostgis(lat, lon)` — dự phòng

Chỉ chạy khi ① hoặc ② trả rỗng. Một câu SQL:
- Tìm polygon trong bảng `hanhchinhxa` chứa điểm → lấy `type_4, name_4` (loại + tên xã), `name_3` (huyện), `name_2` (tỉnh).
- Subquery lấy `tenduong` gần nhất từ `giaothong` (logic giống bản "Old").
- Ghép các phần **không rỗng**: `Đường {tenduong}, {type_4} {name_4}, {name_3}, {name_2}`.
- Bảng này có **3 cấp (xã, huyện, tỉnh)** → dữ liệu hành chính kiểu cũ. Vì vậy cùng 1 service có thể trả 2 định dạng địa chỉ khác nhau tùy nhánh.
- Nếu điểm không nằm trong xã nào (vd. ngoài biển) → trả `""`.

### Cache `geo_cache`

- `Dictionary<Tuple<double,double>, string>` tĩnh, sống suốt vòng đời process.
- Key làm tròn 4 chữ số thập phân (~11 m). Mọi điểm trong cùng ô dùng chung kết quả của request đầu tiên.
- **Cache cả kết quả rỗng**.
- Không giới hạn kích thước, không hết hạn.

## 6. Phụ thuộc hạ tầng để chạy được

1. **.NET 8 runtime** (ASP.NET Core).
2. **PostgreSQL + PostGIS** tại `localhost:13455`, DB `gis`, user `vnet_backend`, có các bảng:
   - `giaothong(tenduong text, geom geometry SRID 4326)` — nên có GiST index trên `geom`.
   - `hanhchinhxa(type_4, name_4, name_3, name_2, geom geometry SRID 4326)`.
3. File **`Data/vn_communes.geojson`** với thuộc tính `loai`, `ten_xa`, `ten_tinh`, đặt trong thư mục `Data` tính từ thư mục làm việc khi chạy.
   ⚠️ Thư mục `Data/` trong source hiện **đang trống** — cần lấy file này từ server đang chạy.
4. Cổng **9999** mở.

## 7. Các vấn đề / rủi ro phát hiện trong code

| # | Mức | Vấn đề | Hệ quả |
|---|---|---|---|
| 1 | Cao | **Thiếu file GeoJSON ⇒ `_communeLocator` = null**. Controller gọi `_communeLocator.FindCommune` mà không kiểm tra null | Mọi request (không có trong cache) trả **400 "Object reference not set..."**; nhánh dự phòng ③ không bao giờ được chạy |
| 2 | Cao | `geo_cache` là `Dictionary` thường, bị nhiều request ghi đồng thời | Không thread-safe: có thể ném exception ngẫu nhiên, hỏng dictionary, thậm chí treo CPU 100% (vòng lặp vô hạn khi resize đồng thời). Nên đổi sang `ConcurrentDictionary` / `IMemoryCache` |
| 3 | Cao | **Mật khẩu DB hard-code** trong DLL (`Program.POSTGIS_CONNECTION_STRING`) | Ai có file DLL đều đọc được (như chính việc dịch ngược này). Nên đưa vào `appsettings.json`/biến môi trường và đổi mật khẩu |
| 4 | TB | Cache không giới hạn, không hết hạn, cache cả chuỗi rỗng | RAM tăng dần theo số ô 11 m đã tra; lỗi dữ liệu tạm thời bị "đóng băng" cho tới khi restart |
| 5 | TB | Truy vấn dùng tọa độ gốc nhưng cache theo tọa độ làm tròn | Kết quả của 1 ô phụ thuộc request nào đến trước (khác biệt nhỏ, thường chấp nhận được) |
| 6 | TB | Hai nguồn hành chính khác chuẩn (GeoJSON 2 cấp mới vs `hanhchinhxa` 3 cấp cũ) | Địa chỉ trả về không đồng nhất định dạng |
| 7 | Thấp | Mỗi request mở kết nối DB mới (`new NpgsqlConnection`) | Có connection pooling của Npgsql nên vẫn ổn; chỉ lưu ý giới hạn pool |
| 8 | Thấp | `Contains` trả false với điểm nằm đúng trên ranh giới xã | Rơi xuống nhánh dự phòng; có thể dùng `Covers` |
| 9 | Thấp | Code thừa: `TakeRoadNameViaPostgisOld`, biến `key` trong `TakeAddressViaPostgis`, `AddMemoryCache`/`AddDistributedMemoryCache` không dùng, `UseHsts` khi chỉ chạy HTTP | Không ảnh hưởng chức năng |
| 10 | Thấp | Không validate input (lat/lon ngoài phạm vi, thiếu tham số → 0,0) | Trả chuỗi rỗng, cache key (0,0) |

## 8. Các sửa đổi đã áp dụng (so với bản dịch ngược gốc)

| Vấn đề (mục 7) | Đã sửa thế nào |
|---|---|
| #1 locator null | Controller dùng `_communeLocator?.FindCommune(...) ?? ""` → thiếu GeoJSON thì tự rơi xuống nhánh dự phòng `hanhchinhxa` thay vì trả 400. Đường dẫn GeoJSON đọc từ cấu hình `AddressLookup:CommuneGeoJsonPath`; nếu không thấy theo thư mục làm việc thì thử thêm theo thư mục chứa DLL |
| #2 cache không thread-safe | `geo_cache` đổi sang `ConcurrentDictionary<(double Lat, double Lon), string>` |
| #3 mật khẩu hard-code | Bỏ khỏi code; đọc `ConnectionStrings:PostGIS` từ `appsettings.json` hoặc biến môi trường `ConnectionStrings__PostGIS` (ưu tiên biến môi trường). Thiếu cấu hình → service báo lỗi và thoát mã 1 |
| #4 cache vô hạn / cache rỗng | Giới hạn `AddressLookup:MaxCacheEntries` (mặc định 500.000, vượt thì xóa sạch); không cache kết quả rỗng |
| Khác | Self-test lúc khởi động tách riêng, thông báo lỗi đúng nguyên nhân; console xuất UTF-8; bỏ dòng `RefSafetyRules` do ILSpy sinh ra (làm build lỗi CS8335) |

Cấu hình mới trong `appsettings.json`:

```json
"ConnectionStrings": { "PostGIS": "Host=...;Port=13455;Database=gis;Username=...;Password=..." },
"AddressLookup": { "CommuneGeoJsonPath": "Data/vn_communes.geojson", "MaxCacheEntries": 500000 }
```

Trên server Linux có thể đặt mật khẩu qua biến môi trường thay vì để trong file:

```bash
export ConnectionStrings__PostGIS="Host=localhost;Port=13455;Database=gis;Username=vnet_backend;Password=..."
```

> Mật khẩu cũ đã nằm trong DLL cũ (đã bị lộ với bất kỳ ai có file) — nên **đổi mật khẩu DB** và chỉ đặt mật khẩu mới qua cấu hình.

## 9. Cách chạy thử

```powershell
# trong thư mục chứa VNET_ADDRESS_LOOKUP.dll và thư mục Data/
dotnet VNET_ADDRESS_LOOKUP.dll
```

```powershell
curl "http://localhost:9999/Address/lookup?latitude=21.0278&longitude=105.8342"
```
