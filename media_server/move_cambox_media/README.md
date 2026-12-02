# move_cambox_media — Tài liệu flow

Service chạy liên tục, sắp xếp ảnh Cambox (QCVN) do thiết bị đẩy lên qua FTP vào thư mục theo ngày, chuyển ảnh cũ sang ổ thứ 2 và xóa ảnh quá hạn.

Toàn bộ code nằm trong một file: [move_cambox_media.py](move_cambox_media.py).

---

## 1. Tổng quan

```mermaid
flowchart LR
    DEV[Thiết bị Cambox] -- FTP upload --> SRC["/data/media/qcvn-images/{imei}/*.jpg"]
    SRC -- "Luồng chính (mỗi 10s)<br/>sắp xếp theo ngày chụp" --> DST["/data/media/images/{imei}/{yy-mm-dd}/"]
    DST -- "Luồng archiver (mỗi 1h)<br/>thư mục ngày &gt; 15 ngày" --> ARC["/data/media1/images/{imei}/{yy-mm-dd}/"]
    DST -. "&gt; 30 ngày: xóa" .-> X((rm))
    ARC -. "&gt; 30 ngày: xóa" .-> X
    MS[Media server] -- đọc --> DST
    MS -- đọc --> ARC
```

Có **2 luồng** chạy song song trong cùng process:

| Luồng | Hàm vào | Chu kỳ | Việc làm |
|---|---|---|---|
| Main thread | `main()` → `scan()` | `SCAN_INTERVAL_SECONDS` = 10s | Chuyển ảnh mới từ thư mục FTP vào `{dest}/{imei}/{yy-mm-dd}/` |
| Thread `archiver` (daemon) | `archive_loop()` → `run_archive()` | `ARCHIVE_INTERVAL_SECONDS` = 3600s | Xóa thư mục ngày quá hạn trên cả 2 ổ, chuyển thư mục ngày cũ sang ổ 2 |

Hai luồng không dùng chung biến; chỉ cùng thao tác trên `DEST_ROOT_DIR` nhưng ở các thư mục ngày khác nhau (mới vs cũ), nên không có lock.

---

## 2. Cấu trúc thư mục

```
/data/media/qcvn-images/          ← ROOT_DIR (--source-dir), FTP ghi vào đây
└── 862345067890123/              ← {imei}
    ├── chn02_20260819230529_21.111109_106.171803_....jpg   (format mới)
    └── 202301231200.jpg                                     (format cũ)

/data/media/images/               ← DEST_ROOT_DIR (--dest-dir), ổ chính, ~20 ngày
└── 862345067890123/
    └── 26-08-19/                 ← DATE_FOLDER_FORMAT = %y-%m-%d (ngày chụp lấy từ tên file)
        └── chn02_20260819230529_....jpg

/data/media1/images/              ← ARCHIVE_ROOT_DIR (--archive-dir), ổ 2 — PHẢI tạo sẵn & mount
└── 862345067890123/
    └── 26-08-01/
```

Ngày của thư mục lấy từ **timestamp trong tên file**, không phải mtime của file.

---

## 3. Cấu hình

Hằng số ở đầu file (dòng 14–73). Một số có thể ghi đè bằng tham số CLI.

| Hằng số | Mặc định | CLI | Ý nghĩa |
|---|---|---|---|
| `ROOT_DIR` | `/data/media/qcvn-images` | `--source-dir` | Thư mục FTP upload |
| `DEST_ROOT_DIR` | `/data/media/images` | `--dest-dir` | Đích sắp xếp. Truyền rỗng (`--dest-dir ""`) = sắp xếp tại chỗ trong source |
| `ARCHIVE_ROOT_DIR` | `/data/media1/images` | `--archive-dir` | Ổ 2. Rỗng = không chuyển ổ |
| `ARCHIVE_AFTER_DAYS` | 15 | `--archive-after-days` | Thư mục ngày cũ hơn số ngày này → ổ 2 |
| `RETENTION_DAYS` | 30 | `--retention-days` | Thư mục ngày cũ hơn số này bị **xóa** trên cả 2 ổ. 0 = không xóa |
| `ARCHIVE_INTERVAL_SECONDS` | 3600 | — | Chu kỳ luồng archiver |
| `SCAN_INTERVAL_SECONDS` | 10 | — | Chu kỳ quét FTP |
| `MIN_FILE_AGE_SECONDS` | 20 | — | File có mtime mới hơn X giây thì chưa move |
| `TEMP_FILE_SUFFIX` | `.moving` | — | Đuôi file tạm khi copy khác ổ |
| `FILE_PATTERN` / `OLD_FILE_PATTERN` | regex | — | 2 format tên file được nhận |
| `IMAGE_EXTENSIONS` | `.jpg`, `.jpeg` | — | Chỉ xử lý các đuôi này (không phân biệt hoa thường) |
| `DATE_FOLDER_FORMAT` | `%y-%m-%d` | — | Tên thư mục ngày |
| `LOG_DIR` | `<thư mục script>/logs` | — | Nơi ghi log |

