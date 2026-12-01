using System;
using System.Collections.Generic;
using MySqlConnector;
using VNET_AT_Backend.Ultils.Helpers;

namespace VNET_AT_Backend.Main;

public static class DriverRfidCache
{
	private static volatile Dictionary<string, string> driver_names_by_code = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static int Count => driver_names_by_code.Count;

	public static void LoadFromDB()
	{
		try
		{
			List<(string, string)> rows = new List<(string, string)>();
			using (MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
			{
				connection.Open();
				string cmd = "SELECT drivercode, drivername FROM tbl_drivers WHERE drivercode IS NOT NULL AND drivercode <> '';";
				using MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
				while (data.Read())
				{
					string name = (data.IsDBNull("drivername") ? string.Empty : data.GetString("drivername"));
					rows.Add((data.GetString("drivercode"), name));
				}
			}
			int duplicated = ReplaceAll(rows);
			if (duplicated > 0)
			{
				Logger.PrintLog("DriverRfidCache: " + duplicated + " duplicated drivercode in tbl_drivers, the last row wins", ConsoleColor.Yellow);
			}
			Console.WriteLine("DriverRfidCache.LoadFromDB done with total " + Count + " drivers");
		}
		catch (Exception ex)
		{
			Logger.PrintError("DriverRfidCache.LoadFromDB error (keep previous cache with " + Count + " drivers): " + ex.Message);
		}
	}

	public static int ReplaceAll(IEnumerable<(string code, string name)> rows)
	{
		Dictionary<string, string> next = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		int duplicated = 0;
		foreach (var row in rows)
		{
			string code = row.code;
			string name = row.name;
			string key = (code ?? string.Empty).Trim();
			if (key.Length != 0)
			{
				if (next.ContainsKey(key))
				{
					duplicated++;
				}
				next[key] = (name ?? string.Empty).Trim();
			}
		}
		driver_names_by_code = next;
		return duplicated;
	}

	public static bool TryGetDriverName(string tag, out string name)
	{
		name = string.Empty;
		string key = (tag ?? string.Empty).Trim();
		if (key.Length == 0 || !driver_names_by_code.TryGetValue(key, out string found))
		{
			return false;
		}
		name = found;
		return true;
	}
}
