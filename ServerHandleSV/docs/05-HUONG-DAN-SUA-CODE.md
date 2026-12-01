# Hướng dẫn sửa code – "muốn sửa X thì vào đâu"

## 1. Tra nhanh

| Muốn sửa… | Vào file / hàm |
|---|---|
| Cổng, chuỗi kết nối, bật tắt tính năng | `config.txt` + `VNET_AT_Backend/Program.cs` → `ReadConfig` |
| Ngưỡng nghiệp vụ (gói lịch sử, 4h lái xe, tốc độ tối đa, bán kính dừng…) | `VNET_AT_Backend/Constants.cs` |
| Cách đọc 1 loại gói TG102 | `VNET_AT_Backend.Processors.VNETGPS.TG102/TCPxxxPackage.cs` và `DeviceInfo.ApplyTCPxxxPackage` |
| Ghép frame TCP TG102 | `TG102TCPProcessor.gatherPacket` |
| Gói EV04 | `EV04TCPProcessor` (frame, login, ACK) + `EV04MessageProcessor.ParseXxxPackage` |
| Gói Protrack | `ProtrackXxxParser` (đọc byte) + `ProtrackDeviceApplier` (áp vào DeviceInfo) |
| Gói Kafka / Aithings / Smbox | `KafkaProcessor`, `AithingsProcessor`, `SmboxProcessor` + `DeviceInfo.ApplyKafka…/ApplyAithings…` |
| Tính quãng đường, chạy/dừng | `DeviceInfo.CalculateGPSData` |
| Thời gian lái xe liên tục / trong ngày / tuần, 4h | `DeviceInfo.CalculateDrivingData`, `DrivingTimeOver4hCheck` |
| Quá tốc độ | `DeviceInfo.SpeedViolationCheck` |
| Reset thống kê qua ngày | `DeviceInfo.CheckResetSummary` |
| Khi nào lưu 1 điểm lộ trình (ZData) | `DeviceInfo.CheckNeedToSaveZdata` |
| Các field lưu trong ZData | `VNET_AT_Backend.Models.Common/ZData.cs` (ctor từ `DeviceInfo`) |
| Cột ghi vào `tbl_lastdata_topgps` | `DeviceInfo.BuildSQLLastDataValues` **và** câu `INSERT … ON DUPLICATE KEY` trong `JobSchedule.DatabaseUpsertLastData` (phải sửa cả hai, đúng thứ tự cột) |
| Phục hồi trạng thái khi khởi động | `DataPool.LoadDeviceFromDB` |
| Lịch chạy job | `JobSchedule.Init` (đăng ký) + `JobSchedule.RunTask` (điều kiện giờ) |
| Xác định mất GPRS | `JobSchedule.CheckAndUpdateDeviceState` |
| Nguồn ưu tiên Kafka vs Smbox | `DeviceInfo.AlterStorageId`, `DeviceInfo.IsSourceWinning` |
| Dữ liệu gửi C08 | `VNET_AT_Backend.TransferModule.C08/C08TransferService.cs` |
| Log | `VNET_AT_Backend/Logger.cs` |
| Thêm API | thêm action vào controller trong `VNET_AT_Backend.Controllers/` (route dạng attribute) |

## 2. Quy tắc khi sửa xử lý gói (rất quan trọng)

Mọi processor phải giữ đúng trình tự sau, nếu không thống kê sẽ sai:

```csharp
DeviceInfo device = DataPool.listDevices[deviceId];
lock (device)                                  // processor chạy song song trên nhiều thread
{
    DeviceInfo old = device.Clone();           // 1. chụp trạng thái cũ TRƯỚC khi sửa
    device.processor_model = "XXX";            // 2. đánh dấu nguồn
    device.UpdateTimeUTC = now;                //    (dùng để phát hiện LOST_GPRS)
    device.AlterStorageId(gmt7Now);
    device.ValidateDeviceStateBeforeApplyPackage(gmt7Now);
    // 3. nếu gói cũ ⇒ đưa vào <X>HistoryPool rồi return
    // 4. set thời gian gói (DateTime, TimestampUTC, Date, Time …)
    device.ApplyXxx(...);                      // 5. áp dữ liệu, thêm PackageTypes tương ứng
    device.CalculateGPSData(old);              // 6. chỉ khi có toạ độ hợp lệ
    device.CalculateDrivingData(old);
    device.CheckResetSummary(old);
    device.CheckAndPushPackageToDataPool(old, isHistoryPackage: false); // 7. đẩy vào hàng đợi
}
```

