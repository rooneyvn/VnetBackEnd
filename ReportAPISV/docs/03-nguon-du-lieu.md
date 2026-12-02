# 03 — Nguồn dữ liệu

```mermaid
flowchart LR
    subgraph MYSQL["MySQL vitrioto"]
      U[tbl_users]
      D[tbl_devices]
      SD[tbl_subuserdevices]
      LD[tbl_lastdata_topgps]
      S[tbl_sensors]
      L[tbl_locations]
      DR[tbl_drivers]
      DLH[tbl_driver_login_history]
      CT[tbl_car_type / tbl_dev_type / tbl_province]
      TS[tbl_toll_station / tbl_toll_price<br/>tbl_toll_zone / tbl_toll_station_types]
    end
    subgraph MONGO["MongoDB vnet_data"]
      Z[tbl_zdata_yyyyMMdd<br/>1 collection / ngày]
      ZS[tbl_zspeed_yyyyMMdd]
      ZD[tbl_zdrivers]
      C1[tbl_bc01_date_reports]
      C3[tbl_bc03_date_reports]
      C25[tbl_bc25_date_reports]
      C26[tbl_bc26_date_reports]
    end
    subgraph BACKUP["Mongo backup"]
      ZB[tbl_zdata_* cũ hơn 3 tháng]
    end
    subgraph PGIS["PostGIS gis"]
      GT[giaothong - đường]
      HC[hanhchinhxa - xã]
    end
```

Service **không ghi** vào MySQL / PostGIS. Chỉ ghi vào Mongo ở 4 collection cache `tbl_bcXX_date_reports`.

## MySQL — `VNET_REPORT_APIS.Dao/MysqlCommon.cs` + các model `Vitrioto*`

| Hàm | Dùng cho | Ghi chú |
|---|---|---|
| `GetListDeviceByUsername` / `GetSortedListDeviceByUsername` | Gần như mọi báo cáo | Join `tbl_devices` + `tbl_users` + loại xe/thiết bị/tỉnh; gộp `tbl_lastdata_topgps`; sắp xếp theo `device_sorts` |
| `GetListDeviceByTrktime` | Job tính trước | Thiết bị có dữ liệu sau thời điểm `trktime` |
| `GetListDeviceByLicensePlate` | `zdata-export` | Theo biển số thật |
| `GetSensorByDeviceId(id, "fuel" \| "temperature")` | Báo cáo nhiên liệu, nhiệt độ | |
| `GetSensorByUsername` | BC34, `sensors-*` | |
| `GetBusinessUnitByUserName` / `GetManageDepartmentByUserName` | Bộ lọc BC36–BC42 | |
| `GetAllTollStation` / `GetPriceOfTollStationByStationId` | BC35 | |
| `GetGeoLocations(ids, typeIds)` | BC47 | Vùng tròn / đa giác |
| `GetDriverLoginHistory` | | |
| `VitriotoUser.GetDeviceIds` / `GetChildUser` | Quyền xem thiết bị | user + mọi user con |
| `VitriotoLocation.GetListByUsername` / `GetAll` | Đặt tên địa điểm | Ưu tiên tên địa điểm khách định nghĩa |
| `VitriotoDriver.GetDriverByUsername` | endpoint `drivers` | |

`MigrateCreateTableDB` / `MigrateAlterTableDB` chạy lúc khởi động nhưng **danh sách lệnh đang rỗng**.

## MongoDB — `VNET_REPORT_APIS.Dao/MongoCommon.cs`

### Dữ liệu thô `ZData` (`tbl_zdata_yyyyMMdd`)

Mỗi ngày một collection (do service thu dữ liệu ghi). Các field chính trong `Models.Common/ZData.cs`:
`device_id, timestamp, latitude, longitude, speed, direction, input1..15, odo1..5, power_voltage, status, mileage, driver_code, driver_info, toll_station_id, geofence_id, updatetime_utc, ...`

