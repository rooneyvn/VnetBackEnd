namespace VNET_REPORT_APIS.Models.Others;

public class LastDataModel
{
	public long Id { get; set; }

	public long TimestampUTC { get; set; }

	public long TimestampUpdateUTC { get; set; }

	public double TodayDistance { get; set; }

	public double TodayDriving { get; set; }

	public double TodayMoving { get; set; }

	public double TodayStopped { get; set; }

	public double TodayEngineOn { get; set; }

	public double TodayEngineOnStop { get; set; }

	public double StatusDuration { get; set; }

	public double Mileage { get; set; }

	public GeofenceModel Geofence { get; set; } = new GeofenceModel();


	public TollStationModel TollStation { get; set; } = new TollStationModel();


	public long StartEngineOnStopTS { get; set; }

	public long StartStatusTS { get; set; }

	public LastDataModel()
	{
		Geofence = new GeofenceModel();
		TollStation = new TollStationModel();
	}

	public void ResetSummaryToday()
	{
		TodayStopped = 0.0;
		TodayDistance = 0.0;
		TodayDriving = 0.0;
		TodayMoving = 0.0;
		TodayEngineOn = 0.0;
		TodayEngineOnStop = 0.0;
	}
}