Luồng archiver chỉ được khởi động khi có `--archive-dir` **hoặc** `--retention-days > 0`.

---

## 4. Flow khởi động — `main()` (dòng 739)

```mermaid
flowchart TD
    A[parse_args] --> B[Chuẩn hóa đường dẫn<br/>dest rỗng → dùng source]
    B --> C[setup_logging<br/>logs/yyyyMMdd.log]
    C --> D{archive_dir hoặc<br/>retention_days &gt; 0?}
    D -- có --> E[Start thread 'archiver'<br/>archive_loop]
    D -- không --> F
    E --> F[previous_signatures = {}]
    F --> G[scan]
    G --> H[report_scan<br/>in 1 dòng tổng kết ra console]
    H --> I[previous_signatures = current_signatures]
    I --> J[sleep 10s] --> G
```

- Mọi exception trong `scan()` đều bị bắt và log (`logging.exception`) để service không chết.
- `previous_signatures` chỉ giữ file thấy ở lần quét gần nhất → không rò bộ nhớ.

---

## 5. Flow quét FTP — `scan()` / `process_device_folder()` (dòng 492 / 323)

`scan()` duyệt từng thư mục con `{ROOT_DIR}/{imei}/` và gọi `process_device_folder()`. Hàm này **chỉ xét file nằm trực tiếp** trong thư mục imei, không đi vào thư mục con (nên chế độ sắp xếp tại chỗ không quét lại ảnh đã xếp).

Với **từng file**:

```mermaid
flowchart TD
    S([entry]) --> A{Là file thường?}
    A -- không --> SKIP([bỏ qua])
    A -- có --> B{Đuôi .jpg/.jpeg?}
    B -- không --> SKIP
    B -- có --> C{parse_image_time<br/>khớp format?}
    C -- không --> W1([WARNING Invalid filename format])
    C -- có --> D[stat → signature = size, mtime_ns<br/>lưu vào current_signatures]
    D --> E{size == 0?}
    E -- có --> WAIT([waiting])
    E -- không --> F{mtime &lt; 20s trước?}
    F -- có --> WAIT
    F -- không --> G{signature == lần quét trước?}
    G -- không / lần đầu thấy --> WAIT
    G -- có: file đã ổn định --> H[makedirs dest/imei/yy-mm-dd]
    H -- lỗi --> FAIL([failed])
    H --> I{File đích đã tồn tại?}
    I -- có --> DUP[remove_duplicate_source]
    DUP -- removed --> DUPOK([duplicates, xóa nguồn])
    DUP -- changed --> WAIT
    DUP -- different --> FAIL2([WARNING, failed, giữ cả 2])
    I -- không --> M[move_file]
    M -- True --> OK([moved])
    M -- False: nguồn đổi --> WAIT
    M -- exception --> FAIL
```

**Cơ chế chống move file đang upload dở** (quan trọng — sửa cẩn thận):
1. Bỏ file rỗng.
2. Bỏ file có mtime mới hơn `MIN_FILE_AGE_SECONDS`.
3. File phải có **cùng size + mtime ở 2 lần quét liên tiếp** (cách nhau ~10s). Nghĩa là một ảnh mới cần tối thiểu 1 chu kỳ quét "quan sát" trước khi được move.
4. `move_file()` kiểm tra signature lần nữa ngay trước khi move, và sau khi copy (nếu khác ổ).

---

## 6. Flow chuyển file — `move_file()` (dòng 244)

Dùng chung cho cả luồng quét FTP và luồng archive.

```mermaid
flowchart TD
    A([source, destination, signature]) --> B{signature nguồn<br/>còn giống?}
    B -- không --> R0([return False])
    B -- có --> C[os.rename]
    C -- OK, cùng filesystem --> R1([return True])
    C -- lỗi khác EXDEV --> RAISE([raise])
    C -- EXDEV: khác ổ --> D[copy2 → destination.moving]
    D --> E{nguồn còn nguyên<br/>và size bản copy đúng?}
    E -- không --> F[xóa .moving] --> R0
    E -- có --> G[os.replace .moving → destination] --> H[xóa nguồn] --> R1
    D -. exception .-> X[xóa .moving] --> RAISE
```

