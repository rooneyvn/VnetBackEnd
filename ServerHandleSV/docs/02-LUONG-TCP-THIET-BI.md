# Luồng TCP – thiết bị kết nối socket trực tiếp

Khởi tạo trong `Program.StartTCPServer()`. Có 4 server, **cùng một khuôn mẫu** (copy-paste):

| Server | File | Cổng (mặc định) | Processor / buffer | `processor_model` |
|---|---|---|---|---|
| TG102 | `VNET_AT_Backend.Processors.VNETGPS.TG102/TG102ServerHandler.cs` | `TCP_TG102_PORT` 13579 | `TG102TCPProcessor` / 1024 B | `TG102_TCP` |
| EV04 | `VNET_AT_Backend.Processors.Concox7878.EV04/EV04ServerHandler.cs` | `TCP_EV04_PORT` 13580 | `EV04TCPProcessor` / 2048 B | `EV04_TCP` |
| Protrack | `VNET_AT_Backend.Processors.Concox7878.Protrack/ProtrackServerHandler.cs` | `TCP_PROTRACK_PORT` 13582 | `ProtrackTCPProcessor` / 2048 B | `PROTRACK_TCP` |
| Common | `VNET_AT_Backend.Processors.Common/TCPServerHandler.cs` | `TCP_COMMON_PORT` 12345 | `CommonTCPProcessor` / 2048 B → chuyển cho TG102 hoặc EV04 | `TG102_TCP_COMMON` / `EV04_TCP_COMMON` |
| C05 (vòng tay) | `VNET_AT_Backend.Processors.Aithings.C05/C05ServerHandler.cs` | `TCP_C05_PORT` | **Không được khởi động** trong `StartTCPServer` | `C05_BRACELET` |

---

## 1. Vòng đời một kết nối (giống nhau ở mọi server)

Mô hình: **APM bất đồng bộ** cũ (`BeginAccept`/`BeginReceive` + callback trên ThreadPool), không dùng async/await.

```mermaid
sequenceDiagram
    participant D as Thiết bị
    participant H as XxxServerHandler
    participant P as XxxTCPProcessor (1 / kết nối)
    participant S as TcpConnectionStats

    H->>H: ctor: Socket.Bind(0.0.0.0:port), Listen(2048), BeginAccept
    D->>H: TCP connect
    H->>H: OnClientConnect: EndAccept, TcpSocketOptions.ApplyKeepAlive
    H->>H: new DeviceClient(socket, clientID = Guid 12 ký tự)
    H->>S: Register(client, "TG102_TCP", disconnectAction)
    H->>P: new Processor(socket, client), lưu vào processorList
    H->>D: BeginReceive(P.DataBuff), rồi BeginAccept tiếp (nhận kết nối khác)
    loop mỗi lần có dữ liệu
        D->>H: bytes
        H->>H: OnDataReceived: n = EndReceive
        H->>S: RecordReceived(n)
        H->>P: gatherPacket(n)  (ghép frame, xử lý gói hoàn chỉnh)
        alt trả về 0
            H->>D: BeginReceive tiếp
        else trả về 1 / n == 0 / exception
            H->>H: clientDisconnect(reason)
        end
    end
    H->>S: Unregister(client, reason)
    H->>H: xoá khỏi socketList/processorList, socket.Close()
```

Lý do ngắt (`TcpDisconnectReasons`): `remote_closed` (n=0), `invalid_protocol` (gatherPacket trả 1),
`socket_error`, `processing_error` (exception), `idle_timeout` (bởi `TcpIdleConnectionReaper`), `server_shutdown`.

Theo dõi kết nối: `TcpConnectionStats` (đếm byte, IMEI, thời điểm nhận cuối) → xem qua `GET v1/system/status`.
`TcpIdleConnectionReaper.Run` (mỗi 5 phút) đóng kết nối im lặng quá `TCP_IDLE_TIMEOUT_SECONDS`.

