# 06 — Hướng dẫn sửa code

## Bảng "muốn sửa X → vào đâu"

| Muốn sửa | File / vị trí |
|---|---|
| Thêm/bớt/đổi tên **cột** của một báo cáo | `Models.ReportModel/BCxxDataModel.cs` (property) **và** `Models/ReportTemplate.cs` (headers) — phải khớp thứ tự |
| Cách **tính** một cột (km, thời gian dừng, nhiên liệu…) | Constructor của `BCxxDataModel` |
| Cách **cắt đoạn** (khi nào bắt đầu/kết thúc một chuyến, một lần dừng…) | `ReportLogic.ProcessBCxx` |
| Tham số query của báo cáo | `DataController.BCxx` + chữ ký `ReportLogic.ProcessBCxx` |
| Tên báo cáo hiển thị | `ReportTemplate(...)` → `report_name` |
| Định dạng ngày/số trong bảng | `ReportDataModelAbstract.ConvertPropertiesToStringList` (ảnh hưởng **mọi** báo cáo) |
| Định dạng DateTime trong JSON thô | `VNET_REPORT_APIS/CustomDateTimeConverter.cs` |
| Cách hiển thị địa chỉ | `Connectors/AddressLookup.cs`, `Dao/PostgisCommon.cs`, `Connectors/CommuneLocator.cs` |
| Lọc điểm GPS nhiễu | `Utils/DeviceDataProcess.FilterAnomalousPoints`, `Constants.MAX_ACTUAL_SPEED` |
| Phát hiện nạp/xả nhiên liệu | `Utils/FuelUtils.cs` |
| Tính quá tốc độ | `Utils/ReportUtils.GetListDataOverSpeed`, `limit_speed` của loại xe trong MySQL |
| Trạm thu phí | `Utils/TollStationUtils.cs`, `ReportLogic.ProcessBC35/BC48` |
| Vào/ra vùng | `Utils/GeoLocationUtils.cs`, `ReportLogic.ProcessBC47` |
| Thiết bị nào user được thấy | `Models/VitriotoUser.GetDeviceIds`, `GetChildUser`, `Dao/MysqlCommon.GetListDeviceByUsername` |
| Thứ tự xe trong báo cáo | `VitriotoUser.sortDeviceByUsernameDeviceSort` (cột `device_sorts` của `tbl_users`) |
| Đọc dữ liệu thô / ngưỡng 3 tháng backup | `Dao/MongoCommon.GetZDataFromTo`, `GetZDataByDate` |
| Xác thực, thời hạn token, route public | `Middlewares/TokenVerifier.cs` |
| Ngưỡng log "request lớn" (30 ngày) | `Constants.DAY_THRES_FOR_CHECK_LARGE_REQUEST` |
| Version hiển thị ở `/ping` | `Constants.api_version`, `Constants.whatnews` |
| Cấu hình kết nối | `config.txt`, `Program.ReadConfig` |

## Checklist: thêm báo cáo mới `BCnn`

```mermaid
flowchart LR
    A[1. BCnnDataModel.cs] --> B[2. ReportLogic.ProcessBCnn]
    B --> C[3. ReportTemplate ctor]
    C --> D[4. DataController action]
    D --> E[5. Test + cập nhật docs/04]
```

1. **Model** — tạo `VNET_REPORT_APIS.Models.ReportModel/BCnnDataModel.cs`:
   ```csharp
   public class BCnnDataModel : ReportDataModelAbstract
   {
       public string license_plate { get; set; } = "";
       public DateTime start_time { get; set; }
       public double distance { get; set; }
       // ... đúng thứ tự cột muốn hiển thị

       public BCnnDataModel(DeviceInfo device, List<ZData> zdatas, List<VitriotoLocation> locations)
       {
           if (zdatas.Count < 2) { setValid(false); return; }
           license_plate = device.NumberPlate;
           // tính toán...
       }
   }
   ```
2. **Logic** — thêm `ReportLogic.ProcessBCnn(...)`, copy khung từ một báo cáo gần giống (xem [02 §3](02-luong-request.md#3-reportlogic--khung-chung-của-processbcxx)).
3. **Template** — thêm constructor `ReportTemplate(List<BCnnDataModel> inputData)` với `report_name` + `headers` (số phần tử = số property in ra).
4. **Controller** — copy một action có sẵn trong `DataController`, đổi `[Route("bcnn")]` và tham số. Giữ khuôn `try/catch → 501` và log request lớn cho đồng nhất.
5. Nếu cần cache theo ngày: thêm collection + unique index trong `MongoCommon.CreateMongoDBCollectionsIfNotExist`, các hàm `GetFromToByDevice` / `DeleteFromToForDevices` trong model, và (tuỳ chọn) thêm vào `JobSchedule.CalculateReportsFromTo`.
6. Cập nhật bảng trong [04-danh-muc-bao-cao.md](04-danh-muc-bao-cao.md).

## Checklist: sửa báo cáo đang có

- [ ] Đổi property trong model ⇒ đổi `headers` tương ứng (và `headers_mobile` / `summary_headers` nếu có).
- [ ] Model có override `ConvertPropertiesToStringList` không? Nếu có, sửa ở đó.
- [ ] Báo cáo có cache (BC01/03/25/26)? ⇒ sau deploy phải xoá cache cũ (`isDelete=true` hoặc xoá collection). Đổi tên/kiểu property có thể làm **deserialize lỗi** bản ghi cũ trong Mongo.
- [ ] Hàm tiện ích dùng chung (`FuelUtils`, `ReportUtils`, `AddressLookup`, `ConvertPropertiesToStringList`) ⇒ grep xem các báo cáo khác bị ảnh hưởng.
- [ ] Test với khoảng thời gian bao gồm **hôm nay** (có điểm từ `tbl_lastdata_topgps`) và **> 3 tháng trước** (đọc backup DB).
- [ ] Tăng `Constants.api_version`.

## Debug nhanh

| Triệu chứng | Kiểm tra |
|---|---|
| 401 | Token hết hạn (>24h), thiếu `Bearer`, hoặc phần cuối token không phải `access` |
| 501 + message | Xem console / exception; thường do `from`/`to` sai định dạng `yyyy-MM-dd HH:mm:ss` |
| Báo cáo rỗng | `license_plates` truyền biển số thay vì device id; collection `tbl_zdata_<ngày>` không tồn tại; điểm bị `FilterAnomalousPoints` loại |
| Số liệu ngày cũ không đổi sau khi sửa code | Đang đọc cache Mongo → gọi `isDelete=true` |
| Thiếu dữ liệu xe 5209872 | Hard-code bỏ dữ liệu trước 21/04/2026 trong `MongoCommon` |
| Request chậm | Xem `logs/large_requets.txt`; mỗi lần gọi `GetZData*` đều `ListCollectionNames` toàn DB |