| Hàm | Trả về | Dùng khi |
|---|---|---|
| `GetZDataByDate(id, date)` | `List<ZData>` 1 ngày | Báo cáo theo ngày (BC01, BC03, BC26, job) |
| `GetZDataFromToASC/DESC(id, from, to)` | `List<ZData>` | Phần lớn báo cáo |
| `GetZDataFromToASCAsDateDict` | `Dictionary<"ngày", List<ZData>>` | BC29, BC41–43 |
| `GetZDataFromToAndDrivers` | Lọc thêm theo mã lái xe | BC20–22, BC44–45 |
| `GetZSpeed*` (`tbl_zspeed_*`) | Dữ liệu tốc độ từng giây | BC15 |
| `GetZDriver*` (`tbl_zdrivers`) | Lịch sử đăng nhập/xuất lái xe | BC12 |

**Các xử lý ngầm bên trong khi đọc ZData** (dễ bị bỏ sót khi debug "sao thiếu điểm"):

```mermaid
flowchart TD
    A[Gọi GetZData*] --> B{device_id == 5209872?}
    B -- có --> B1[Bỏ dữ liệu trước 21/04/2026<br/>hard-code]
    B -- không --> C
    B1 --> C[Duyệt từng ngày from → to]
    C --> D{Collection tbl_zdata_ngày tồn tại?}
    D -- không --> C
    D -- có --> E{Ngày cũ hơn 3 tháng<br/>và có backup DB?}
    E -- có --> E1[Đọc từ backupMongoDb]
    E -- không --> E2[Đọc từ mongoDb]
    E1 --> F[Filter: device_id, timestamp trong khoảng,<br/>updatetime_utc >= ngày-1]
    E2 --> F
    F --> G[Gộp vào dict theo timestamp<br/>→ khử trùng lặp]
    G --> H{Khoảng có chứa hôm nay?}
    H -- có --> H1[Thêm điểm mới nhất từ<br/>DeviceLastData tbl_lastdata_topgps]
    H -- không --> I
    H1 --> I[DeviceDataProcess.FilterAnomalousPoints]
```

`FilterAnomalousPoints` (`Utils/DeviceDataProcess.cs`) loại điểm GPS "nhảy":
- tốc độ suy ra giữa 2 điểm > `Constants.MAX_ACTUAL_SPEED` (150 km/h) → bỏ điểm;
- điểm giữa tạo đường gấp khúc (tổng 2 cạnh / cạnh thẳng > 3) → bỏ điểm giữa;
- đổi hướng > 160° với cả 2 đoạn > 50 m → bỏ điểm giữa.

### Cache báo cáo ngày

| Collection | Model | Unique index |
|---|---|---|
| `tbl_bc01_date_reports` | `BC01DataModel` | `device_id + report_date` |
| `tbl_bc03_date_reports` | `BC03DataModel` | `device_id + report_date` |
| `tbl_bc25_date_reports` | `BC25DataModel` | xem `MongoCommon.CreateMongoDBCollectionsIfNotExist` |
| `tbl_bc26_date_reports` | `BC26DataModel` | xem như trên |

Các hàm đọc/xoá cache nằm **ngay trong model**: `BCxxDataModel.GetFromToByDevice`, `GetFromTo`, `DeleteFromToForDevices`. Chi tiết ở [05](05-cache-va-job.md).

## PostGIS + GeoJSON — tra địa chỉ

`Connectors/AddressLookup.TakeAddress(lat, lng, locations)`:

```mermaid
flowchart TD
    A[lat, lng] --> B{Nằm trong địa điểm<br/>khách tự định nghĩa?<br/>circle / polygon}
    B -- có --> B1[Trả tên địa điểm]
    B -- không --> C{geo_cache có<br/>toạ độ làm tròn 4 số?}
    C -- có --> C1[Trả từ cache]
    C -- không --> D[PostgisCommon.TakeRoadNameViaPostgis<br/>bảng giaothong]
    D --> E[CommuneLocator.FindCommune<br/>Data/vn_communes.geojson]
    E --> F{Tìm được xã?}
    F -- không --> F1[PostgisCommon.TakeAddressViaPostgis<br/>bảng hanhchinhxa]
    F -- có --> F2["'Đường road, xã' hoặc chỉ 'xã'"]
    F1 --> G[Lưu geo_cache]
    F2 --> G
```

`geo_cache` là `Dictionary` static trong RAM, **không giới hạn kích thước** và **không thread-safe**.
