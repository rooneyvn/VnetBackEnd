# image_driver_overlay

Script ghi thông tin tài xế lên ảnh camera rồi di chuyển sang folder mới.

Với mỗi ảnh trong folder nguồn: parse `device_imei` + thời điểm chụp từ đường dẫn → tra bản ghi ZData gần nhất → vẽ `driver_code` và `driver_name` lên ảnh (2 dòng, góc dưới bên phải) → ghi kèm vào EXIF → chuyển sang folder đích **kèm đổi tên file** → xóa ảnh gốc.

Ảnh đích được phục vụ bởi `scripts/flask_media_server.py`.

Logic tra ZData replicate từ `MongoDbCommon.GetLastestZdataByTimeStamp` (`DAO/MongoDbCommon.cs`), giữ nguyên cơ chế Device Data Mapping và fallback MongoDB backup.

---

## Cấu trúc đường dẫn ảnh

```
{SOURCE_DIR}/{device_imei}/{yy-MM-dd}/{prefix}_{yyMMdd-HHmmss}_..._....jpeg
```

trong đó `{SOURCE_DIR}` là một folder bất kỳ trong `SOURCE_DIRS`, hoặc một tầng
`picture` lồng bên trong nó (tối đa 2 tầng). Với `SOURCE_DIRS = ["a/b/c"]` script quét:

```
a/b/c/{device_imei}/...
a/b/c/picture/{device_imei}/...
a/b/c/picture/picture/{device_imei}/...
```

`device_imei` luôn tính theo tầng gần nhất chứa ảnh, nên ảnh ở cả 3 tầng đều ra cùng
cấu trúc đích `{device_imei}/{yy-MM-dd}/`. Tầng `picture` không bắt buộc phải tồn tại.

Ví dụ:
```
/home/vnetgps/picture/00320029B8/26-03-03/chn01_260303-200548_2_2_572653580.jpeg
                      └─ imei ──┘ └ ngày ┘        └── 20:05:48 gio VN ──┘
```

Một số device gửi ảnh vào thêm một cấp folder `picture`
(`{SOURCE_DIR}/picture/{device_imei}/{yy-MM-dd}/...`). Khi folder ở vị trí imei tên là
`picture`, script đi thêm một cấp vào trong để lấy imei; folder đích vẫn là
`{device_imei}/{yy-MM-dd}/` (bỏ cấp `picture`).

Timestamp trong tên file là **giờ địa phương UTC+7**. Khi tra ZData, script giữ nguyên
giờ hiển thị này và query field BSON Date `timestamp` trong MongoDB. Ví dụ thời gian
`2026-08-18 08:54:01` được query thành `2026-08-18T08:54:01+00:00`; cửa sổ bắt đầu
từ `2026-08-18T08:49:01+00:00`.

Folder đích giữ nguyên cấu trúc `{device_imei}/{yy-MM-dd}/` của folder nguồn, **tên file thì đổi**:

```
{channel}_{yyyyMMddHHmmss}_{latitude}_{longitude}_{speed}_{driver_name}_{driver_license}.jpg
```

Ví dụ:
```
/home/group5/picture-edited/0032004B5D/26-08-19/
    chn02_20260819230529_21.111109_106.171803_0_bui-xuan-truong_790183169390.jpg
     └ ch ┘└ giờ VN UTC+7 ┘└ EXIF GPS ảnh gốc ┘ └zdata┘ └── ZData driver ───┘
```

| Thành phần | Nguồn |
|-----------|-------|
| `channel` | Giữ nguyên channel của tên file gốc (`chn01`, `chn02`...) |
| `yyyyMMddHHmmss` | Thời điểm chụp trong tên file gốc, giờ VN (UTC+7) |
| `latitude`, `longitude` | EXIF GPS của **chính ảnh gốc**, làm tròn 6 chữ số thập phân |
| `speed` | `speed` của bản ghi ZData, làm tròn thành số nguyên |
| `driver_name` | `driver_info.Name` của ZData, bỏ dấu, khoảng trắng đổi thành `-` |
| `driver_license` | `driver_code` của ZData |

Giá trị nào thiếu (không tra được, rỗng, toạ độ bằng 0) thì ghi **`None`** — tên file luôn đủ 7 thành phần để phía đọc parse được bằng `split("_")`:

```
chn01_20260820035623_None_None_None_None_None.jpg
```

Mọi ảnh chuyển sang folder đích đều được đổi tên, kể cả ảnh không tra được thông tin tài xế.

---

## Cài đặt

