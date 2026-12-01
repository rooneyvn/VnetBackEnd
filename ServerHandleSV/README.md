# ServerHandleSV – VNET_AT_Backend (.NET 8)

Server nhận dữ liệu GPS (socket TCP từ thiết bị + HTTP từ Kafka/Rabbit/Aithings/Smbox), xử lý trạng thái xe trong RAM
và ghi xuống MongoDB / MySQL. Code được dịch ngược từ `VNET_AT_Backend.dll` bằng ILSpy.

```powershell
dotnet build
dotnet run      # cần config.txt trong thư mục làm việc, MySQL bắt buộc kết nối được
```

## Tài liệu (`docs/`)

| File | Nội dung |
|---|---|
| [00-SUA-LOI-DICH-NGUOC.md](docs/00-SUA-LOI-DICH-NGUOC.md) | Đã sửa gì để build/chạy được |
| [01-TONG-QUAN-KIEN-TRUC.md](docs/01-TONG-QUAN-KIEN-TRUC.md) | **Đọc trước** – kiến trúc, khởi động, cấu hình, bản đồ thư mục |
| [02-LUONG-TCP-THIET-BI.md](docs/02-LUONG-TCP-THIET-BI.md) | Socket TCP: TG102, EV04, Protrack, cổng common; định dạng frame |
| [03-API-HTTP.md](docs/03-API-HTTP.md) | Danh sách API, luồng xử lý gói qua HTTP |
| [04-JOB-NEN-VA-DATABASE.md](docs/04-JOB-NEN-VA-DATABASE.md) | Job nền, hàng đợi, history pool, bảng DB |
| [05-HUONG-DAN-SUA-CODE.md](docs/05-HUONG-DAN-SUA-CODE.md) | Muốn sửa X vào đâu, thêm giao thức mới |
| [06-VAN-DE-DA-BIET.md](docs/06-VAN-DE-DA-BIET.md) | Lỗi tiềm ẩn / rủi ro phát hiện được (chưa sửa) |

Sơ đồ viết bằng Mermaid – xem được trên GitHub/GitLab hoặc VS Code (extension "Markdown Preview Mermaid Support").
