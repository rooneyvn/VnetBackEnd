# 04 — Danh mục báo cáo

Quy ước chung cho mọi báo cáo:
- Route: `GET /v1/data/<endpoint>`; header `Authorization: Bearer <token>`.
- `from`, `to`: chuỗi `yyyy-MM-dd HH:mm:ss` (giờ VN), khoảng `[from, to)`.
- `license_plates`: **danh sách device id** cách nhau dấu phẩy (không phải biển số). Rỗng = tất cả thiết bị của user.
- Code của báo cáo `BCxx` nằm ở: `DataController.BCxx` → `ReportLogic.ProcessBCxx` → `Models.ReportModel/BCxxDataModel.cs` → `ReportTemplate(List<BCxxDataModel>)`.

Ký hiệu nguồn: **Z** = `tbl_zdata_*` · **ZS** = `tbl_zspeed_*` · **ZD** = `tbl_zdrivers` · **S** = sensor (MySQL) · **L** = địa điểm khách (MySQL) · **A** = tra địa chỉ PostGIS/GeoJSON · **C** = có cache Mongo.

## Báo cáo hoạt động / hành trình

| Endpoint | Tên báo cáo | Tham số riêng | Nguồn | Ghi chú xử lý |
|---|---|---|---|---|
| `bc01` | Tổng hợp theo ngày | `isDelete` | Z(ngày), L, **C** | 1 dòng / xe / ngày. `isDelete=true` xoá cache rồi tính lại |
| `bc02` | Chi tiết hoạt động | `minute_threshold` | Z, S(fuel), L | Cắt đoạn khi dừng liên tục > `minute_threshold` phút hoặc sang ngày mới |
| `bc03` | Tuần/tháng | `isDelete` | Z(ngày), S(fuel), L, **C** | Kết quả dạng `ngày → biển số → dòng`; có `summary` |
| `bc04` | Hành trình | `license_plate` (1 xe) | Z, L | |
| `bc05` | Vi phạm tốc độ | | Z, L | |
| `bc06` | Dừng đỗ | `stop_minute`, `stop_engine_minute`, `stop_air_minute` | Z, S(fuel), L | |
| `bc07` | Đếm số chuyến | `start_address`, `end_address`, `min_distance`, `max_distance` | Z, S(fuel), L | |
| `bc08` | Động cơ | `min_minute`, `engine_status` | Z, L | Template nhận thêm `engine_status` |
| `bc09` | Trạng thái động cơ | | Z | |
| `bc10` | Trạng thái khoá điện | | Z | |
| `bc11` | Trạng thái điều hoà | | Z, L | |
| `bc13` | Nâng hạ ben – cẩu | `status` | Z, L | Xem `CRANE_STATUS_NAME.cs` |
| `bc14` | Hành trình xe chạy | `license_plate` | Z, L, A | |
| `bc15` | Tốc độ của xe | `license_plate` | **ZS**, L, A | Dữ liệu tốc độ từng giây |
| `bc18` | Dừng đỗ (QCVN) | | Z, L | |
| `bc29` | Hành trình phương tiện | `time_stop` | Z (theo ngày), L | |
| `bc39` | Tình trạng hoạt động | | Z, L | Có thêm `ProcessBC39Summary` |
| `bc47` | Ra vào địa điểm | `location_ids`, `location_type_ids` | Z, MySQL `GetGeoLocations` | `GeoLocationUtils.isInCircle/isInPolygon` |

## Báo cáo QCVN / lái xe / vi phạm

