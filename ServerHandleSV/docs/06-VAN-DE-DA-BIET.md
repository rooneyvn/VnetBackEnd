# Các vấn đề / rủi ro phát hiện khi đọc code (CHƯA sửa)

Theo yêu cầu "chưa sửa logic", các điểm dưới đây chỉ được ghi lại. Mức độ: 🔴 nên xử lý sớm, 🟠 cần lưu ý, 🟢 nhỏ.

| # | Mức | Vị trí | Vấn đề | Hậu quả |
|---|---|---|---|---|
| 1 | ✅ ĐÃ SỬA 2026-12-01 | `TG102TCPProcessor.gatherPacket` | (a) Frame bị TCP chia làm 2 lần nhận ⇒ `Array.Copy(DataBuff, i - 6, …)` chỉ số âm ⇒ exception ⇒ ngắt kết nối. (b) Sau mỗi frame `i` bị nhảy dư 6 byte ⇒ 2 frame dính liền trong 1 lần nhận thì frame sau mất header ⇒ trả 1 ⇒ ngắt kết nối. Lỗi có sẵn trong source gốc `VNET_AT_Backend-master`. | Đã viết lại phần ghép frame: header lưu riêng, copy theo đúng vị trí. Xem [00](00-SUA-LOI-DICH-NGUOC.md#6-sửa-logic-ghép-frame-tcp). |
| 2 | ✅ ĐÃ SỬA 2026-12-01 | `CommonTCPProcessor.GatherPacket` | Copy buffer 2048B của cổng common sang `TG102TCPProcessor.DataBuff` chỉ 1024B ⇒ lần nhận > 1024 byte gây `ArgumentException` ⇒ ngắt kết nối. | Đã sửa: chuyển dữ liệu theo từng khúc vừa buffer con (`ForwardInChunks`). |
| 3 | 🔴 | `SEHO_RENEW_BACKEND.Middlewares/TokenVerifier.cs` | Middleware không kiểm tra gì; CORS mở mọi origin. | Ai truy cập được cổng API đều có thể đẩy dữ liệu giả (`v1/handle/*`), đổi forward/C08, đọc toàn bộ vị trí xe. |
| 4 | 🔴 | `JobSchedule.UpdateDatabaseFrombackupFile` | DROP + import bảng từ `DB_UPDATE_PATH` mỗi giờ. | Cấu hình nhầm đường dẫn ⇒ mất dữ liệu MySQL. |
| 5 | 🟠 | `JobSchedule.DatabaseUpsert` | Là `async void`, chạy bằng `Task.Run((Action)…)` ⇒ Task kết thúc ngay ở `await` đầu tiên, scheduler nghĩ đã xong ⇒ 2s sau có thể chạy lần nữa trong khi lần trước còn ghi Mongo. Exception sau `await` không có ai bắt (tuy hầu hết đã nằm trong try/catch). | Ghi chồng/đua khi Mongo chậm; khó theo dõi lỗi. |
| 6 | 🟠 | `Program.StartTCPServer` | `TCP_C05_PORT` được đọc và in "LISTEN" nhưng `C05ServerHandler` không được tạo. `TCP_PORT` đọc nhưng không dùng. Log in cổng TCP kèm `HOST` nhưng TCP luôn bind `0.0.0.0`. | Log gây hiểu nhầm. |
| 7 | 🟠 | `JobSchedule.Init` | `tct-connect`, `trackingvn-connect` không được đăng ký ⇒ kéo dữ liệu TCT/Trackingvn không chạy. | Có thể là cố ý tắt – cần xác nhận. |
| 8 | 🟠 | `Program.CheckAllConnection` | MongoDB luôn báo "SUCCESSFULLY" vì driver kết nối lười; MySQL lỗi ⇒ `Environment.Exit(0)` (exit code 0 = "thành công"). | Supervisor (systemd/docker) có thể không restart; lỗi Mongo chỉ lộ ra lúc ghi. |
| 9 | 🟠 | `Logger.exLog` | Ghi vào `txt/exLog.txt` nhưng thư mục `txt` không được tạo; lỗi bị nuốt. | Mất log exception nếu thiếu thư mục. |
| 10 | 🟠 | Toàn bộ | Giờ GMT+7 hard-code (`AddHours(7)`), lịch job dùng `DateTime.Now` của máy. | Server đặt timezone khác ⇒ job theo giờ (03:00, phút 15) lệch. |
| 11 | 🟢 | `TG102ServerHandler.Stop` | Duyệt `processorList` không lock, và gọi `Console.ReadLine()` (chặn). | Chỉ ảnh hưởng khi gọi Stop (hiện không có chỗ gọi). |
| 12 | 🟢 | `TG102TCPProcessor.handle` | Gói non-LOGIN đến trước LOGIN ⇒ `client.device_imei` là null ⇒ `ArgumentNullException` khi tra `deviceImeiMaps`, chỉ log lỗi parse. | Log rác. |
| 13 | 🟢 | `Program.Main` | Đầu hàm tự parse vài gói hex mẫu (self-test) trên 1 `DeviceInfo` tạm. | Vô hại, có thể dùng làm test nhanh. |
| 14 | 🟢 | `Program` | Nhiều hàm migrate thủ công (`ProcessMergeDB0x`, `InsertOtherDB`, `CopyDeviceDataFromTo`, `TakeDataFromTopgps…`) không được gọi. | Code chết – có thể dọn. |
| 15 | 🟢 | `HandleForwardState`, `C08 toggle` | Cấu hình chỉ trong RAM. | Restart là mất cấu hình forward/toggle. |

## Gợi ý thứ tự xử lý khi bắt đầu sửa logic
1. `git init` + commit mốc.
2. ~~Sửa #1 và #2 (ghép frame TCP)~~ – đã xong.
3. Thêm xác thực tối thiểu cho API (#3) hoặc chặn bằng firewall.
4. Đổi `DatabaseUpsert` thành `Task` và chờ kết quả (#5).