Đảm bảo: ảnh **luôn tồn tại ở ít nhất một nơi**, và ảnh chỉ xuất hiện ở đích khi đã copy đủ (đuôi `.moving` không phải `.jpg` nên media server không thấy file dở).

### `remove_duplicate_source()` (dòng 290)
Khi đích đã có file cùng tên (thiết bị upload lại): so size rồi so **từng byte** (`filecmp.cmp(shallow=False)`). Giống hệt → xóa nguồn, trả `"removed"`. Khác → `"different"`, giữ nguyên cả hai (cần người xử lý). Nguồn đang đổi → `"changed"`.

---

## 7. Flow archive + retention — `archive_loop()` / `run_archive()` (dòng 685 / 657)

```mermaid
flowchart TD
    A([mỗi 1 giờ]) --> B{retention_days &gt; 0?}
    B -- có --> C[remove_expired_folders<br/>trên ổ chính VÀ ổ 2:<br/>rmtree thư mục ngày &lt; today - 30]
    B -- không --> D
    C --> D{archive_root được cấu hình<br/>và is_archive_root_usable?}
    D -- không --> END([kết thúc lượt, in tổng kết])
    D -- có --> E[iter_date_folders ổ chính<br/>mỗi imei, ngày cũ nhất trước]
    E --> F{ngày &lt; today - 15?}
    F -- không --> E
    F -- có --> G[archive_date_folder]
    G --> G1[makedirs archive/imei/yy-mm-dd]
    G1 --> G2[với mỗi .jpg: archive_file<br/>= trùng thì xóa nguồn, không thì move_file]
    G2 --> G3[os.rmdir thư mục nguồn<br/>lỗi = còn file → lượt sau thử lại]
    G3 --> E
    E -- hết --> END
```

Điểm cần biết:
- **Xóa trước, chuyển sau** → giải phóng chỗ trước khi chép.
- `is_archive_root_usable()` (dòng 644) từ chối archive khi thư mục ổ 2 không tồn tại **hoặc cùng `st_dev` với ổ chính** (ổ 2 chưa mount) — tránh chép vô ích lên chính ổ hệ thống. Script **không tự tạo** `ARCHIVE_ROOT_DIR`.
- Retention vẫn chạy kể cả khi ổ 2 không dùng được.
- `ENOSPC` (ổ 2 đầy) trong `archive_file()` được raise lên để dừng cả lượt, thay vì log hàng nghìn lỗi.
- Thư mục có tên không đúng `%y-%m-%d` bị bỏ qua (không archive, không xóa).
- Luồng archiver chạy trên **dest** (ổ chính đã sắp xếp), không đụng tới thư mục FTP.

---

## 8. Logging & thống kê

| Nơi | Nội dung |
|---|---|
| `logs/yyyyMMdd.log` | Mọi sự kiện: `Moved:`, `Archived:`, `Duplicate removed:`, `Expired folder removed:`, lỗi, và các dòng `Scan summary` / `Archive summary` |
| stdout (journald khi chạy systemd) | Chỉ 1 dòng tổng kết mỗi lượt quét và mỗi lượt archive |

- `DailyFileHandler` (dòng 76): tự đổi sang file log mới khi qua nửa đêm mà không cần restart. Không có cơ chế xóa log cũ.
- `ScanStats` (dòng 130): `moved` / số thiết bị có ảnh / số thiết bị đã quét, `waiting`, `duplicates`, `failed`, thời gian.
- `ArchiveStats` (dòng 159): `archived`, `duplicates`, `expired` (số thư mục ngày bị xóa), `failed`.

Ví dụ console:
```
2026-12-02 10:00:00 Moved 120 images of 15/300 devices | waiting 40 | duplicates 0 | failed 0 | 0.85s
2026-12-02 10:00:05 Archive: Archived 5300 images | duplicates 2 | expired 12 date folders | failed 0 | 95.10s
```

`waiting` > 0 là bình thường (ảnh mới đang chờ ổn định). `failed` tăng đều thì xem log file.

---

## 9. Bản đồ hàm

