# 05 — Cache báo cáo theo ngày & job chạy nền

## Vì sao có cache

BC01, BC03, BC25, BC26 là báo cáo **1 dòng / xe / ngày** và thường được xem theo tuần/tháng. Tính lại toàn bộ
từ `tbl_zdata_*` rất tốn, nên kết quả của **những ngày đã qua** được lưu vào Mongo (`tbl_bcXX_date_reports`).
Ngày hôm nay **không bao giờ được cache** vì dữ liệu còn đang về.

## Flow khi gọi API (lấy BC01 làm ví dụ)

```mermaid
flowchart TD
    A[ProcessBC01] --> B[Lấy devices, lọc theo id]
    B --> C{isDelete?}
    C -- true --> C1[BC01DataModel.DeleteFromToForDevices<br/>xoá cache trong khoảng]
    C -- false --> D
    C1 --> D[foreach device:<br/>GetFromToByDevice → reports có sẵn]
    D --> E[foreach ngày trong from..to]
    E --> F{Ngày đã có trong cache?}
    F -- có --> E
    F -- không --> G[MongoCommon.GetZDataByDate]
    G --> H[new BC01DataModel]
    H --> I{getValid?}
    I -- không --> E
    I -- có --> J[Thêm vào kết quả]
    J --> K{ngày < hôm nay?}
    K -- có --> L[InsertOne vào tbl_bc01_date_reports]
    K -- không --> E
    L --> E
```

BC03 / BC25 / BC26 giống hệt, khác ở bước tính (BC03 và BC25 thêm `FuelUtils.ProcessFuelChangeData`; BC26 cần sensor nhiên liệu).
BC25 khi ngày không có dữ liệu/không có sensor vẫn ghi một **bản ghi rỗng** (`new BC25DataModel(device.Id, date.AddHours(12))`) để đánh dấu "đã tính".

**Khi nào cần `isDelete=true`?** Khi sửa logic tính toán của báo cáo, hoặc dữ liệu thô của ngày cũ được bổ sung muộn.
Cache cũ **không tự hết hạn** — sau khi deploy thay đổi logic BC01/03/25/26 phải xoá cache (gọi API với `isDelete=true`
cho khoảng cần thiết, hoặc xoá collection trong Mongo).

## Job nền `JobSchedule`

File: `VNET_REPORT_APIS.Dataflows/JobSchedule.cs`, được kích hoạt bởi timer 1 giây trong `Program`.

```mermaid
flowchart TD
    T[Timer mỗi 1s] --> A{Task calculate-reports<br/>đang chạy?}
    A -- có --> T
    A -- không --> B[RunTask]
    B --> C{Giờ VN = 03:00<br/>và hôm nay chưa chạy?}
    C -- không --> T
    C -- có --> D[Task.Run CalculateReports]
    D --> E[CalculateReportsFromTo<br/>hôm qua 00:00 → hôm nay 00:00]
    E --> F[Đọc cache sẵn có BC01/03/25/26 trong khoảng]
    F --> G[GetListDeviceByTrktime: xe có dữ liệu gần đây]
    G --> H[foreach device, foreach ngày:<br/>ngày nào chưa có cache thì tính & insert]
```

Mục đích thiết kế: mỗi ngày lúc 3h sáng tính sẵn báo cáo ngày hôm qua cho tất cả xe, để sáng ra người dùng mở BC01/03/25/26 là có ngay.

> Job chạy đúng 1 lần/ngày nhờ biến `lastCalculateReportsDate` (reset khi restart service; restart trong phút 03:00 có thể chạy lại, nhưng các ngày đã có cache sẽ được bỏ qua).

Thêm job mới: thêm entry vào `JobSchedule.taskList` và nhánh điều kiện tương ứng trong `RunTask`.