Server yêu cầu **Python 3.6.8**. Các dependency trong `requirements.txt` đã được
pin ở phiên bản cuối phù hợp với runtime này.

```bash
cd VNET_SERVICE_APIS/scripts/image_driver_overlay
python3 -m venv venv
source venv/bin/activate
python -m pip install --no-cache-dir --force-reinstall -r requirements.txt
```

`mysql-connector-python==8.0.33` không chạy trên Python 3.6. Script dùng bản
`8.0.28`; đồng thời cài `dataclasses==0.8` vì Python 3.6 chưa tích hợp module này.

Kiểm tra đúng môi trường sau khi cài:

```bash
python --version
python -c "import mysql.connector, pymongo, PIL, piexif, dataclasses; import pkg_resources; print([(name, pkg_resources.get_distribution(name).version) for name in ['mysql-connector-python', 'pymongo', 'Pillow', 'piexif', 'dataclasses']])"
```

Script không sử dụng `.env`.

Máy chạy script cần có font TrueType tại `FONT_PATH`. Trên Debian/Ubuntu:

```bash
sudo apt-get install fonts-dejavu-core
```

Thiếu font không làm script dừng: nó tự dò các font TrueType hệ thống khác, cuối cùng mới dùng font mặc định của Pillow (chữ nhỏ, không có viền đen) và ghi log `WARNING`. Thấy warning này thì cài font để chữ hiển thị đúng cỡ.

---

## Cấu hình

Các giá trị vận hành được khai báo trực tiếp ở đầu `config.py`:

| Hằng số | Mô tả |
|---------|-------|
| `CONFIG_FILE_PATH` | File `config.txt` nằm cùng thư mục với `config.py` |
| `SOURCE_DIRS` | Danh sách folder ảnh nguồn (xem mục *Nhiều folder nguồn*) |
| `DEST_DIR` | Folder ảnh đích (không được trùng hoặc nằm trong bất kỳ folder nguồn nào) |
| `CORRUPT_DIR` | Folder cách ly ảnh hỏng, mặc định `DEST_DIR + "_corrupt"` (không được trùng hoặc nằm trong bất kỳ folder nguồn nào) |
| `SKIP_DIR` | Folder chứa ảnh bị bỏ qua, mặc định `DEST_DIR + "-skip"` (không được trùng hoặc nằm trong bất kỳ folder nguồn nào) — xem mục *Hành vi cần biết* |
| `FONT_PATH` | Font TrueType dùng để vẽ text (không mở được thì tự fallback, xem mục Cài đặt) |
| `JPEG_QUALITY` | Chất lượng JPEG khi lưu |
| `MIN_FILE_AGE_SECONDS` | Bỏ qua ảnh mới hơn N giây |

Credential không nằm trong code. Tạo `config.txt` ngay trong thư mục
`scripts/image_driver_overlay/`; `config.py` đọc trực tiếp ba key sau từ file này:

- `MYSQL_CONNECTION_STRING`
- `MONGODB_CONNECTION_STRING`
- `MONGODB_BACKUP_CONNECTION_STRING` — tùy chọn; để trống hoặc bỏ key nếu không dùng

```ini
MYSQL_CONNECTION_STRING=SERVER=<host>;PORT=<port>;DATABASE=<database>;UID=<user>;PASSWORD=<password>
MONGODB_CONNECTION_STRING=mongodb://<user>:<url-encoded-password>@<host>:<port>/vnet_data
MONGODB_BACKUP_CONNECTION_STRING=
```

Hai MongoDB URI phải chứa tên database ở cuối, ví dụ `/vnet_data`.
File `config.txt` đã khớp rule `*[Cc]onfig.txt` trong `.gitignore`, không commit file này.

---

## Nhiều folder nguồn

`SOURCE_DIRS` trong `config.py` là một list — khai báo bao nhiêu folder cũng được.
Mỗi lượt chạy quét lần lượt từng folder trong danh sách và gom toàn bộ ảnh về **cùng
một** `DEST_DIR`:

```python
SOURCE_DIRS = [
    "/data/media/vnet-images/group4/picture",
    "/data/media/vnet-images/group5/picture",
]
```

Ảnh của các group không đè lên nhau vì cấu trúc folder đích là
`{device_imei}/{yy-MM-dd}/` mà `device_imei` là duy nhất toàn hệ thống. Đường dẫn
tương đối của mỗi ảnh được tính theo đúng folder nguồn chứa nó, nên tên folder group
không xuất hiện trong folder đích.

Ràng buộc khi khai báo (vi phạm thì script thoát với mã `2` kèm log lý do):