| Hàm / class | Dòng | Vai trò |
|---|---|---|
| `DailyFileHandler` | 76 | Handler log theo ngày |
| `ScanStats`, `ArchiveStats` | 130, 159 | Đếm số liệu mỗi lượt |
| `report_scan` | 180 | In + log tổng kết lượt quét |
| `setup_logging` | 192 | Gắn handler vào root logger |
| `parse_image_time` | 201 | Tên file → `datetime` (2 format) |
| `file_signature` | 238 | `(size, mtime_ns)` |
| `move_file` | 244 | Move an toàn (rename / copy+replace) |
| `remove_duplicate_source` | 290 | Xóa nguồn nếu đích giống hệt |
| `process_device_folder` | 323 | Xử lý một thư mục imei |
| `scan` | 492 | Duyệt mọi thư mục imei |
| `parse_date_folder`, `list_subdirs`, `iter_date_folders` | 524–558 | Duyệt `{root}/{imei}/{yy-mm-dd}` |
| `remove_expired_folders` | 561 | Retention |
| `archive_file`, `archive_date_folder` | 575, 613 | Chuyển 1 file / 1 thư mục ngày sang ổ 2 |
| `is_archive_root_usable` | 644 | Kiểm tra ổ 2 đã mount, khác ổ chính |
| `run_archive`, `archive_loop` | 657, 685 | Một lượt / vòng lặp archiver |
| `parse_args`, `main` | 705, 739 | CLI, vòng lặp chính |

---

## 10. Muốn sửa X thì sửa ở đâu

| Nhu cầu | Chỗ sửa |
|---|---|
| Thêm format tên file mới | Thêm regex + format ở đầu file, thêm nhánh trong `parse_image_time()`. Regex phải bắt được timestamp đủ để ra **ngày**. |
| Nhận thêm đuôi ảnh (vd `.png`) | `IMAGE_EXTENSIONS`. Lưu ý archive cũng chỉ chuyển các đuôi này — đuôi khác sẽ kẹt lại làm thư mục ngày không `rmdir` được. |
| Đổi tên thư mục ngày | `DATE_FOLDER_FORMAT`. **Cẩn thận**: thư mục đã có theo format cũ sẽ bị `parse_date_folder` bỏ qua → không archive/xóa nữa. Media server cũng phải đọc theo format mới. |
| Đổi cấu trúc đích (vd thêm cấp) | `process_device_folder()` (chỗ tạo `destination_dir`) **và** `iter_date_folders()` / `run_archive()` (đang giả định đúng 2 cấp `imei/ngày`). |
| Đổi thời gian giữ ảnh / thời điểm chuyển ổ | Tham số `--retention-days`, `--archive-after-days` (không cần sửa code). |
| Chỉnh độ nhạy chống upload dở | `MIN_FILE_AGE_SECONDS`, `SCAN_INTERVAL_SECONDS`. Thời gian tối thiểu một ảnh nằm ở FTP ≈ max(20s, 1 chu kỳ quét). |
| Đổi cách xử lý ảnh trùng | `remove_duplicate_source()` — dùng chung cho cả quét và archive. |
| Thêm số liệu thống kê | Thêm field vào `ScanStats`/`ArchiveStats` + chuỗi trong `summary()`. |
| Xóa log cũ | Chưa có — có thể thêm vào `archive_loop` hoặc dùng logrotate/cron ngoài. |

---

## 11. Hạn chế / lưu ý đã biết

- **File `.moving` mồ côi**: nếu process bị kill giữa lúc copy khác ổ, file `*.moving` ở đích không bao giờ được dọn (ảnh gốc vẫn còn ở nguồn nên lần sau move lại bình thường). Nếu file mồ côi nằm ở ổ chính, archive không chuyển nó (không phải `.jpg`) nên thư mục ngày đó không `rmdir` được và nằm lại ổ chính đến khi retention xóa.
- **Ảnh trùng tên khác nội dung** (`different`) bị giữ lại ở nguồn mãi và được đếm `failed` ở **mỗi** lượt quét → `failed` khác 0 liên tục. Cần xử lý tay.
- **File sai format tên** bị log WARNING ở mỗi lượt quét (10s một lần) → log có thể phình nếu thiết bị gửi tên lạ.
- Thời điểm chụp không có timezone — dùng nguyên giờ trong tên file; ngày "hôm nay" để tính archive/retention dùng giờ máy chủ.
- Thư mục imei trống ở FTP / ổ chính không bị xóa.
- Không có khóa chống chạy 2 instance cùng lúc; nếu chạy trùng, các nhánh `FileNotFoundError` giúp tránh crash nhưng số liệu sẽ lệch.

---

## 12. Chạy

```bash
# Mặc định (đường dẫn production)
python3 move_cambox_media.py

# Tùy chỉnh
python3 move_cambox_media.py \
    --source-dir /data/media/qcvn-images \
    --dest-dir /data/media/images \
    --archive-dir /data/media1/images \
    --archive-after-days 15 \
    --retention-days 30

# Sắp xếp tại chỗ, không chuyển ổ, không xóa
python3 move_cambox_media.py --dest-dir "" --archive-dir "" --retention-days 0
```

Chỉ dùng thư viện chuẩn Python 3 (không cần cài gói). Thường chạy dưới systemd để tự khởi động lại; console output vào journald.