- **Không** ghi DB trực tiếp trong processor – đẩy vào hàng đợi, để `JobSchedule` ghi theo batch.
- Muốn có ZSpeed thì thêm `Constants.PackageType.Speed` vào `PackageTypes`; muốn lưu ZData chắc chắn thì thêm `GPS`.
- Muốn cập nhật `tbl_lastdata_topgps` thì set `device.need_to_update = true`.

## 3. Thêm một giao thức thiết bị TCP mới

1. Copy `Processors.Concox7878.Protrack/` (mẫu sạch nhất: FrameBuffer → Parser → Applier) sang thư mục mới.
2. Viết `XxxServerHandler` (copy `ProtrackServerHandler`) – đổi tên `processor_model`, đăng ký `TcpConnectionStats.Register(client, "XXX_TCP", …)`.
3. Thêm `TCP_XXX_PORT` vào `Program` (property + `ReadConfig` + `StartTCPServer`).
4. Nếu gói có thể đến trễ: tạo `XxxHistoryPool` + `ProcessXxxHistoryPool` + đăng ký 2 task `process-/cleanup-xxx-history` trong `JobSchedule.Init` và `RunTask`.
5. Nếu muốn ghi vào storage riêng: thêm case trong `DeviceInfo.AlterStorageId`.
6. Nếu muốn gửi C08: thêm vào `C08TransferService.IsProcessorAllowed`.
7. Nếu muốn cổng common nhận diện được: thêm case byte đầu trong `CommonTCPProcessor.GatherPacket`.

## 4. Lưu ý về code dịch ngược

Code từ ILSpy đúng về logic nhưng có vài dạng "xấu", đọc quen sẽ dễ:

| Dạng | Thực chất |
|---|---|
| `switch (text.Length) { case 5: switch (text[0]) …` | `switch` trên chuỗi do compiler tối ưu. Đã viết lại ở `JobSchedule.RunTask` và `DeviceInfo.AlterStorageId`; các chỗ khác (vd `KafkaProcessor.ProcessPackage`) đọc như `switch (topic) { case "sub_gps": … }` |
| `goto IL_0224;` / `end_IL_002d:;` | `if/else` hoặc `continue` bị trình dịch ngược làm phẳng |
| `string data2 = data;` đầu hàm | Biến được capture bởi lambda / local function |
| `dynamic val = item.imei == null; if (val || …)` | `if (item.imei == null || …)` |
| `(IMongoCollection<T>)(cond ? ((object)a) : ((object)b))` | `cond ? a : b` |
| Tên biến `ex2`, `e4`, `sw3`… | Tên gốc đã mất |

Khi dọn dẹp những chỗ này, hãy **build + chạy thử với gói mẫu** (trong `Program.Main` có sẵn vài chuỗi hex) để chắc không đổi hành vi.

## 5. Quy trình build / chạy / triển khai

```powershell
dotnet build                                   # kiểm tra lỗi
dotnet run                                     # chạy với config.txt trong thư mục project
dotnet publish -c Release -r linux-x64 --self-contained false -o publish   # bản cho server Linux
```

Khi triển khai: copy cả `config.txt`, tạo sẵn thư mục `txt/`. Bản Release gốc nằm ở `..\Release\ServerHandle\`
(có `appsettings.json`, `librdkafka.so`…) – có thể so sánh để đối chiếu.

Project chưa có git. Nên `git init` và commit ngay trạng thái hiện tại làm mốc trước khi sửa logic.