**Gửi trả thiết bị:** `DeviceClient.reply(byte[])` (ghi thẳng ra socket).
Danh sách kết nối theo IMEI (để gửi lệnh): `TG102TCPProcessor.listTCPClient`, `EV04TCPProcessor.listTCPClient`.

---

## 2. TG102 (giao thức VNETGPS, frame `$$ … ##`)

### 2.1 Cấu trúc frame

```
Offset  Size  Nội dung
0       2     0x24 0x24  ("$$")
2       2     Loại gói – BIG-endian   (Constants.TCPPackageType)
4       2     Độ dài payload L – LITTLE-endian
6       6     Thời gian thiết bị, dạng hex đọc như chữ số: ddMMyy HHmmss  (vd 19 01 26 10 50 59)
…             payload
cuối    2     0x23 0x23 ("##")
Tổng độ dài frame = L + 18 byte
```

Ví dụ (trong `Program.Main`): `2424 9600 2000 190126105059 …` ⇒ loại `0x9600` = `SPEED_1`, L = 0x0020.

| `TCPPackageType` | Hex | Hàm áp vào `DeviceInfo` | Parser |
|---|---|---|---|
| LOGIN | 0x0000 | (chỉ gán IMEI cho kết nối) | `Models.Others/LoginModel` |
| GPS_1 / GPS_2 | 0x3300 / 0x33F0 | `ApplyTCPGPSPackage` + `CalculateGPSData` | `TCPGPSPackage` |
| GENERAL_1 / _2 | 0x3400 / 0x34F0 | `ApplyTCPGeneralPackage` | `TCPGeneralPackage` |
| GPS_GENERAL | 0x3700 | `ApplyTCPGPSGeneralPackage` + `CalculateGPSData` | `TCPGPSGeneralPackage` |
| OBD | 0x4000 | `new OBDProcessor(data, ref device)` | `Processors.VNETGPS/OBDProcessor` |
| SPEED_1 / _2 | 0x9600 / 0x96F0 | `ApplyTCPSpeedPackage` (tốc độ từng giây → ZSpeed) | `TCPSpeedPackage` |
| DRIVER_1 / _2 | 0x9700 / 0x97F0 | `ApplyTCPDriverPackage` (đăng nhập/xuất tài xế) | `TCPDriverPackage` |
| IMAGE_1 / _2 | 0x9800 / 0x98F0 | `ApplyTCPImagePackage` | `TCPImagePackage` |
| USER_1 / _2 | 0x9900 / 0x99F0 | `ApplyTCPUserPackage` (SIM, config, RS232…, xem `TCPUserDataType`) | `TCPUserPackage` |
| MEASURE_1 / _2 | 0x9A00 / 0x9AF0 | `ApplyTCPMeasurePackage` (cảm biến nhiên liệu, nhiệt…) | `TCPMeasurePackage` |
| ALERT | 0xFA00 | `ApplyTCPAlertPackage` | `TCPAlarmPackage` |

### 2.2 Ghép frame – `TG102TCPProcessor.gatherPacket`

`nextPos` = số byte của frame hiện tại đã nhận, giữ qua các lần nhận. 6 byte header lưu vào mảng `header`
(byte 0,1 phải là `0x24`, sai ⇒ return 1 ⇒ ngắt kết nối); đủ header thì tạo `currentpacket` dài `L+18`
và copy tiếp phần thân. Frame bị chia qua nhiều lần nhận hoặc nhiều frame dính liền trong 1 lần nhận đều được
xử lý đúng (sửa 2026-12-01 – bản gốc bị ngắt kết nối ở 2 trường hợp này). Khi đủ `L+18` byte:

```mermaid
flowchart TD
    A[Frame đủ] --> B{Loại gói có trong enum?}
    B -- không --> X[Log lỗi, bỏ qua]
    B -- có --> C{LOGIN?}
    C -- có --> D{IMEI có trong DataPool?}
    D -- không --> U[Đếm TCP_UNDEFINED, KHÔNG trả lời]
    D -- có --> E["client.reply(echo gói login)<br/>gán client.device_imei<br/>listTCPClient[imei] = client"]
    C -- không --> F[handle]
    F --> G[Tìm DeviceInfo theo client.device_imei<br/>oldState = device.Clone]
    G --> H[processor_model, UpdateTimeUTC, AlterStorageId]
    H --> I[timestamp gói theo TimeZone cấu hình thiết bị<br/>mặc định +420 phút]
    I --> J{"device.DateTime - ts > 300s?<br/>gói cũ"}
    J -- có --> K[HistoryTransfering = 1<br/>nếu là GPS/GPS_GENERAL/SPEED:<br/>TG102HistoryPool.Add]
    J -- không --> L["lock(device) ApplyAndDispatch"]
    L --> M["ValidPackage: ts trong (-180 ngày, +10 phút)"]
    M --> N[Apply theo loại gói]
    N --> O[CalculateDrivingData<br/>CheckResetSummary<br/>CheckAndPushPackageToDataPool]
```

Gói trước LOGIN: `client.device_imei` là null ⇒ exception khi tra `deviceImeiMaps` ⇒ bị log lỗi parse (không ngắt kết nối).

---

## 3. EV04 / Concox (frame `7878` / `7979`)

```
Ngắn: 78 78 | len(1B) | protocol(1B) | data… | serial(2B) | CRC-ITU(2B) | 0D 0A    (tổng = len + 5)
Dài : 79 79 | len(2B) | protocol(1B) | data… | serial(2B) | CRC-ITU(2B) | 0D 0A    (tổng = len + 6)
```

`EV04TCPProcessor.GatherPacket` ghép frame (byte rác trước header bị bỏ qua, không ngắt kết nối), rồi `ProcessPacket`:

| Protocol | Xử lý |
|---|---|
| `0x01` Login | IMEI = 8 byte BCD (bỏ số 0 đầu); **luôn** trả ACK (`BuildResponse` + CRC-ITU); lưu `listTCPClient` nếu IMEI có trong DB |
| `0x13` Heartbeat | Trả ACK, sau đó vẫn chuyển tiếp xuống `EV04MessageProcessor` |
| còn lại | Ghép chuỗi `"EV04,<imei>,<HEX>"` ⇒ `EV04MessageProcessor.ProcessPackage(..., "EV04_TCP")` |

`EV04MessageProcessor` (cũng dùng cho EV04 đi qua RabbitMQ) – mã gói = byte protocol dạng hex:

| Mã | Hàm |
|---|---|
| `13` | `ParseStatusPackage` (heartbeat: pin, GSM, ACC…) |
| `22` | `ParseLocationPackage` (+ `CalculateGPSData`) |
| `31` | `ParseLocationExtraPackage` (+ `CalculateGPSData`) |
| `26` | `ParseAlarmPackage` |
| `94` | `ParseUserPackage` |

Với `22/31/26`: nếu là gói lịch sử ⇒ `EV04HistoryPool`; nếu dính bug firmware (thời gian sai) ⇒ bỏ.

---

## 4. Protrack (Concox 7878 bản đầy đủ)

Code tách gọn hơn: `ProtrackFrameBuffer` (ghép frame) → `ProtrackFrame` → `ProtrackMessageProcessor`
→ các `*Parser` (trả về DTO `*Data`) → `ProtrackDeviceApplier` (áp DTO vào `DeviceInfo`). Trả lời thiết bị dùng
`ProtrackCommandBuilder` + `ProtrackCrc`.