- Mọi folder trong danh sách phải tồn tại.
- `DEST_DIR`, `CORRUPT_DIR` và `SKIP_DIR` không được trùng hoặc nằm trong **bất kỳ** folder nguồn nào.
- Các folder nguồn không được trùng hoặc lồng nhau — nếu không, ảnh trong folder con
  bị quét hai lần trong cùng một lượt.

Lúc khởi động script ghi log `quet N folder nguon: ...` để đối chiếu cấu hình thực tế.

---

## Kiểm tra trước khi chạy thật

**Bước bắt buộc.** `scripts/flask_vnet_serve.py` đang đọc EXIF GPS từ chính những ảnh này để trả lat/lon cho client. Phải xác nhận việc ghi text không làm mất GPS:

```bash
python3 verify_exif.py /home/group5/picture/00320029B8/26-03-03/mot-anh-co-gps.jpeg
```

Script in ra GPS trước/sau khi xử lý. Chỉ chạy `main.py` khi thấy `THANH CONG`.

Sau đó chạy thử không ghi gì:

```bash
python3 main.py --dry-run --verbose
```

---

## Chạy

```bash
python3 main.py
```

Mặc định script **chạy nền vô hạn**: xử lý một lượt toàn bộ ảnh trong folder nguồn,
rồi ngủ tới khi đủ `--interval` giây kể từ lúc lượt đó bắt đầu mới chạy lượt tiếp theo.
Vì các lượt chạy tuần tự trong cùng một tiến trình, lượt sau **luôn đợi lượt trước
xử lý xong** — không bao giờ có hai lượt chạy chồng nhau. Nếu một lượt xử lý lâu hơn
`--interval`, lượt tiếp theo được chạy ngay (không cộng dồn) và ghi log cảnh báo.

Tham số:

| Tham số | Mô tả |
|---------|-------|
| `--dry-run` | Chạy thử, không ghi file đích và không xóa file nguồn |
| `--verbose` | In log chi tiết từng ảnh |
| `--interval` | Số giây giữa các lượt chạy, mặc định `20` |
| `--once` | Chỉ chạy một lượt rồi thoát (dùng khi tự quản lý lịch chạy bằng crontab/systemd timer) |

Mỗi lượt ghi log `bat dau luot chay` khi bắt đầu và
`hoan thanh luot chay trong N.Ns — tong=... da_ghi_text=... chuyen_khong_text=... bo_qua=... cho_upload=... cach_ly=... loi=...`
khi kết thúc:
- `bo_qua`: số ảnh đã chuyển vào `SKIP_DIR` trong lượt đó.
- `cho_upload`: số ảnh vừa được ghi dưới 5 giây, giữ nguyên để lượt sau xử lý.
- `cach_ly`: số ảnh hỏng đã chuyển vào `CORRUPT_DIR`.
Trong lượt, cứ mỗi 1000 ảnh (`PROGRESS_LOG_EVERY` trong `main.py`) ghi thêm
`da xu ly N anh sau N.Ns — tong=... cach_ly=... loi=...` để theo dõi tiến độ các lượt lớn.

Mã thoát (áp dụng cho `--once`; ở chế độ chạy nền, tiến trình chỉ thoát khi nhận Ctrl+C):
`0` thành công · `2` lỗi cấu hình · `3` lỗi runtime.

---

## Chạy nền liên tục (khuyến nghị)

```bash
python3 main.py
```

Chạy dưới `systemd`, `supervisor`, hoặc `nohup ... &` để tiến trình tự khởi động lại
cùng máy. Ví dụ unit file `systemd`:

```ini
[Unit]
Description=image_driver_overlay

[Service]
WorkingDirectory=/path/to/image_driver_overlay
ExecStart=/path/to/image_driver_overlay/venv/bin/python main.py
Restart=on-failure

[Install]
WantedBy=multi-user.target
```

---

## Lập lịch bằng crontab (chế độ `--once`)

Nếu muốn tự quản lý lịch chạy bằng cron thay vì để script tự lặp, dùng `--once`:

```cron
*/1 * * * * cd /path/to/image_driver_overlay && ./venv/bin/python main.py --once >> /var/log/image_driver_overlay.log 2>&1
```

> `--once` không tự chống chạy chồng giữa các lần cron gọi riêng biệt — nếu cần chu
> kỳ ngắn hơn thời gian xử lý một lượt, dùng chế độ chạy nền mặc định (không có `--once`)
> thay vì cron.

---

## Client đọc thông tin tài xế từ ảnh

