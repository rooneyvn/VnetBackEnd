using System;
using System.Collections.Generic;
using System.Data;
using MySqlConnector;

namespace VNET_AT_Backend.Models.Vitrioto;

public class DeviceType
{
	public int id { get; set; }

	public string name { get; set; } = string.Empty;


	public string protocol { get; set; } = string.Empty;


	public double maxvolt { get; set; } = 6.0;


	public int maxad { get; set; } = 1023;


	public string user_update { get; set; } = string.Empty;


	public DateTime? date_update { get; set; }

	public string compliance_device_number { get; set; } = string.Empty;


	public string manufacturer { get; set; } = string.Empty;


	public int number_of_device { get; set; }

	public DeviceType()
	{
	}

	public DeviceType(MySqlDataReader data)
	{
		id = data.GetInt32("id");
		name = (data.IsDBNull("name") ? string.Empty : data.GetString("name"));
		protocol = (data.IsDBNull("protocol") ? string.Empty : data.GetString("protocol"));
		maxvolt = (data.IsDBNull("maxvolt") ? 6.0 : data.GetDouble("maxvolt"));
		maxad = (data.IsDBNull("maxad") ? 1023 : data.GetInt32("maxad"));
		user_update = (data.IsDBNull("user_update") ? string.Empty : data.GetString("user_update"));
		date_update = (data.IsDBNull("date_update") ? null : new DateTime?(data.GetDateTime("date_update")));
		compliance_device_number = (data.IsDBNull("compliance_device_number") ? string.Empty : data.GetString("compliance_device_number"));
		manufacturer = (data.IsDBNull("manufacturer") ? string.Empty : data.GetString("manufacturer"));
	}

	public static Dictionary<int, DeviceType> GetAllDict()
	{
		Dictionary<int, DeviceType> rs = new Dictionary<int, DeviceType>();
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		using MySqlCommand command = new MySqlCommand("SELECT * FROM tbl_dev_type", connection);
		using MySqlDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			DeviceType deviceType = new DeviceType(reader);
			rs[deviceType.id] = deviceType;
		}
		return rs;
	}
}