| Endpoint | Tên báo cáo | Tham số riêng | Nguồn |
|---|---|---|---|
| `bc12` | Đăng nhập – đăng xuất lái xe | `status`, `driver_codes` | **ZD** |
| `bc16` | Quá tốc độ giới hạn | | Z, L, `ReportUtils.GetListDataOverSpeed` |
| `bc17` | Thời gian lái xe liên tục | `isOver4h` | Z, L |
| `bc19` | Tổng hợp theo xe | | Z, `GetListDataOverSpeed` |
| `bc20` | Tổng hợp theo lái xe | `driver_code` | Z (lọc theo lái xe) |
| `bc21` | Thời gian lái xe trong ngày | `isOver10h`, `driver_codes` | Z (lọc lái xe), L |
| `bc22` | Thời gian lái xe trong tuần | `isOver48h`, `driver_codes` | Z (lọc lái xe), L |
| `bc36` | Chi tiết vi phạm tốc độ | `business_units`, `manage_departments` | Z, L |
| `bc37` | Vi phạm tốc độ theo đơn vị vận tải | `business_units`, `manage_departments` | Z |
| `bc38` | Vi phạm lái xe liên tục (4h) | `business_units`, `manage_departments` | Z, L |
| `bc40` | Vi phạm lái xe liên tục (10h) | `business_units`, `manage_departments` | Z, L |
| `bc41` | Tổng hợp vi phạm theo đơn vị vận tải | `business_units`, `manage_departments` | Z (theo ngày) |
| `bc42` | Vi phạm truyền dữ liệu theo ĐVVT | `business_units` | Z (theo ngày) |
| `bc43` | Chi tiết lái xe liên tục | `time_driving`, `drivers` | Z (theo ngày), L |
| `bc44` | Chi tiết lái xe trong ngày | `time_driving`, `report_type`, `drivers` | Z (lọc lái xe), L |
| `bc45` | Chi tiết lái xe trong tuần | `time_driving`, `report_type`, `drivers` | Z (lọc lái xe), L |

`report_type` dùng enum `REPORT_TYPE` (`DRIVER`, `DRIVER_VEHICLE`); `time_driving` xem `TIME_DRIVING_TYPE.cs`.

## Báo cáo nhiên liệu / cảm biến

| Endpoint | Tên báo cáo | Tham số riêng | Nguồn | Trả về |
|---|---|---|---|---|
| `bc24/devices` | DS xe có cảm biến nhiên liệu | `license_plate` | S | object thô |
| `bc24/fuel-history` | Nhật ký thay đổi nhiên liệu | `license_plate`, `pageIndex`, `pageSize`, `sensorId` | Z, S, L | object thô (`BC24FuelHistoryModel`) |
| `bc24/data-chart` | Dữ liệu biểu đồ nhiên liệu | | Z, S | object thô |
| `bc25` | Nạp xả | `isDelete` | Z, S(fuel), L, **C** | ReportTemplate |
| `bc26` | Tổng nhiên liệu theo ngày | `isDelete` | Z(ngày), S(fuel), L, **C** | ReportTemplate |
| `bc27/devices` | DS xe có cảm biến nhiệt độ | `license_plate` | S | object thô |
| `bc27` | Dữ liệu nhiệt độ | `license_plate` | Z, S | object thô |
| `bc28` | Nhiệt độ | | Z, S(temperature), L | ReportTemplate (mỗi sensor 2 cột) |
| `bc34` | Cấu hình ngoại vi | chỉ `username` | S | ReportTemplate |

Logic nhiên liệu dùng chung ở `Utils/FuelUtils.cs`:
- `ProcessNullValueFuel(zdatas, sensor, from, to)` — nội suy / lấp giá trị nhiên liệu bị null.
- `ProcessFuelChangeData(zdatas, sensor, locations)` — phát hiện sự kiện **nạp / xả** → `List<FuelChangeData>`.

Sửa ngưỡng phát hiện nạp/xả → sửa `FuelUtils.cs` (ảnh hưởng BC03, BC24, BC25 và job).

## Trạm thu phí

| Endpoint | Tên | Nguồn |
|---|---|---|
| `bc35` | Trạm thu phí | Z, `GetAllTollStation`, `GetPriceOfTollStationByStationId`, `TollStationUtils` (bearing, cùng/ngược chiều, nằm trong vùng trạm) |
| `bc48` | Qua trạm thu phí | Z, L; tham số `status` |

## Endpoint phụ trợ

| Endpoint | Trả về | Nguồn |
|---|---|---|
| `devices?username=` | `List<DeviceInfo>` | MySQL |
| `drivers?username=` | `List<VitriotoDriver>` | MySQL |
| `sensors-temperature?username=&license_plates=` | sensor nhiệt độ | MySQL |
| `sensors-fuel?username=&license_plates=` | sensor nhiên liệu | MySQL |
| `business-unit?username=` | `HashSet<string>` | MySQL |
| `manage-department?username=` | `HashSet<string>` | MySQL |
| `zdata-export?license_plate=&from=&to=` | File CSV dữ liệu thô — **không cần token** | Z, `ReportUtils.GenerateDeviceDataAsCSV` |

## Có model/template nhưng chưa có endpoint

`BC23DataModel` (Báo cáo hình ảnh) và `BC46DataModel` (Cảnh báo lỗi camera) có constructor `ReportTemplate` nhưng **không có** action trong `DataController` và không có `ProcessBC23/46`. BC30–BC33 không tồn tại.
