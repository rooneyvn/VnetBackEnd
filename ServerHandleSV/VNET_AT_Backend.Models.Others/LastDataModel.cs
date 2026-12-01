using System;

namespace VNET_AT_Backend.Models.Others;

public class LastDataModel
{
	public long Id { get; set; }

	public long TimestampUTC { get; set; }

	public long TimestampUpdateUTC { get; set; }

	public double TodayDistance { get; set; }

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

	public int NumberOfStopTime { get; set; }

	public bool IsRecordedSpeedViolation { get; set; }

	public long StartSpeedViolationTS { get; set; }

	public int NumberOfSpeedViolations { get; set; }

	public DateTime? LastRecalculateTodayStats { get; set; }

	public LastDataModel()
	{
		Geofence = new GeofenceModel();
		TollStation = new TollStationModel();
	}

	public void ResetSummaryToday()
	{
		TodayStopped = 0.0;
		TodayDistance = 0.0;
		TodayMoving = 0.0;
		TodayEngineOn = 0.0;
		TodayEngineOnStop = 0.0;
		NumberOfStopTime = 0;
		NumberOfSpeedViolations = 0;
	}

	public LastDataModel Clone()
	{
		LastDataModel clone = (LastDataModel)MemberwiseClone();
		clone.Geofence = Geofence.Clone();
		clone.TollStation = TollStation.Clone();
		return clone;
	}
}
