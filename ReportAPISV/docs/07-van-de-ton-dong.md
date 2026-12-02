# 07 — Vấn đề tồn đọng phát hiện khi đọc code

Ghi nhận ngày 02/12/2026, **chưa sửa**. Sắp theo mức độ.

## Bảo mật

| # | Vấn đề | Vị trí | Hệ quả |
|---|---|---|---|
| S1 | **Không kiểm tra quyền theo user**: middleware chỉ kiểm tra token còn hạn, còn `username` lấy từ query string | `TokenVerifier.cs`, mọi action `DataController` | Ai có token hợp lệ đều xem được báo cáo của **bất kỳ** tài khoản nào bằng cách đổi `username` |
| S2 | **Token "master" hard-code** luôn hợp lệ, không hết hạn | `TokenVerifier.InvokeAsync` | Lộ chuỗi này = truy cập toàn bộ dữ liệu vĩnh viễn |
| S3 | `zdata-export` **không cần token** và xuất toàn bộ dữ liệu thô theo biển số | `TokenVerifier` (whitelist), `DataController.ExportZdata` | Ai biết biển số đều tải được lịch sử vị trí xe |
| S4 | **SQL injection**: ghép chuỗi trực tiếp `username` vào câu SQL | `MysqlCommon.GetListDeviceByUsername` (`tbl_lastdata_topgps where username = '{username}'`), `VitriotoUser.GetDeviceIds`, … | `username` đến thẳng từ query string |
| S5 | `config.txt` chứa mật khẩu DB và **đang được commit** vào git | `config.txt` | Nên đưa vào `.gitignore`, commit `config.example.txt` |

## Logic / bug

### ✅ Đã sửa (02/12/2026) — Job tính trước
Trước: `CalculateReports` gọi `CalculateReportsFromTo(fromDateString, fromDateString)` (`from == to` → vòng lặp không chạy,
job không tạo báo cáo nào), và điều kiện `(Hour == 3 && Minute == 0) || Second == 0` làm job chạy **mỗi phút**.
Sau: truyền `(fromDateString, toDateString)`; `RunTask` chỉ chạy lúc 03:00 giờ VN, **1 lần/ngày** (biến `lastCalculateReportsDate`).

### ✅ Đã sửa (02/12/2026) — Key ngày của BC01 dùng `"dd-mm-yyyy"`
Trước: `mm` là **phút** → key `02-00-2026` trùng cho 02/01 và 02/02; khoảng thời gian vắt qua nhiều tháng thì các ngày cùng số
đè lên nhau. Sau: đổi thành `"dd-MM-yyyy"` ở `ReportLogic.ProcessBC01` và `BC01DataModel.GetFromToByDevice`.
Không cần xoá cache Mongo: key chỉ dùng trong bộ nhớ.

### Khác
| # | Vấn đề | Vị trí |
|---|---|---|
| L1 | Tham số tên `license_plates` nhưng so sánh với **device id** — dễ gây nhầm cho frontend | Hầu hết `ProcessBCxx` |
| L2 | Hard-code `device_id == 5209872` bỏ dữ liệu trước 21/04/2026 | `MongoCommon` (3 chỗ) |
| L3 | `Main` test tra địa chỉ với username hard-code `"dnkimanhnt"` mỗi lần khởi động (query MySQL thừa) | `Program.Main` |
| L4 | `AddressLookup.geo_cache` là `Dictionary` static: không thread-safe với request song song, không giới hạn kích thước | `AddressLookup.cs` |
| L5 | Mỗi lần đọc ZData đều gọi `ListCollectionNames` toàn DB | `MongoCommon` |
| L6 | Lỗi trả **501** thay vì 400/500; `ex.Message` lộ ra client | `DataController` |
| L7 | `PostGIS` kết nối lỗi lúc khởi động vẫn chạy tiếp, nhưng thiếu `Data/vn_communes.geojson` thì `TakeAddress` NRE | `Program`, `AddressLookup` |
| L8 | Nhiều class trong `Models.Others` và hằng số giao thức trong `Constants.cs` không được dùng (kế thừa từ service khác) | |
