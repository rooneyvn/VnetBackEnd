using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using MySqlConnector;

namespace VNET_REPORT_APIS.Models;

public class VitriotoDriver
{
	public long Id { get; set; }

	public string Username { get; set; } = string.Empty;


	public string Name { get; set; } = string.Empty;


	public string Phone { get; set; } = string.Empty;


	public string DriverCode { get; set; } = string.Empty;


	public DateTime? CreatedAt { get; set; }

	public string LicenseNumber { get; set; } = string.Empty;


	public string CreatedBy { get; set; } = string.Empty;


	public string ModifiedBy { get; set; } = string.Empty;


	public string Description { get; set; } = string.Empty;


	public string PlaceOfIssue { get; set; } = string.Empty;


	public string TypeOfDegree { get; set; } = string.Empty;


	public VitriotoDriver()
	{
	}

	public VitriotoDriver(MySqlDataReader data)
	{
		Id = Convert.ToInt64(((DbDataReader)(object)data)["id"]);
		Username = (((DbDataReader)(object)data).IsDBNull("username") ? string.Empty : data.GetString("username").Trim());
		Name = (((DbDataReader)(object)data).IsDBNull("drivername") ? string.Empty : data.GetString("drivername").Trim());
		Phone = (((DbDataReader)(object)data).IsDBNull("driverphone") ? string.Empty : data.GetString("driverphone").Trim());
		DriverCode = (((DbDataReader)(object)data).IsDBNull("drivercode") ? string.Empty : data.GetString("drivercode").Trim());
		CreatedAt = (((DbDataReader)(object)data).IsDBNull("createdate") ? null : new DateTime?(data.GetDateTime("createdate")));
		LicenseNumber = (((DbDataReader)(object)data).IsDBNull("licensenumber") ? string.Empty : data.GetString("licensenumber").Trim());
		Description = (((DbDataReader)(object)data).IsDBNull("description") ? string.Empty : data.GetString("description").Trim());
	}

	public static VitriotoDriver? GetDriverByDriverCode(string driver_code)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected O, but got Unknown
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string cmd = "SELECT * FROM tbl_drivers WHERE drivercode = @code LIMIT 1;";
			MySqlCommand command = new MySqlCommand(cmd, connection);
			command.Parameters.AddWithValue("@code", (object)driver_code);
			MySqlDataReader data = command.ExecuteReader();
			try
			{
				if (((DbDataReader)(object)data).Read())
				{
					return new VitriotoDriver(data);
				}
			}
			finally
			{
				((IDisposable)data)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
		return new VitriotoDriver();
	}

	public static List<VitriotoDriver> GetDriverByUsername(string username)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		List<VitriotoDriver> drivers = new List<VitriotoDriver>();
		List<long> device_ids = VitriotoUser.GetDeviceIds(username);
		MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)connection).Open();
			string str_device_ids = string.Join(",", device_ids);
			string query = $"SELECT * FROM tbl_drivers a WHERE drivercode != '' and drivercode is not null and device_id IN ({str_device_ids});";
			MySqlCommand command = new MySqlCommand(query, connection);
			MySqlDataReader reader = command.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)reader).Read())
				{
					VitriotoDriver driver = new VitriotoDriver(reader);
					drivers.Add(driver);
				}
				return drivers;
			}
			finally
			{
				((IDisposable)reader)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)connection)?.Dispose();
		}
	}
}
