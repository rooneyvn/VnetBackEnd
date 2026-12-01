using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using VNET_REPORT_APIS.Models.Common;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models.ReportModel;

[BsonIgnoreExtraElements]
public class BC26DataModel : ReportDataModelAbstract
{
	public long device_id { get; set; }

	public DateTime report_date { get; set; }

	public int No { get; set; }

	public string LicensePlate { get; set; }

	public string DateTimeSearch { get; set; }

	public double TotalDistance { get; set; }

	public TimeSpan TotalTimeEngine { get; set; } = TimeSpan.Zero;


	public string SensorName { get; set; }

	public double FirstFuel { get; set; }

	public double LastFuel { get; set; }

	public double FuelConsumption { get; set; }

	public double FillFuel { get; set; }

	public double DischargeFuel { get; set; }

	public double FuelConsumptionStandard { get; set; }

	public string LinkRouter { get; set; } = string.Empty;


	public string LinkChart { get; set; } = string.Empty;


	public BC26DataModel(string date, List<ZData> zdatas, List<Sensor> sensors, int Number, DeviceInfo device, DateTime from, DateTime to, List<VitriotoLocation> locations, bool isDelete = false)
	{
		device_id = device.Id;
		report_date = DateTime.ParseExact(date, "dd-MM-yyyy", CultureInfo.InvariantCulture);
		if (zdatas.Count < 2)
		{
			setValid(valid: false);
			return;
		}
		setValid(valid: true);
		try
		{
			No = Number;
			DateTimeSearch = date;
			TotalDistance = MF.CalcTotalDistance(zdatas, device.ParamDistance, isDelete);
			LicensePlate = device.NumberPlate;
			if (sensors.Count > 0)
			{
				zdatas = FuelUtils.ProcessNullValueFuel(zdatas, sensors[0], from, to);
				Sensor firstSensor = sensors.First();
				zdatas = FuelUtils.ProcessNullValueFuel(zdatas, firstSensor, from, to);
				ZData first = zdatas.First();
				ZData last = zdatas.Last();
				SensorName = firstSensor.Name;
				FirstFuel = MF.GetFuelByLinearInterpolation(first, firstSensor);
				LastFuel = MF.GetFuelByLinearInterpolation(last, firstSensor);
				List<FuelChangeData> fuelChangeData = FuelUtils.ProcessFuelChangeData(zdatas, firstSensor, locations);
				FillFuel = fuelChangeData.Where((FuelChangeData x) => x.ChangeFuelNumber > 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
				DischargeFuel = fuelChangeData.Where((FuelChangeData x) => x.ChangeFuelNumber < 0.0).Sum((FuelChangeData x) => x.ChangeFuelNumber);
			}
			else
			{
				setValid(valid: false);
			}
			FuelConsumption = FirstFuel + FillFuel - (LastFuel + Math.Abs(DischargeFuel));
			FuelConsumption = ((FuelConsumption < 0.0) ? 0.0 : FuelConsumption);
			if (TotalDistance != 0.0)
			{
				FuelConsumptionStandard = FuelConsumption / TotalDistance * 100.0;
			}
			for (int i = 0; i < zdatas.Count - 1; i++)
			{
				if (zdatas[i].input10 == 1)
				{
					TotalTimeEngine += zdatas[i + 1].timestamp - zdatas[i].timestamp;
				}
			}
		}
		catch (Exception ex)
		{
			Program.WriteError("new BC26DataModel() for deviceId " + zdatas.First().device_id + " error " + ex.Message);
			setValid(valid: false);
		}
	}

	public static long DeleteFromToForDevices(IEnumerable<long> deviceIds, DateTime from, DateTime to)
	{
		IList<long> idList = (deviceIds as IList<long>) ?? deviceIds.ToList();
		if (idList.Count == 0)
		{
			return 0L;
		}
		IMongoCollection<BC26DataModel> collection = Program.mongoDb.GetCollection<BC26DataModel>("tbl_bc26_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC26DataModel> filter = Builders<BC26DataModel>.Filter.And(new FilterDefinition<BC26DataModel>[3]
		{
			Builders<BC26DataModel>.Filter.In<long>((Expression<Func<BC26DataModel, long>>)((BC26DataModel a) => a.device_id), (IEnumerable<long>)idList),
			Builders<BC26DataModel>.Filter.Gte<DateTime>((Expression<Func<BC26DataModel, DateTime>>)((BC26DataModel a) => a.report_date), from),
			Builders<BC26DataModel>.Filter.Lt<DateTime>((Expression<Func<BC26DataModel, DateTime>>)((BC26DataModel a) => a.report_date), to)
		});
		return collection.DeleteMany(filter, default(CancellationToken)).DeletedCount;
	}

	public static Dictionary<string, BC26DataModel> GetFromToByDevice(DeviceInfo device, DateTime from, DateTime to)
	{
		Dictionary<string, BC26DataModel> reports = new Dictionary<string, BC26DataModel>();
		IMongoCollection<BC26DataModel> collection = Program.mongoDb.GetCollection<BC26DataModel>("tbl_bc26_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC26DataModel> filter = Builders<BC26DataModel>.Filter.And(new FilterDefinition<BC26DataModel>[3]
		{
			Builders<BC26DataModel>.Filter.Eq<long>((Expression<Func<BC26DataModel, long>>)((BC26DataModel a) => a.device_id), device.Id),
			Builders<BC26DataModel>.Filter.Gte<DateTime>((Expression<Func<BC26DataModel, DateTime>>)((BC26DataModel a) => a.report_date), from),
			Builders<BC26DataModel>.Filter.Lt<DateTime>((Expression<Func<BC26DataModel, DateTime>>)((BC26DataModel a) => a.report_date), to)
		});
		List<BC26DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC26DataModel>((IAsyncCursorSource<BC26DataModel>)(object)IMongoCollectionExtensions.Find<BC26DataModel>(collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC26DataModel report in listReports)
		{
			reports[report.report_date.ToString("dd-MM-yyyy")] = report;
		}
		return reports;
	}

	public static Dictionary<long, Dictionary<DateTime, BC26DataModel>> GetFromTo(DateTime from, DateTime to)
	{
		Dictionary<long, Dictionary<DateTime, BC26DataModel>> reports = new Dictionary<long, Dictionary<DateTime, BC26DataModel>>();
		IMongoCollection<BC26DataModel> collection = Program.mongoDb.GetCollection<BC26DataModel>("tbl_bc26_date_reports", (MongoCollectionSettings)null);
		FilterDefinition<BC26DataModel> filter = Builders<BC26DataModel>.Filter.And(new FilterDefinition<BC26DataModel>[2]
		{
			Builders<BC26DataModel>.Filter.Gte<DateTime>((Expression<Func<BC26DataModel, DateTime>>)((BC26DataModel a) => a.report_date), from.Date),
			Builders<BC26DataModel>.Filter.Lt<DateTime>((Expression<Func<BC26DataModel, DateTime>>)((BC26DataModel a) => a.report_date), to.Date)
		});
		List<BC26DataModel> listReports = IAsyncCursorSourceExtensions.ToList<BC26DataModel>((IAsyncCursorSource<BC26DataModel>)(object)IMongoCollectionExtensions.Find<BC26DataModel>(collection, filter, (FindOptions)null), default(CancellationToken));
		foreach (BC26DataModel report in listReports)
		{
			if (!reports.ContainsKey(report.device_id))
			{
				reports[report.device_id] = new Dictionary<DateTime, BC26DataModel>();
			}
			reports[report.device_id][report.report_date] = report;
		}
		return reports;
	}
}