| Protocol | Parser → Applier |
|---|---|
| `0x01` | Login |
| `0x13` | `ProtrackStatusParser.ParseHeartbeat` → `ApplyHeartbeat` |
| `0x31` (49) | GPS → `ApplyGpsPacket` |
| `0x32` (50) | Alarm → `ApplyAlarmPacket` |
| `0x50` (80) | LBS (trạm BTS) → `ApplyLbs` (có thể gọi Google Geolocation) |
| `0x33` (51) | WiFi → `ApplyWifi` |
| `0x94` (148) | Information transmission → `ApplyInfoTransmission` |
| `0x21` (33) | Phản hồi lệnh – chỉ log |

Khác TG102/EV04: `ProtrackFrameBuffer` tích luỹ byte qua nhiều lần nhận (tối đa 8192B), kiểm tra **CRC**
(sai ⇒ bỏ frame, không ngắt), và **gửi ACK cho mọi frame hợp lệ** (`SendAcknowledgement`) trước khi xử lý.
Gói cũ ⇒ `ProtrackHistoryPool`.

---

## 5. Cổng Common (tự nhận diện)

`CommonTCPProcessor.GatherPacket` xem **byte đầu tiên của lần nhận đầu tiên**:

- `0x78`/`0x79` ⇒ tạo `EV04TCPProcessor`, `processor_model = EV04_TCP_COMMON`
- `0x24` ⇒ tạo `TG102TCPProcessor`, `processor_model = TG102_TCP_COMMON`
- khác ⇒ log "Unknown protocol" và ngắt.

Sau đó mỗi lần nhận, `ForwardInChunks` copy dữ liệu từ buffer 2048B của common sang buffer của processor con
theo từng khúc vừa kích thước buffer con (TG102 chỉ 1024B), mỗi khúc gọi `gatherPacket(n, isDirect:false)`.
Thiết bị đi qua cổng common có `StorageId = 0` (Unbox), qua cổng riêng có `StorageId = 28`.

---

## 6. Sau khi áp gói: đi đâu?

`DeviceInfo.CheckAndPushPackageToDataPool(oldState, isHistory)`:

1. `CheckNeedToSaveZdata(old)` – có cần lưu 1 điểm lộ trình không:
   - KAFKA/AITHINGS/SMBOX: khi xe chạy, đổi tốc độ, đổi input/trạng thái, sang ngày mới, hoặc ≥ 300s từ lần lưu trước.
   - Nguồn khác: khi có gói GPS/SIM/OBD, hoặc các điều kiện trên.
2. `CheckNeedToUpsertDriverInfo(old)` – đổi tài xế?
3. Clone ⇒ `DataPool.PushDataToQueue` (realtime) hoặc `PushHistoryDataToQueue` (history).
   Gói có lat/lon = 0 bị bỏ. Cùng `(deviceId, TimestampUTC)` thì gộp `PackageTypes`.
4. `PackageTypes.Clear()`.

Việc ghi DB tiếp theo xem [04-JOB-NEN-VA-DATABASE.md](04-JOB-NEN-VA-DATABASE.md).

---

## 7. Debug một thiết bị TCP

1. Bật log chi tiết: `GET v1/data/device/set-debug-mode?imei=<IMEI>&debug=1`
2. Xem gói thô: `device-packages/<processor_model>/<yyyyMMdd>/<IMEI>.txt` (hoặc `GET v1/data/device-packages?imei=…&date=yyyy-MM-dd`)
3. Xem kết nối: `GET v1/system/status` (số kết nối, theo processor, idle, lý do ngắt…)
4. Exception socket: `txt/exLog.txt`; lỗi chung: `logs/yyyy-MM-dd_log.txt`
5. Test thủ công gửi frame hex:

```powershell
$c = New-Object Net.Sockets.TcpClient("127.0.0.1", 13579); $s = $c.GetStream()
$hex = "24240000...2323"   # frame LOGIN rồi tới frame dữ liệu
$b = [Convert]::FromHexString($hex); $s.Write($b, 0, $b.Length); Start-Sleep 1; $c.Close()
```
