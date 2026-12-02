# ReportAPISV — Tài liệu kỹ thuật

Service HTTP (ASP.NET Core, .NET 8) trả về **dữ liệu báo cáo GPS** (BC01 … BC48) cho frontend TopGPS V3.
Service chỉ **đọc** dữ liệu thô do các service khác ghi vào (MySQL, MongoDB, PostGIS), tính toán báo cáo
trong bộ nhớ rồi trả JSON. Riêng 4 báo cáo theo ngày (BC01, BC03, BC25, BC26) được **cache lại vào MongoDB**.

> Lưu ý: phần lớn code là bản **decompile** (có các comment `//IL_xxxx`, cast kiểu `((DbConnection)(object)x)`).
> Logic vẫn đúng, chỉ là cú pháp hơi rườm rà — đừng ngạc nhiên khi đọc.

## Mục lục

| File | Nội dung |
|---|---|
| [01-kien-truc-va-khoi-dong.md](01-kien-truc-va-khoi-dong.md) | Sơ đồ tổng thể, cấu trúc thư mục, flow khởi động, `config.txt` |
| [02-luong-request.md](02-luong-request.md) | Một request đi qua những đâu: middleware xác thực → controller → ReportLogic → DAO → model → ReportTemplate |
| [03-nguon-du-lieu.md](03-nguon-du-lieu.md) | MySQL / MongoDB / PostGIS: bảng, collection, hàm DAO, các bộ lọc ngầm |
| [04-danh-muc-bao-cao.md](04-danh-muc-bao-cao.md) | Bảng tra cứu từng báo cáo: endpoint, tham số, nguồn dữ liệu, file cần sửa |
| [05-cache-va-job.md](05-cache-va-job.md) | Cơ chế cache báo cáo ngày (BC01/03/25/26) và job chạy nền |
| [06-huong-dan-sua-code.md](06-huong-dan-sua-code.md) | Muốn sửa X thì vào đâu; checklist thêm báo cáo mới |
| [07-van-de-ton-dong.md](07-van-de-ton-dong.md) | Bug / rủi ro đã phát hiện khi đọc code, cần lưu ý khi sửa |

## Tóm tắt 30 giây

```mermaid
flowchart LR
    FE[Frontend / Client] -->|GET /v1/data/bcXX<br/>Authorization: Bearer token| MW[TokenVerifier<br/>middleware]
    MW --> C[DataController]
    C --> L[ReportLogic.ProcessBCXX]
    L --> MY[(MySQL<br/>thiết bị, user, sensor,<br/>địa điểm, trạm thu phí)]
    L --> MG[(MongoDB<br/>tbl_zdata_yyyyMMdd<br/>tbl_zspeed_*, tbl_zdrivers)]
    L --> M[BCxxDataModel<br/>tính toán chỉ số]
    M --> AL[AddressLookup<br/>địa điểm KH → cache → GeoJSON xã → PostGIS]
    L --> T[ReportTemplate<br/>headers + data dạng chuỗi]
    T --> FE
    L -. BC01/03/25/26 .-> CACHE[(Mongo<br/>tbl_bcXX_date_reports)]
```

**Muốn sửa nội dung một báo cáo** → thường chỉ đụng 3 chỗ:
1. `VNET_REPORT_APIS/ReportLogic.cs` → hàm `ProcessBCxx` (lọc thiết bị, lấy dữ liệu, cắt đoạn/ghép đoạn).
2. `VNET_REPORT_APIS.Models.ReportModel/BCxxDataModel.cs` → constructor tính các cột.
3. `VNET_REPORT_APIS.Models/ReportTemplate.cs` → constructor `ReportTemplate(List<BCxxDataModel>)` khai báo tiêu đề cột.

Thứ tự **property** trong `BCxxDataModel` phải khớp thứ tự **headers** trong `ReportTemplate` (xem [02](02-luong-request.md#5-reporttemplate--chuyển-thành-bảng)).
