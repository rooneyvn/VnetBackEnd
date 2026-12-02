# 02 — Luồng xử lý một request báo cáo

Lấy ví dụ `GET /v1/data/bc05?username=abc&from=2026-11-01 00:00:00&to=2026-11-02 00:00:00&license_plates=123,456`.

```mermaid
sequenceDiagram
    autonumber
    participant FE as Client
    participant MW as TokenVerifier
    participant C as DataController.BC05
    participant L as ReportLogic.ProcessBC05
    participant MY as MysqlCommon
    participant MG as MongoCommon
    participant M as BC05DataModel
    participant T as ReportTemplate

    FE->>MW: GET /v1/data/bc05 + Authorization
    MW->>MW: AES giải mã → Base64 → "user@time@role@session@access"
    alt thiếu header / hết hạn (>24h) / sai định dạng
        MW-->>FE: 401
    end
    MW->>C: next()
    C->>C: Parse from/to "yyyy-MM-dd HH:mm:ss"<br/>>30 ngày → ghi logs/large_requets.txt
    C->>L: ProcessBC05(username, from, to, license_plates)
    L->>MY: GetSortedListDeviceByUsername(username)
    L->>L: lọc theo danh sách id trong license_plates
    L->>MY: VitriotoLocation.GetListByUsername (địa điểm KH)
    loop mỗi thiết bị
        L->>MG: GetZDataFromToASC(device.Id, from, to)
        L->>M: new BC05DataModel(...) cho từng đoạn vi phạm
    end
    L-->>C: List<BC05DataModel>
    C->>T: new ReportTemplate(list)
    T-->>FE: 200 { report_name, headers, data[][] ... }
    Note over C,FE: Exception bất kỳ → 501 + ex.Message
```

## 1. Middleware `TokenVerifier`

File: `VNET_REPORT_APIS.Middlewares/TokenVerifier.cs`

- **Bỏ qua xác thực** cho: `/ping`, `/v1/data/zdata-export`.
- Token = `Authorization` header, bỏ tiền tố `Bearer `.
- Giải mã: `AES.DecodeAndDecrypt(token)` → `MF.Base64Decode(...)` → chuỗi dạng
  `username@yyyy/MM/dd HH:mm:ss@roleId@sessionId@access`.
- Hợp lệ khi có đủ 5 phần, phần cuối là `access`, và thời điểm phát hành chưa quá **1440 phút (24h)**.
- Có một **token cố định** được hard-code luôn hợp lệ (xem [07](07-van-de-ton-dong.md)).
- Token được lưu vào `context.Items["token"]` nhưng **không controller nào dùng** → middleware **không kiểm tra** `username` trong query có khớp user trong token hay không.

Muốn đổi thời hạn token → sửa `issuedAt.AddMinutes(1440.0)`. Muốn thêm route public → thêm vào điều kiện `route == ...` (so sánh chữ thường).

## 2. Controller

File: `VNET_REPORT_APIS.Controllers/DataController.cs`, route gốc `v1/data`.

Mọi action đều theo một khuôn:

```csharp
try {
    DateTime dateFrom = DateTime.ParseExact(from, "yyyy-MM-dd HH:mm:ss", ...);
    DateTime dateTo   = DateTime.ParseExact(to,   "yyyy-MM-dd HH:mm:ss", ...);
    if ((dateTo - dateFrom).TotalDays > Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST)  // 30
        Program.WriteLargeRequetQuery(Request, "...");    // chỉ ghi log, KHÔNG chặn
    var bc = ReportLogic.ProcessBCxx(...);
    return Ok(new ReportTemplate(bc));
} catch (Exception ex) {
    Program.WriteError(ex.ToString());
    return StatusCode(501, ex.Message);
}
```

- Mọi endpoint là `GET`, tham số qua query string, tên tham số = tên biến C#.
- Lỗi luôn trả **501** (không phải 500/400) — frontend cần biết điều này.
- Endpoint phụ trợ (không phải báo cáo): `devices`, `drivers`, `sensors-temperature`, `sensors-fuel`, `business-unit`, `manage-department`, `zdata-export` (CSV).

## 3. ReportLogic — khung chung của `ProcessBCxx`

File: `VNET_REPORT_APIS/ReportLogic.cs`. Gần như mọi hàm đều:

```mermaid
flowchart TD
    A[GetSortedListDeviceByUsername] --> B{license_plates rỗng?}
    B -- không --> C[Lọc devices theo<br/>a.Id.ToString nằm trong danh sách]
    B -- có --> D[Giữ tất cả]
    C --> E{devices rỗng?}
    D --> E
    E -- có --> R[return rỗng]
    E -- không --> F[VitriotoLocation.GetListByUsername<br/>địa điểm riêng của khách]
    F --> G[foreach device]
    G --> H[Lấy sensor nếu cần<br/>MysqlCommon.GetSensorByDeviceId]
    H --> I[Lấy ZData từ Mongo<br/>GetZDataFromToASC / ByDate / AsDateDict]
    I --> J[Tiền xử lý: FuelUtils.ProcessNullValueFuel,<br/>ReportUtils.GetListDataOverSpeed ...]
    J --> K[Duyệt tuần tự các điểm,<br/>cắt thành đoạn theo điều kiện]
    K --> L[new BCxxDataModel đoạn]
    L --> M{getValid?}
    M -- true --> N[thêm vào kết quả]
```

⚠️ **Tham số `license_plates` thực chất là danh sách `device id`** (chuỗi, phân tách bởi dấu phẩy), không phải biển số. Code so sánh `a.Id.ToString()`. Một số hàm đặt tên luôn là `device_ids`.

Danh sách thiết bị (`GetSortedListDeviceByUsername`) gồm thiết bị của user **và mọi user con** (`VitriotoUser.GetChildUser`) + thiết bị được gán qua `tbl_subuserdevices`, sắp xếp theo cột `device_sorts` của user.

## 4. BCxxDataModel — nơi tính chỉ số

File: `VNET_REPORT_APIS.Models.ReportModel/BCxxDataModel.cs`. Tất cả kế thừa `ReportDataModelAbstract`:

- `setValid(false)` trong constructor nếu dữ liệu không đủ → `ReportLogic` bỏ qua bản ghi.
- Constructor nhận `DeviceInfo`, danh sách `ZData` (một đoạn hoặc một ngày), sensor, locations… và gán các property.
- Địa chỉ được tính trong model qua `AddressLookup.TakeAddress(lat, lng, locations)`.

## 5. ReportTemplate — chuyển thành bảng

File: `VNET_REPORT_APIS.Models/ReportTemplate.cs`. Mỗi báo cáo có **một constructor overload** riêng:

```csharp
public ReportTemplate(List<BC05DataModel> inputData) {
    report_name = "Báo cáo vi phạm tốc độ";
    headers = new List<string> { "...", "..." };
    foreach (var p in inputData) data.Add(p.ConvertPropertiesToStringList());
}
```

`ConvertPropertiesToStringList()` (trong `ReportDataModelAbstract`) dùng **reflection**, duyệt **mọi public property theo thứ tự khai báo** và đổi sang chuỗi:

| Kiểu | Định dạng |
|---|---|
| `DateTime` | `dd-MM-yyyy HH:mm:ss` |
| `double` / `decimal` | làm tròn 2 số, InvariantCulture |
| `List<TripInfo>` | nối bằng ` -> ` |
| `List<BC28DataModel.TemperatureData>` | mỗi phần tử thành 2 cột (ADC, nhiệt độ) |
| `null` | `""` |
| khác | `ToString()` |

Bỏ qua các property tên `device_id`, `report_date`, `report_timestamp` (dùng cho cache Mongo).

> **Hệ quả quan trọng:** thêm / xoá / **đổi thứ tự** property trong `BCxxDataModel` sẽ làm lệch cột so với `headers`. Luôn sửa 2 nơi cùng lúc. Một số model override `ConvertPropertiesToStringList` — kiểm tra trước khi sửa.

JSON trả về:

```json
{
  "Total": 0, "PageSize": 0, "PageIndex": 0,
  "report_name": "Báo cáo vi phạm tốc độ",
  "headers": ["..."],
  "headers_mobile": [],
  "summary_headers": [],
  "data": [["...", "..."]],
  "summary_data": [],
  "map_data": {}
}
```

Ngoại lệ — trả thẳng object, **không** bọc `ReportTemplate`: `bc24/devices`, `bc24/fuel-history`, `bc24/data-chart`, `bc27/devices`, `bc27`.
