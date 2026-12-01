using System;
using System.Data.Common;
using MySqlConnector;

namespace VNET_REPORT_APIS.Models.DeviceData;

public class TollPrice
{
	public int StationId { get; set; }

	public int Price { get; set; }

	public int TollStationType { get; set; }

	public TollPrice(MySqlDataReader data)
	{
		try
		{
			StationId = ((!((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("station_id"))) ? data.GetInt32("station_id") : 0);
			Price = ((!((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("price"))) ? data.GetInt32("price") : 0);
			TollStationType = ((!((DbDataReader)(object)data).IsDBNull(((DbDataReader)(object)data).GetOrdinal("toll_station_type"))) ? data.GetInt32("toll_station_type") : 0);
		}
		catch (Exception ex)
		{
			Program.WriteError("Parse TollPrice error with message: " + ex.Message);
		}
	}
}
