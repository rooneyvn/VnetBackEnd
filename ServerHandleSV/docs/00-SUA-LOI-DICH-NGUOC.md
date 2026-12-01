# Những gì đã sửa để code dịch ngược build & chạy được

Ngày: 2026-12-01. Nguyên tắc: **không đổi logic nghiệp vụ**.

## 1. Lỗi biên dịch do ILSpy

| File | Lỗi | Sửa |
|---|---|---|
| `Properties/AssemblyInfo.cs` | `CS8335` – `[module: RefSafetyRules(11)]` là attribute compiler tự sinh, không được viết tay | Xoá dòng đó |
| `VNET_AT_Backend.Models.Vitrioto/VitriotoUser.cs` | `CS0117` – `base._002Ector();` (ILSpy in lời gọi `object..ctor()` khi constructor có local function `HasColumn` capture biến) | Xoá dòng đó (constructor `object` vốn được gọi tự động) |

## 2. File project `VNET_AT_Backend.csproj`

Trước: tham chiếu DLL rời qua `HintPath` tới `..\Release\ServerHandle\*.dll`, `TargetFramework` = `netcoreapp8.0`.
Vấn đề: thiếu các DLL phụ thuộc bắc cầu khi chạy (DnsClient, Snappier, ZstdSharp, SharpCompress cho Mongo; native
`librdkafka` cho Kafka; Swashbuckle mà `AssemblyInfo` có `ApplicationPart`; TimeZoneConverter…), và phụ thuộc vào thư mục Release.

Sau: dùng `PackageReference` **đúng version** lấy từ `..\Release\ServerHandle\VNET_AT_Backend.deps.json` của bản gốc:

| Package | Version |
|---|---|
| ClosedXML | 0.105.0 |
| Confluent.Kafka | 2.6.1 |
| MQTTnet | 4.3.7.1207 |
| Microsoft.AspNetCore.Mvc.NewtonsoftJson | 8.0.11 |
| MongoDB.Bson / MongoDB.Driver | 3.1.0 |
| MySqlConnector | 2.4.0 |
| Newtonsoft.Json | 13.0.3 |
| Npgsql | 8.0.6 |
| Swashbuckle.AspNetCore | 6.4.0 |
| TimeZoneConverter | 6.1.0 |

Ngoài ra: `TargetFramework` = `net8.0`, thêm `RootNamespace`, tắt cảnh báo `CS8632` (nullable annotation – nhiễu do ILSpy),
loại các thư mục log khỏi compile, copy `config.txt` ra thư mục output. Bản cũ của csproj: xem lịch sử bên dưới.

<details><summary>csproj cũ</summary>

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <AssemblyName>VNET_AT_Backend</AssemblyName>
    <GenerateAssemblyInfo>False</GenerateAssemblyInfo>
    <OutputType>Exe</OutputType>
    <TargetFramework>netcoreapp8.0</TargetFramework>
    <PlatformTarget>x64</PlatformTarget>
  </PropertyGroup>
  <PropertyGroup>
    <LangVersion>11.0</LangVersion>
    <AllowUnsafeBlocks>True</AllowUnsafeBlocks>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="MongoDB.Driver"><HintPath>..\Release\ServerHandle\MongoDB.Driver.dll</HintPath></Reference>
    <!-- … MySqlConnector, Npgsql, ClosedXML, Mvc.NewtonsoftJson, Newtonsoft.Json, SharpCompress,
         Confluent.Kafka, MongoDB.Bson, MQTTnet – cùng kiểu HintPath … -->
  </ItemGroup>
</Project>
```
</details>

## 3. Làm sạch cho dễ đọc (giữ nguyên hành vi)

| Chỗ | Trước | Sau |
|---|---|---|
| `JobSchedule.RunTask` | `switch (taskname.Length) { case 15: switch (taskname[11]) … }` (switch chuỗi bị compiler tối ưu) | `switch (taskname) { case "database-upsert": … }` + comment lịch từng task. Đã kiểm tra tự động: 40/40 task giữ đúng điều kiện thời gian. |
| `DeviceInfo.AlterStorageId` | switch theo độ dài + `goto IL_0163/IL_0196` | `switch (processor_model)` + hàm phụ `SetStorageIdIfChanged`, có comment ý nghĩa StorageId |

## 4. Kiểm tra đã làm

- `dotnet build` (Debug): **0 lỗi**.
- Chạy thử `bin/Debug/net8.0/VNET_AT_Backend.dll` với `config.txt` trỏ DB tới cổng không tồn tại: nạp đủ DLL, self-test parse gói
  TG102/EV04 không lỗi, đọc config OK, dừng đúng ở bước kiểm tra MySQL như thiết kế (`MYSQL_CONNECTION Connect Timeout expired` ⇒ exit).
- **Chưa** chạy với DB thật (để tránh migration `ALTER TABLE` lên DB của bạn ngoài ý muốn).

## 5. Còn lại (không ảnh hưởng build)

- 22 cảnh báo biên dịch (biến không dùng, `async` không `await`…) – để nguyên.
- `app.config` (dành cho .NET Framework) không được .NET 8 dùng – vô hại.

## 6. Sửa logic ghép frame TCP

Đây là thay đổi logic đầu tiên, làm theo yêu cầu sau khi đã có tài liệu.

| File | Lỗi cũ (có sẵn trong source gốc) | Sửa |
|---|---|---|
| `VNET_AT_Backend.Processors.VNETGPS.TG102/TG102TCPProcessor.cs` → `gatherPacket` | (a) Frame bị TCP chia qua 2 lần nhận ⇒ `Array.Copy` với chỉ số âm ⇒ ngắt kết nối. (b) Sau mỗi frame, `i` nhảy dư 6 byte ⇒ 2 frame dính liền trong 1 lần nhận thì frame sau mất header ⇒ ngắt kết nối. | Header 6 byte lưu riêng vào mảng `header`; thân frame copy từ `DataBuff[i]` vào `currentpacket[nextPos]`; `nextPos` đếm từ 0 tới `L+18`. Phần xử lý frame hoàn chỉnh (LOGIN, `handle`…) giữ nguyên. |
| `VNET_AT_Backend.Processors.Common/CommonTCPProcessor.cs` → `GatherPacket` | Copy tối đa 2048B vào buffer TG102 chỉ 1024B ⇒ `ArgumentException` ⇒ ngắt kết nối. | Thêm `ForwardInChunks`: chuyển dữ liệu theo từng khúc ≤ kích thước buffer con. |

Kiểm tra bằng harness riêng (không nằm trong project), dùng 3 frame mẫu GPS/SPEED/GENERAL lấy từ `Program.Main`, kết quả 10/10 pass:
- Mỗi frame trong 1 lần nhận: byte frame nhận được khớp đúng frame gửi (hành vi cũ giữ nguyên).
- 3 frame dính liền trong 1 lần nhận; chia đôi tại **mọi** vị trí (129 cách cắt); nhận từng byte một ⇒ đủ 3 frame, không ngắt kết nối.
- Byte đầu/thứ hai khác `0x24` ⇒ vẫn trả 1 (ngắt kết nối) như cũ.
- Cổng common: 1950 byte trong 1 lần nhận ⇒ 45 frame; cùng dữ liệu chia làm 2 lần nhận ⇒ 45 frame.
