using System.Collections.Generic;
using System.Linq;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Models.DeviceData;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

public class BC35DataModel : ReportDataModelAbstract
{
	public int No { get; set; }

	public string NumberPlate { get; set; } = string.Empty;


	public string TypeTollStation { get; set; } = string.Empty;


	public string TollStation { get; set; } = string.Empty;


	public string RoadName { get; set; } = string.Empty;


	public string TypeOfTransport { get; set; } = string.Empty;


	public int? Price1 { get; set; }

	public int? Price2 { get; set; }

	public int? Price3 { get; set; }

	public int? Price4 { get; set; }

	public int? Price5 { get; set; }

	public string TimeIn { get; set; } = string.Empty;


	public string TimeOut { get; set; } = string.Empty;


	public string Description { get; set; }

	public BC35DataModel(int no, DeviceInfo deviceInfo, List<ZData> zdatas, TollStation? tollStationStart, TollStation? tollStationEnd, List<TollPrice> tollPrices)
	{
		bool isHavingIn = tollStationStart != null;
		bool isHavingOut = tollStationEnd != null;
		No = no;
		NumberPlate = deviceInfo.NumberPlate;
		TollStation tollStation = new TollStation();
		tollStation = ((!isHavingIn) ? tollStationEnd : tollStationStart);
		if (tollStation.StationType == "standard")
		{
			TypeTollStation = "Tiêu Chuẩn";
		}
		if (tollStation.StationType == "highway")
		{
			TypeTollStation = "Cao Tốc";
		}
		TollStation = tollStation.Name;
		if (isHavingIn)
		{
			RoadName = tollStationStart.StationZoneName;
			if (tollStationEnd != null)
			{
				RoadName = RoadName + "->\n" + tollStationEnd.StationZoneName;
			}
		}
		else
		{
			RoadName = tollStationEnd.StationZoneName;
		}
		TypeOfTransport = deviceInfo.TransportType.NameVi;
		int? price = TollStationUtils.getTollPrice(deviceInfo.TransportType.TollStationType, tollPrices);
		if (deviceInfo.TransportType.TollStationType == 1)
		{
			Price1 = price;
		}
		if (deviceInfo.TransportType.TollStationType == 2)
		{
			Price2 = price;
		}
		if (deviceInfo.TransportType.TollStationType == 3)
		{
			Price3 = price;
		}
		if (deviceInfo.TransportType.TollStationType == 4)
		{
			Price4 = price;
		}
		if (deviceInfo.TransportType.TollStationType == 5)
		{
			Price5 = price;
		}
		if (tollStation.StationZoneType == "default")
		{
			TimeIn = zdatas.First().timestamp.ToString("dd/MM/yyyy HH:mm:ss");
			TimeOut = zdatas.Last().timestamp.ToString("dd/MM/yyyy HH:mm:ss");
		}
		else
		{
			if (isHavingIn)
			{
				TimeIn = zdatas.First().timestamp.ToString("dd/MM/yyyy HH:mm:ss");
			}
			if (isHavingOut)
			{
				TimeOut = zdatas.Last().timestamp.ToString("dd/MM/yyyy HH:mm:ss");
			}
		}
		Description = tollStation.Description;
	}

	public int GetTotalPrice()
	{
		return Price1.GetValueOrDefault() + Price2.GetValueOrDefault() + Price3.GetValueOrDefault() + Price4.GetValueOrDefault() + Price5.GetValueOrDefault();
	}
}
