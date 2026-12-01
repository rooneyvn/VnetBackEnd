using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.ReportModel;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models;

public class ReportTemplate
{
	public int Total;

	public int PageSize;

	public int PageIndex;

	public string report_name { get; set; } = string.Empty;


	public List<string> headers { get; set; } = new List<string>();


	public List<string> headers_mobile { get; set; } = new List<string>();


	public List<string> summary_headers { get; set; } = new List<string>();


	public List<List<string>> data { get; set; } = new List<List<string>>();


	public List<List<string>> summary_data { get; set; } = new List<List<string>>();


	public Dictionary<string, List<List<string>>> map_data { get; set; } = new Dictionary<string, List<List<string>>>();


	public ReportTemplate()
	{
	}

	public ReportTemplate(List<BC01DataModel> inputData)
	{
		report_name = "Báo cáo tổng hợp theo ngày";
		headers = new List<string>
		{
			"#", "Loại xe", "Biển số", "Tổng Km", "Thời gian bắt đầu", "Thời gian cuối ngày", "Tổng thời gian di chuyển", "Thời gian dừng", "Thời gian mở khóa điện", "Thời gian dùng mở khóa điện",
			"Thời gian bật máy", "Thời gian mất tín hiệu", "Thời gian dừng nổ máy", "Số lần dừng xe", "Thời gian bật điều hòa", "Tốc độ cao nhất", "Tốc độ trung bình", "Vi phạm lái xe liên tục (lần)", "Vi phạm quá tốc độ (lần)", "Địa điểm bắt đầu",
			"Địa điểm kết thúc", "Chi tiết", "Hành trình", "Lộ trình", "Dừng đỗ"
		};
		foreach (BC01DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC02DataModel> inputData)
	{
		report_name = "Báo cáo chi tiết hoạt động";
		headers = new List<string>
		{
			"Loại xe", "Biển số", "Nhóm", "Ngày", "Từ giờ", "Đến giờ", "Số lít bắt đầu", "Số lít kết thúc", "Khoảng thời gian hoạt động", "Km (GPS)",
			"Km cơ", "Định mức nhiên liệu /100km", "Địa chỉ đi", "Địa chỉ đến", "Lộ trình"
		};
		foreach (BC02DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(Dictionary<string, Dictionary<string, BC03DataModel>> inputData)
	{
		report_name = "Báo cáo tuần/tháng";
		headers = new List<string>
		{
			"Ngày", "Biển số xe", "Thời gian di chuyển", "Quãng đường di chuyển", "Nhiên liệu định mức", "Tốc độ cao nhất (km/h)", "Tốc độ trung bình (km/h)", "Thời gian dừng", "Thời gian bắt đầu di chuyển", "Thời gian dừng cuối ngày",
			"Mất tín hiệu GPS", "Mất tín hiệu GPRS", "Thời gian mở khóa điện", "Thời gian nổ máy", "Thời gian mở máy lạnh", "Thời gian mở cửa", "Thời gian mở Bơm/Ben/Bồn/Cẩu", "Nhiêu liệu tiêu hao", "Thời gian dừng xe nổ máy", "Số lần dừng xe nổ máy"
		};
		summary_headers = new List<string>
		{
			"Thời gian di chuyển", "Quãng đường di chuyển", "Nhiên liệu định mức", "Tốc độ cao nhất (km/h)", "Tốc độ trung bình (km/h)", "Thời gian dừng", "Thời gian bắt đầu di chuyển", "Thời gian dừng cuối ngày", "Mất tín hiệu GPS", "Mất tín hiệu GPRS",
			"Thời gian mở khóa điện", "Thời gian nổ máy", "Thời gian mở máy lạnh", "Thời gian mở cửa", "Thời gian mở Bơm/Ben/Bồn/Cẩu", "Nhiêu liệu tiêu hao", "Thời gian dừng xe nổ máy", "Số lần dừng xe nổ máy"
		};
		foreach (KeyValuePair<string, Dictionary<string, BC03DataModel>> inputDatum in inputData)
		{
			inputDatum.Deconstruct(out var key, out var value);
			string date = key;
			Dictionary<string, BC03DataModel> bcdata = value;
			foreach (KeyValuePair<string, BC03DataModel> item in bcdata)
			{
				item.Deconstruct(out key, out var value2);
				string device_id = key;
				BC03DataModel point = value2;
				List<string> listvalues = point.ConvertPropertiesToStringList();
				data.Add(listvalues);
			}
		}
	}

	public ReportTemplate(List<BC04DataModel> inputData)
	{
		report_name = "Báo cáo hành trình";
		summary_headers = new List<string> { "Tổng quãng đường", "Tổng thời gian di chuyển", "Tổng thời gian dừng", "Tổng thời gian mất GPS", "Tổng thời gian mất GPRS" };
		headers = new List<string> { "STT", "Thời gian bắt đầu lộ trình", "Thời gian kết thúc lộ trình", "Địa chỉ", "Khoảng cách", "Thời gian di chuyển", "Trạng thái giữa các lộ trình" };
		foreach (BC04DataModel point in inputData)
		{
			List<List<string>> listvalues = point.tripInfos.Select((TripInfo x) => x.ConvertPropertiesToStringList()).ToList();
			listvalues.Add(point.summaryData.ConvertPropertiesToStringList());
			map_data.Add(point.LicensePlate, listvalues);
		}
	}

	public ReportTemplate(List<BC05DataModel> inputData)
	{
		report_name = "Báo cáo vi phạm tốc độ";
		headers = new List<string>
		{
			"Biển số", "Họ và Tên lái xe", "Số GPLX", "Loại hình hoạt động", "Thời gian bắt đầu", "Thời gian kết thúc", "Thời gian vi phạm (giây)", "Tốc độ vượt (km/h)", "Tốc độ trung bình khi quá tốc độ giới hạn (km/h)", "Tốc độ giới hạn (km/h)",
			"Tọa độ quá tốc độ giới hạn", "Địa điểm quá tốc độ giới hạn", "Ghi chú"
		};
		foreach (BC05DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC06DataModel> inputData)
	{
		report_name = "Báo cáo dừng đỗ";
		headers = new List<string>
		{
			"Biển số", "Nhóm", "Lái xe", "Mã lái xe", "Điện thoại", "Thời gian bắt đầu dừng", "Thời gian kết thúc dừng", "Thời gian dừng", "Dừng nổ máy", "Dừng mở khóa điện",
			"Dừng mở điều hòa", "Nhiên liệu tiêu hao", "Tọa độ", "Địa điểm", "Lộ trình"
		};
		foreach (BC06DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC07DataModel> inputData)
	{
		report_name = "Báo cáo đếm số chuyển";
		headers = new List<string>
		{
			"Biển số", "Loại xe", "Địa điểm bắt đầu", "Địa điểm kết thúc", "Thời gian đi", "Thời gian đến", "Thời gian hoạt động", "Tổng quãng đường", "Tốc độ hành trình", "Tốc độ trung bình",
			"Nhiên liệu bắt đầu (lít)", "Nhiên liệu kết thúc (lít)", "Nhiên liệu định mức/100km", "Nhiên liệu tiêu thụ", "Tổng thời gian dừng đỗ", "Tổng thời gian bật điều hòa", "Lộ trình"
		};
		foreach (BC07DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC08DataModel> inputData, string engine_status)
	{
		report_name = "Báo cáo động cơ";
		headers = new List<string>
		{
			"Biển số",
			"Nhóm",
			"Thời gian bắt đầu",
			"Thời gian kết thúc",
			string.Format("Thời gian {0} động cơ", (engine_status == "OFF") ? "Tắt" : "Mở"),
			"Địa điểm bắt đầu",
			"Địa điểm kết thúc",
			"Lộ trình"
		};
		foreach (BC08DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC09DataModel> inputData)
	{
		report_name = "Báo cáo trạng thái động cơ";
		headers = new List<string> { "STT", "Biển số", "Ngày", "Thời gian bắt đầu", "Thời gian kết thúc", "Trạng thái", "Thời gian mất GPRS", "Thời gian mở máy", "Thời gian tắt máy" };
		foreach (BC09DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC10DataModel> inputData)
	{
		report_name = "Báo cáo trạng thái khóa điện";
		headers = new List<string> { "STT", "Biển số", "Ngày", "Thời gian bắt đầu", "Thời gian kết thúc", "Trạng thái", "Thời gian mất GPRS", "Thời gian mở khóa điện", "Thời gian tắt khóa điện" };
		foreach (BC10DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC11DataModel> inputData)
	{
		report_name = "Báo cáo trạng thái điều hòa";
		headers = new List<string> { "Biển số", "Thời gian bắt đầu mở", "Thời gian kết thúc", "Tổng thời gian mở", "Thời gian mở điều hòa khi dừng nổ máy", "Địa điểm bắt đầu", "Địa điểm kết thúc", "Lộ trình" };
		foreach (BC11DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC12DataModel> inputData)
	{
		report_name = "Báo cáo đăng nhập - đăng xuất của lái xe";
		headers = new List<string> { "#", "Biển số", "Tài khoản", "Tên lái xe", "Số giấy phép lái xe", "Trạng thái", "RFID", "IMEI", "Thời gian cập nhật" };
		foreach (BC12DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC13DataModel> inputData)
	{
		report_name = "Báo cáo nâng hạ ben - cẩu";
		headers = new List<string> { "Biển số", "Thời gian bắt đầu", "Địa điểm bắt đầu", "Thời gian kết thúc", "Địa điểm kết thúc", "Trạng thái", "Tổng thời gian", "Lộ trình" };
		foreach (BC13DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC14DataModel> inputData)
	{
		report_name = "Báo cáo hành trình xe chạy";
		headers = new List<string> { "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Tọa độ", "Địa chỉ", "Ghi chú" };
		foreach (BC14DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC15DataModel> inputData)
	{
		report_name = "Báo cáo tốc độ của xe";
		headers = new List<string> { "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Các tốc độ (km/h)", "Địa chỉ", "Ghi chú" };
		foreach (BC15DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC16DataModel> inputData)
	{
		report_name = "Báo cáo quá tốc độ giới hạn";
		headers = new List<string> { "Biển số xe", "Họ và tên lái xe", "Số giấy phép lái xe", "Loại hình hoạt động", "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Tốc độ trung bình khi quá tốc độ", "Tốc độ giới hạn (km/h)", "Tọa độ quá tốc độ", "Địa điểm quá tốc độ", "Ghi chú" };
		foreach (BC16DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC17DataModel> inputData)
	{
		report_name = "Báo cáo thời gian lái xe liên tục";
		headers = new List<string>
		{
			"Biển số xe", "Họ và tên lái xe", "Số giấy phép lái xe", "Loại hình hoạt động", "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Tọa độ", "Địa điểm", "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Tọa độ", "Địa điểm",
			"Thời gian lái xe", "Ghi chú"
		};
		foreach (BC17DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC18DataModel> inputData)
	{
		report_name = "Báo cáo dừng đỗ";
		headers = new List<string> { "Biển số xe", "Họ và tên lái xe", "Số giấy phép lái xe", "Loại hình hoạt động", "Thời điểm (giờ:phút:giây ngày/tháng/năm) dừng đỗ", "Thời gian dừng đỗ (phút)", "Thời điểm (giờ:phút:giây ngày/tháng/năm) kết thúc dừng đỗ", "Tọa độ dừng đỗ", "Địa điểm dừng đỗ", "Ghi chú" };
		foreach (BC18DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC19DataModel> inputData)
	{
		report_name = "Báo cáo tổng hợp theo xe";
		headers = new List<string>
		{
			"Biển số xe", "Loại hình hoạt động", "Tổng km", "Tỷ lệ quá tốc độ từ 5km/h đến dưới 10km/h", "Tỷ lệ quá tốc độ từ 10km/h đến dưới 20km/h", "Tỷ lệ quá tốc độ từ 20km/h đến dưới 35km/h", "Tỷ lệ quá tốc độ từ trên 35km/h", "Số lần quá tốc độ từ 5km/h đến dưới 10km/h", "Số lần quá tốc độ từ 10km/h đến dưới 20km/h", "Số lần quá tốc độ từ 20km/h đến dưới 35km/h",
			"Số lần quá tốc độ từ trên 35km/h", "Tổng số lần dừng đỗ", "Ghi chú"
		};
		foreach (BC19DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC20DataModel> inputData)
	{
		report_name = "Báo cáo tổng hợp theo lái xe";
		headers = new List<string>
		{
			"Họ và tên lái xe", "Số giấy phép lái xe", "Tổng km", "Tỷ lệ quá tốc độ từ 5km/h đến dưới 10km/h", "Tỷ lệ quá tốc độ từ 10km/h đến dưới 20km/h", "Tỷ lệ quá tốc độ từ 20km/h đến dưới 35km/h", "Tỷ lệ quá tốc độ từ trên 35km/h", "Số lần quá tốc độ từ 5km/h đến dưới 10km/h", "Số lần quá tốc độ từ 10km/h đến dưới 20km/h", "Số lần quá tốc độ từ 20km/h đến dưới 35km/h",
			"Số lần quá tốc độ từ trên 35km/h", "Tổng số lần lái xe liên tục quá 04 giờ", "Ghi chú"
		};
		foreach (BC20DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC21DataModel> inputData)
	{
		report_name = "Báo cáo thời gian lái xe trong ngày";
		headers = new List<string>
		{
			"#", "Họ và tên lái xe", "Số giấy phép lái xe", "Biển số xe", "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Địa điểm", "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Địa điểm", "Thời gian lái xe (Phút)", "Tổng Km",
			"Lộ trình", "Ghi chú"
		};
		foreach (BC21DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC22DataModel> inputData)
	{
		report_name = "Báo cáo thời gian lái xe trong tuần";
		headers = new List<string>
		{
			"#", "Biển số xe", "Họ và tên lái xe", "Số giấy phép lái xe", "Loại hình hoạt động", "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Tọa độ", "Địa điểm", "Thời điểm (giờ:phút:giây ngày/tháng/năm)", "Tọa độ",
			"Địa điểm", "Thời gian lái xe", "Ghi chú"
		};
		foreach (BC22DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(SummaryFuel inputData)
	{
		report_name = "Tổng hợp";
		headers = new List<string> { "Tồn dầu", "Nạp", "Xả", "Tiêu thụ", "Tồn cuối" };
		List<string> listvalues = inputData.ConvertPropertiesToStringList();
		data.Add(listvalues);
	}

	public ReportTemplate(PageUtils<UpdateFuelHistory> inputData)
	{
		report_name = "Nhật ký thay đổi";
		Total = inputData.TotalCount;
		PageSize = inputData.PageSize;
		PageIndex = inputData.CurrentPage;
		headers = new List<string> { "#", "Thời gian", "Địa điểm", "Nhiên liệu", "Thời gian", "Địa điểm", "Nhiên liệu", "Thay đổi", "Lộ trình" };
		foreach (UpdateFuelHistory point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(Dictionary<string, List<BC25DataModel>> inputData)
	{
		report_name = "Báo cáo nạp xả";
		headers = new List<string>
		{
			"#", "Tên cảm biến", "Dung tích", "Thời gian bắt đầu", "Địa điểm bắt đầu", "Nhiên liệu", "Thời gian kết thúc", "Địa điểm kết thúc", "Nhiên liệu", "Thay đổi",
			"Lộ trình", "Biểu đồ"
		};
		foreach (KeyValuePair<string, List<BC25DataModel>> point in inputData)
		{
			List<List<string>> listvalues = point.Value.Select((BC25DataModel x) => x.ConvertPropertiesToStringList()).ToList();
			map_data.Add(point.Key, listvalues);
		}
	}

	public ReportTemplate(Dictionary<string, List<BC26DataModel>> inputData)
	{
		report_name = "Báo cáo tổng nhiên liệu theo ngày";
		headers = new List<string>
		{
			"#", "Biên số", "Ngày", "Quãng đường", "Nổ máy", "Cảm biến", "Đầu ngày", "Cuối ngày", "Tiêu thụ", "Nạp",
			"Xả", "Tiêu hao định mức", "Lộ trình", "Biểu đồ"
		};
		foreach (KeyValuePair<string, List<BC26DataModel>> point in inputData)
		{
			List<List<string>> listvalues = point.Value.Select((BC26DataModel x) => x.ConvertPropertiesToStringList()).ToList();
			map_data.Add(point.Key, listvalues);
		}
	}

	public ReportTemplate(Dictionary<string, List<BC28DataModel>> inputData)
	{
		report_name = "Báo cáo nhiệt độ";
		headers = new List<string> { "#", "Biển số xe", "Thời gian thiết bị", "Thời gian cập nhật", "Tọa độ", "Tốc độ (km/h)", "Khóa điện", "Địa điểm", "Lộ trình", "Biểu đồ" };
		int max = 1;
		foreach (KeyValuePair<string, List<BC28DataModel>> point in inputData)
		{
			List<List<string>> listvalues = point.Value.Select((BC28DataModel x) => x.ConvertPropertiesToStringList()).ToList();
			if (max < point.Value.Min((BC28DataModel x) => x.lstTemperatureData.Count))
			{
				max = point.Value.Min((BC28DataModel x) => x.lstTemperatureData.Count);
			}
			map_data.Add(point.Key, listvalues);
		}
		int index = headers.IndexOf("Khóa điện");
		if (max == 1)
		{
			headers.Insert(index + 1, "ADC");
			headers.Insert(index + 2, "Nhiệt độ");
			return;
		}
		for (int i = 0; i < max; i++)
		{
			headers.Insert(index + 2 * i + 1, "ADC " + (i + 1));
			headers.Insert(index + 2 * i + 2, "Nhiệt độ " + (i + 1));
		}
	}

	public ReportTemplate(Dictionary<string, List<BC29DataModel>> inputData)
	{
		report_name = "Báo cáo hành trình phương tiện";
		headers = new List<string> { "#", "Địa điểm bắt đầu", "Thời gian bắt đầu", "Địa điểm kết thúc", "Thời gian dừng lại", "Thời gian dừng đỗ" };
		foreach (KeyValuePair<string, List<BC29DataModel>> point in inputData)
		{
			List<List<string>> listvalues = point.Value.Select((BC29DataModel pair) => pair.ConvertPropertiesToStringList()).ToList();
			map_data.Add(point.Key, listvalues);
		}
	}

	public ReportTemplate(List<BC34DataModel> inputData)
	{
		report_name = "Báo cáo cấu hình ngoại vi";
		headers = new List<string>
		{
			"#", "Tài khoản", "Tên thiết bị", "Số imei", "Loại thiết bị", "Têm cảm biến", "Phương pháp tính", "Tham số input", "Loai cảm biến", "Tham số cấu hình",
			"Tối thiểu", "Tối đa", "Giảm tối thiểu", "Tăng tối đa"
		};
		foreach (BC34DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC36DataModel> inputData)
	{
		report_name = "Báo cáo chi tiết vi phạm tốc độ";
		headers = new List<string>
		{
			"#", "Ngày vi phạm", "Biển số xe", "Họ và tên lái xe", "Số giấy phép lái xe", "Bắt đầu", "Kết thúc", "Thời gian(Giờ,Phút,Giây)", "Bắt đầu", "Kết thúc",
			"Bắt đầu", "Kết thúc", "Tốc độ vi phạm", "Tốc độ cho phép", "Quãng đường vi phạm(Km)", "Ghi chú", "Hành trình"
		};
		foreach (BC36DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC37DataModel> inputData)
	{
		report_name = "Báo cáo chi tiết vi phạm tốc độ theo đơn vị vận tải";
		headers = new List<string>
		{
			"#", "Biến số xe", "Loại hình hoạt động", "Từ 5km/h đến dưới 10km/h", "Từ 10km/h đến dưới 20km/h", "Từ 20km/h đến dưới 35km/h", "Trên 35km/h", "Tổng cộng", "Số lần vi phạm/1000km xe chạy", "Km vi phạm",
			"Tổng km xe chạy", "Tỉ lệ(%)", "Thời gian vi phạm", "Tổng thời gian xe chạy", "Tỉ lệ (%)"
		};
		foreach (BC37DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC38DataModel> inputData)
	{
		report_name = "Báo cáo vi phạm thời gian lái xe liên tục (4h)";
		headers = new List<string>
		{
			"#", "Biến số xe", "Lái xe", "Giấy phép lái xe", "Ngày vi phạm", "Bắt đầu", "Kết thúc", "Thời gian (Giờ,Phút,Giây)", "Bắt đầu", "Kêt thúc",
			"Bắt đầu", "Kết thúc", "Quãng đường (Km)", "Ghi chú", "Hành trình"
		};
		foreach (BC38DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(Dictionary<string, List<BC39DataModel>> inputData, List<BC39SummaryDataModel> summaryData)
	{
		report_name = "Báo cáo tình trạng hoạt động";
		summary_headers = new List<string> { "Phương tiện", "Tổng số lần mất GPS", "Thời gian", "Tổng số lần mất GPRS", "Thời gian" };
		headers = new List<string> { "STT", "Thời bắt đầu", "Thời gian kết thúc", "Thời gian mất", "Trạng thái", "Điểm bắt đầu", "Điểm kết thúc", "Hành trình" };
		foreach (KeyValuePair<string, List<BC39DataModel>> point in inputData)
		{
			List<List<string>> listvalues2 = point.Value.Select((BC39DataModel x) => x.ConvertPropertiesToStringList()).ToList();
			map_data.Add(point.Key, listvalues2);
		}
		foreach (BC39SummaryDataModel data in summaryData)
		{
			List<string> listvalues = data.ConvertPropertiesToStringList();
			summary_data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC40DataModel> inputData)
	{
		report_name = "Báo cáo vi phạm thời gian lái xe liên tục (10h)";
		headers = new List<string>
		{
			"#", "Biến số xe", "Lái xe", "Giấy phép lái xe", "Ngày vi phạm", "Bắt đầu", "Kết thúc", "Thời gian (Giờ,Phút,Giây)", "Bắt đầu", "Kêt thúc",
			"Bắt đầu", "Kết thúc", "Quãng đường (Km)", "Ghi chú", "Hành trình"
		};
		foreach (BC40DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC41DataModel> inputData)
	{
		report_name = "Báo cáo tổng hợp vi phạm theo đơn vị vận tải";
		headers = new List<string>
		{
			"#", "Biến số xe", "Từ 5km/h đến dưới 10km/h", "Từ 10km/h đến dưới 20km/h", "Từ 20km/h đến dưới 35km/h", "Trên 35km/h", "Tổng cộng", "Số lần vi phạm/1000km xe chạy", "Tổng Km xe chạy", "Số lần vi phạm hành trình",
			"Tỷ lệ (%) số lượt xe vi phạm", "Số lần vi phạm quá 4 giờ liên tục", "Số lần vi phạm quá 10h/ngày", "Tỷ lệ (%) Số ngày vi phạm so với số ngày hoạt động", "Ghi chú"
		};
		foreach (BC41DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC42DataModel> inputData)
	{
		report_name = "Báo cáo vi phạm truyền dữ liệu theo đơn vị vận tải";
		headers = new List<string> { "#", "Biến số xe", "Loại hình hoạt động", "Số lần truyền dữ liệu không đảm bảo tần suất theo quy định (Có thể xem từng lần)", "Số lần không truyền dữ liệu", "Số lần truyền dữ liệu thiếu thông tin theo quy định", "Tổng thời gian truyền dữ liệu(Giờ,Phút,Giây)", "Đơn vị cung cấp dịch vụ giám sát hành trình", "Ngày", "Ghi chú" };
		foreach (BC42DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC43DataModel> inputData)
	{
		report_name = "Báo cáo chi tiết thời gian lái xe liên tục";
		headers = new List<string>
		{
			"STT", "Biển kiểm soát", "Ngày", "Họ tên", "Giấy phép lái xe", "Bắt đầu", "Kết thúc", "Thời gian", "Bắt đầu", "Kết thúc",
			"Bắt đầu", "Kết thúc", "Quãng đường (Km)", "Lịch sử hành trình"
		};
		headers_mobile = new List<string>
		{
			"STT", "Biển kiểm soát", "Ngày", "Họ tên", "Giấy phép lái xe", "Thời gian lái xe bắt đầu", "Thời gian lái xe kết thúc", "Thời gian", "Tọa độ bắt đầu", "Tọa độ kết thúc",
			"Địa điểm bắt đầu", "Địa điểm kết thúc", "Quãng đường (Km)", "Lịch sử hành trình"
		};
		foreach (BC43DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC44DataModel> inputData)
	{
		report_name = "Báo cáo chi tiết thời gian lái xe trong ngày";
		headers = new List<string>
		{
			"STT", "Họ tên lái xe", "Giấy phép lái xe", "Biển kiểm soát", "Ngày", "Bắt đầu", "Kết thúc", "Thời gian", "Còn lại", "Bắt đầu",
			"Kết thúc", "Bắt đầu", "Kết thúc"
		};
		foreach (BC44DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC45DataModel> inputData)
	{
		report_name = "Báo cáo chi tiết thời gian lái xe trong tuần";
		headers = new List<string>
		{
			"STT", "Biển số xe", "Họ tên lái xe", "Giấy phép lái xe", "Bắt đầu", "Kết thúc", "Thời gian", "Còn lại", "Bắt đầu", "Kết thúc",
			"Bắt đầu", "Kết thúc", "Quãng đường", "Số ngày hoạt động"
		};
		foreach (BC45DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC46DataModel> inputData)
	{
		report_name = "Báo cáo cảnh báo lỗi camera";
		headers = new List<string>
		{
			"STT", "Tài khoản", "Biển số", "ID thiết bị", "Loại thiết bị", "Đại lý", "Loại lỗi", "Tên lỗi", "Thời gian bắt đầu", "Thời gian kết thúc",
			"Tên Box"
		};
		foreach (BC46DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(Dictionary<string, List<BC47DataModel>> inputData)
	{
		report_name = "Báo cáo ra vào địa điểm";
		headers = new List<string> { "#", "Phương Tiện", "Thời Điểm Vào", "Thời Điêm Ra", "Tên Địa Điểm", "Thời Gian Trong Điểm", "Lộ Trình" };
		foreach (KeyValuePair<string, List<BC47DataModel>> point in inputData)
		{
			List<List<string>> listvalues = point.Value.Select((BC47DataModel x) => x.ConvertPropertiesToStringList()).ToList();
			map_data.Add(point.Key, listvalues);
		}
	}

	public ReportTemplate(List<BC48DataModel> inputData)
	{
		report_name = "Báo cáo qua trạm thu phí";
		headers = new List<string> { "Biển số xe", "Thời gian bắt đầu", "Địa điểm bắt đầu", "Thời gian kết thúc", "Địa điểm kết thúc", "Trạng thái", "Tổng thời gian", "Lộ trình" };
		foreach (BC48DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC23DataModel> inputData)
	{
		report_name = "Báo cáo hình ảnh";
		headers = new List<string> { "TT", "Biến số xe", "Thời gian chụp", "Tọa độ chụp", "Vận tốc", "Họ tên lái xe", "Số GPLX", "Kênh chụp", "Địa điểm chụp", "Ảnh tĩnh hoặc link ảnh" };
		foreach (BC23DataModel point in inputData)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			data.Add(listvalues);
		}
	}

	public ReportTemplate(List<BC35DataModel> inputData, List<BC35SummaryModel> summaryModels)
	{
		report_name = "Báo cáo trạm thu phí";
		headers = new List<string>
		{
			"#", "Biển Số Xe", "Loại Trạm", "Trạm Thu Phí", "Tuyến Thu Phí", "Loại hình vận tải", "Loại 1", "Loai 2", "Loại 3", "Loại 4",
			"Loại 5", "Thời Gian Vào", "Thời Gian Ra", "Mô Tả"
		};
		summary_headers = new List<string> { "Biển Số Xe", "Khoảng Thời Gian", "Tổng Số Tiền Phí", "Số lần qua trạm thu phí", "Tổng Quãng Đường Di Chuyển", "Tổng thời gian lỗi GPRS" };
		foreach (BC35DataModel point2 in inputData)
		{
			List<string> listvalues2 = point2.ConvertPropertiesToStringList();
			data.Add(listvalues2);
		}
		foreach (BC35SummaryModel point in summaryModels)
		{
			List<string> listvalues = point.ConvertPropertiesToStringList();
			summary_data.Add(listvalues);
		}
	}
}