Thông tin được ghi vào EXIF `ImageDescription` dưới dạng JSON, nên client không cần query ZData nữa:

```python
from PIL import Image
from PIL.ExifTags import TAGS
import json

with Image.open(path) as image:
    exif = image._getexif() or {}
description = next(
    (v for k, v in exif.items() if TAGS.get(k) == "ImageDescription"), ""
)
driver = json.loads(description)   # {"driver_code": "...", "driver_name": "..."}
```

Tên tài xế được **bỏ dấu tiếng Việt** (trên ảnh, trong EXIF và trong tên file) vì font DejaVuSans không phủ đủ ký tự có dấu và EXIF `ImageDescription` theo chuẩn là ASCII.

Text tài xế được vẽ cách đáy ảnh khoảng 9% chiều cao (`BOTTOM_RESERVED_LINES` trong `image_editor.py`) để không đè lên dòng imei mà camera burn sẵn ở góc dưới bên phải.

---

## Hành vi cần biết

| Tình huống | Xử lý |
|-----------|-------|
| Không tìm thấy ZData | Ảnh vẫn được chuyển sang folder đích **nguyên bản** (không re-encode, giữ EXIF gốc), không ghi text, tên file có các trường thiếu là `None` |
| IMEI không có trong `tbl_devices` | Chuyển nguyên file sang `SKIP_DIR/{device_imei}/{yy-MM-dd}/`, ghi log cảnh báo, đếm vào `bo_qua` |
| Tên file không parse được timestamp | Chuyển nguyên file sang `SKIP_DIR/{device_imei}/...`, đếm vào `bo_qua` |
| Ảnh nằm ngay trong folder nguồn, không thuộc folder imei nào | Chuyển nguyên file sang `SKIP_DIR/unknown_imei/`, đếm vào `bo_qua`. Trùng tên với ảnh đã có thì thêm hậu tố `.1`, `.2`... — không đè |
| File không phải `.jpg`/`.jpeg` | Không xử lý, giữ nguyên ở folder nguồn |
| Ảnh vừa được ghi dưới 5 giây | Giữ nguyên, lượt sau xử lý (tránh đọc file camera đang upload dở), đếm vào `cho_upload` |
| Ảnh không đọc được (file rỗng, hỏng header, không phải JPEG) | Kiểm tra **trước khi query DB**; chuyển nguyên file, giữ tên gốc sang `CORRUPT_DIR/{device_imei}/{yy-MM-dd}/`, không log từng ảnh — chỉ đếm vào `cach_ly` trong log tổng kết lượt |
| JPEG bị cắt cụt (header đúng, thiếu dữ liệu cuối) | Xử lý như ảnh bình thường nhờ `ImageFile.LOAD_TRUNCATED_IMAGES = True`: phần thiếu tô xám, vẫn ghi text + đổi tên + chuyển sang folder đích; **không** ghi log riêng |
| Lỗi khi xử lý một ảnh | Chỉ ảnh đó bị bỏ qua, file nguồn **không bị xóa**, script chạy tiếp |
| Ảnh có Device Data Mapping | `driver_code` bị xóa rỗng — đúng theo `ZData.ChangeInfoByOtherDevice` bên C# |

Ảnh nguồn **chỉ bị xóa sau khi** file đích đã được ghi thành công.

Ảnh trong `SKIP_DIR` không được tự xử lý lại. Sau khi đã sửa nguyên nhân (thêm device vào
`tbl_devices`, hoặc chuyển ảnh `unknown_imei` vào đúng folder imei), chuyển ảnh về lại
folder nguồn để lượt sau xử lý.

---

## Cấu trúc module

| File | Vai trò |
|------|---------|
| `main.py` | Orchestration, CLI, thống kê |
| `config.py` | Chứa cấu hình vận hành, đọc & validate connection string từ `config.txt` |
| `image_scanner.py` | Quét folder, parse imei + channel + timestamp, lọc mtime |
| `device_repo.py` | Preload device + data mapping từ MySQL (chỉ 2 query cho cả lần chạy) |
| `zdata_repo.py` | Query ZData — replicate `GetLastestZdataByTimeStamp` |
| `image_editor.py` | Vẽ text 2 dòng + ghi EXIF, giữ nguyên EXIF gốc |
| `filename_builder.py` | Dựng tên file đích theo format mới |
| `exif_gps.py` | Đọc toạ độ GPS từ EXIF ảnh gốc |
| `text_utils.py` | Bỏ dấu tiếng Việt |
| `verify_exif.py` | Kiểm tra EXIF GPS không bị mất |
