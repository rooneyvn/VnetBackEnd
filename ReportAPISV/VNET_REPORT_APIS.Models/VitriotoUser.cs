using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using MySqlConnector;
using Newtonsoft.Json;
using VNET_REPORT_APIS.Utils;

namespace VNET_REPORT_APIS.Models;

public class VitriotoUser
{
	public List<string>? permissions { get; set; } = new List<string>();


	public string username { get; set; } = string.Empty;


	public string pass { get; set; } = string.Empty;


	public string name { get; set; } = string.Empty;


	public bool active { get; set; }

	public int groupid { get; set; }

	public int? roleid { get; set; }

	public string address { get; set; } = string.Empty;


	public string phone { get; set; } = string.Empty;


	public string email { get; set; } = string.Empty;


	public DateTime? createdate { get; set; }

	public string createuser { get; set; } = string.Empty;


	public uint timeout { get; set; } = 30u;


	public string agent { get; set; } = string.Empty;


	public string description { get; set; } = string.Empty;


	public string token { get; set; } = string.Empty;


	public DateTime? token_expired { get; set; }

	public string tax_code { get; set; } = string.Empty;


	public string timezone { get; set; } = string.Empty;


	public string language { get; set; } = string.Empty;


	public string measurement_distance { get; set; } = string.Empty;


	public string measure_volume { get; set; } = string.Empty;


	public string measure_temperature { get; set; } = string.Empty;


	public string measure_weight { get; set; } = string.Empty;


	public string date_format { get; set; } = string.Empty;


	public string time_format { get; set; } = string.Empty;


	public string decimal_separator { get; set; } = string.Empty;


	public string week_first_day { get; set; } = string.Empty;


	public long? total_point { get; set; } = 0L;


	public int? current_point { get; set; } = 0;


	public string page_main { get; set; } = string.Empty;


	public string follow_account { get; set; } = string.Empty;


	public string image { get; set; } = string.Empty;


	public List<long> device_sort { get; set; } = new List<long>();


	public VitriotoUser()
	{
	}

	public VitriotoUser(MySqlDataReader data)
	{
		MySqlDataReader data2 = data;
		try
		{
			username = ((HasColumn("username") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("username"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("username")) : string.Empty);
			pass = ((HasColumn("pass") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("pass"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("pass")) : string.Empty);
			name = ((HasColumn("name") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("name"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("name")) : string.Empty);
			active = HasColumn("active") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("active")) && ((DbDataReader)(object)data2).GetBoolean(((DbDataReader)(object)data2).GetOrdinal("active"));
			groupid = ((HasColumn("groupid") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("groupid"))) ? ((DbDataReader)(object)data2).GetByte(((DbDataReader)(object)data2).GetOrdinal("groupid")) : 0);
			roleid = ((HasColumn("roleid") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("roleid"))) ? new int?(((DbDataReader)(object)data2).GetInt32(((DbDataReader)(object)data2).GetOrdinal("roleid"))) : null);
			address = ((HasColumn("address") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("address"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("address")) : string.Empty);
			phone = ((HasColumn("phone") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("phone"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("phone")) : string.Empty);
			email = ((HasColumn("email") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("email"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("email")) : string.Empty);
			createdate = ((HasColumn("createdate") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("createdate"))) ? new DateTime?(((DbDataReader)(object)data2).GetDateTime(((DbDataReader)(object)data2).GetOrdinal("createdate"))) : null);
			createuser = ((HasColumn("createuser") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("createuser"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("createuser")) : string.Empty);
			timeout = ((HasColumn("timeout") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("timeout"))) ? data2.GetUInt32(((DbDataReader)(object)data2).GetOrdinal("timeout")) : 30u);
			agent = ((HasColumn("agent") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("agent"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("agent")) : string.Empty);
			description = ((HasColumn("description") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("description"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("description")) : string.Empty);
			token = ((HasColumn("token") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("token"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("token")) : string.Empty);
			token_expired = ((HasColumn("token_expired") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("token_expired"))) ? new DateTime?(((DbDataReader)(object)data2).GetDateTime(((DbDataReader)(object)data2).GetOrdinal("token_expired"))) : null);
			tax_code = ((HasColumn("tax_code") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("tax_code"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("tax_code")) : string.Empty);
			timezone = ((HasColumn("timezone") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("timezone"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("timezone")) : string.Empty);
			language = ((HasColumn("language") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("language"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("language")) : string.Empty);
			measurement_distance = ((HasColumn("measurement_distance") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("measurement_distance"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("measurement_distance")) : string.Empty);
			measure_volume = ((HasColumn("measure_volume") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("measure_volume"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("measure_volume")) : string.Empty);
			measure_temperature = ((HasColumn("measure_temperature") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("measure_temperature"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("measure_temperature")) : string.Empty);
			measure_weight = ((HasColumn("measure_weight") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("measure_weight"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("measure_weight")) : string.Empty);
			date_format = ((HasColumn("date_format") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("date_format"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("date_format")) : string.Empty);
			time_format = ((HasColumn("time_format") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("time_format"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("time_format")) : string.Empty);
			decimal_separator = ((HasColumn("decimal_separator") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("decimal_separator"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("decimal_separator")) : string.Empty);
			week_first_day = ((HasColumn("week_first_day") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("week_first_day"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("week_first_day")) : string.Empty);
			total_point = ((HasColumn("total_point") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("total_point"))) ? ((DbDataReader)(object)data2).GetInt64(((DbDataReader)(object)data2).GetOrdinal("total_point")) : 0);
			current_point = ((HasColumn("current_point") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("current_point"))) ? ((DbDataReader)(object)data2).GetInt32(((DbDataReader)(object)data2).GetOrdinal("current_point")) : 0);
			page_main = ((HasColumn("page_main") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("page_main"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("page_main")) : string.Empty);
			follow_account = ((HasColumn("follow_account") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("follow_account"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("follow_account")) : string.Empty);
			image = ((HasColumn("image") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("image"))) ? ((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("image")) : string.Empty);
			device_sort = ((HasColumn("device_sorts") && !((DbDataReader)(object)data2).IsDBNull(((DbDataReader)(object)data2).GetOrdinal("device_sorts"))) ? (JsonConvert.DeserializeObject<List<long>>(((DbDataReader)(object)data2).GetString(((DbDataReader)(object)data2).GetOrdinal("device_sorts"))) ?? new List<long>()) : new List<long>());
		}
		catch (Exception ex)
		{
			throw new Exception("Error initializing VitriotoUser from database: " + ex.Message, ex);
		}
		bool HasColumn(string columnName)
		{
			for (int i = 0; i < ((DbDataReader)(object)data2).FieldCount; i++)
			{
				if (((DbDataReader)(object)data2).GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			return false;
		}
	}

	public static VitriotoUser GetByUsername(string usrname)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Expected O, but got Unknown
		MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)conn).Open();
			MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE username=@username", conn);
			cmd.Parameters.AddWithValue("@username", (object)usrname);
			MySqlDataReader reader = cmd.ExecuteReader();
			if (((DbDataReader)(object)reader).Read())
			{
				return new VitriotoUser(reader);
			}
			throw new Exception("username not found!");
		}
		finally
		{
			((IDisposable)conn)?.Dispose();
		}
	}

	public static VitriotoUser GetAgent(string usrname)
	{
		VitriotoUser user = GetByUsername(usrname);
		if (!string.IsNullOrEmpty(user.agent))
		{
			return GetByUsername(user.agent);
		}
		VitriotoUser parent_user = GetByUsername(user.follow_account);
		if (!string.IsNullOrEmpty(parent_user.agent))
		{
			return GetByUsername(parent_user.agent);
		}
		return new VitriotoUser();
	}

	public static List<VitriotoUser> GetAll()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		List<VitriotoUser> list = new List<VitriotoUser>();
		MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)conn).Open();
			MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_users", conn);
			MySqlDataReader reader = cmd.ExecuteReader();
			while (((DbDataReader)(object)reader).Read())
			{
				list.Add(new VitriotoUser(reader));
			}
			return list;
		}
		finally
		{
			((IDisposable)conn)?.Dispose();
		}
	}

	public static List<VitriotoUser> GetListByGroupId(int group_id)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		List<VitriotoUser> list = new List<VitriotoUser>();
		MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)conn).Open();
			MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE groupid = @groupid;", conn);
			cmd.Parameters.AddWithValue("@groupid", (object)group_id);
			MySqlDataReader reader = cmd.ExecuteReader();
			while (((DbDataReader)(object)reader).Read())
			{
				list.Add(new VitriotoUser(reader));
			}
			return list;
		}
		finally
		{
			((IDisposable)conn)?.Dispose();
		}
	}

	public static List<VitriotoUser> GetChildUser(string username)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected O, but got Unknown
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Expected O, but got Unknown
		VitriotoUser currentUser = GetByUsername(username);
		Dictionary<string, VitriotoUser> childUsers = new Dictionary<string, VitriotoUser>();
		MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)conn).Open();
			MySqlCommand cmd;
			if (currentUser.groupid <= 3)
			{
				cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE agent = @username;", conn);
				cmd.Parameters.AddWithValue("@username", (object)username);
			}
			else
			{
				cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE follow_account = @username;", conn);
				cmd.Parameters.AddWithValue("@username", (object)username);
			}
			MySqlDataReader reader2 = cmd.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)reader2).Read())
				{
					VitriotoUser user2 = new VitriotoUser(reader2);
					childUsers[user2.username] = user2;
				}
			}
			finally
			{
				((IDisposable)reader2)?.Dispose();
			}
			if (currentUser.groupid <= 3 && childUsers.Count > 0)
			{
				List<string> subUsernames = childUsers.Keys.ToList();
				string placeholders = string.Join(",", subUsernames.Select((string u, int i) => $"@usr{i}"));
				cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE follow_account IN (" + placeholders + ");", conn);
				((DbParameterCollection)(object)cmd.Parameters).Clear();
				for (int j = 0; j < subUsernames.Count; j++)
				{
					cmd.Parameters.AddWithValue($"@usr{j}", (object)subUsernames[j]);
				}
				MySqlDataReader reader = cmd.ExecuteReader();
				try
				{
					while (((DbDataReader)(object)reader).Read())
					{
						VitriotoUser user = new VitriotoUser(reader);
						childUsers[user.username] = user;
					}
				}
				finally
				{
					((IDisposable)reader)?.Dispose();
				}
			}
			return childUsers.Values.ToList();
		}
		finally
		{
			((IDisposable)conn)?.Dispose();
		}
	}

	public static List<long> GetDeviceIds(string username)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Expected O, but got Unknown
		List<long> list = new List<long>();
		List<VitriotoUser> childs = GetChildUser(username);
		List<string> usernames = childs.Select((VitriotoUser a) => a.username).Distinct().ToList();
		if (!usernames.Contains(username))
		{
			usernames.Add(username);
		}
		MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		try
		{
			((DbConnection)(object)conn).Open();
			string query = "SELECT deviceid FROM tbl_subuserdevices WHERE username IN (" + string.Join(",", usernames.Select((string a) => "'" + a + "'")) + ")";
			MySqlCommand cmd = new MySqlCommand(query, conn);
			MySqlDataReader reader2 = cmd.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)reader2).Read())
				{
					int device_id2 = reader2.GetInt32("deviceid");
					if (!list.Contains(device_id2))
					{
						list.Add(device_id2);
					}
				}
			}
			finally
			{
				((IDisposable)reader2)?.Dispose();
			}
			((DbCommand)(object)cmd).CommandText = "SELECT id FROM tbl_devices WHERE username IN (" + string.Join(",", usernames.Select((string a) => "'" + a + "'")) + ")";
			MySqlDataReader reader = cmd.ExecuteReader();
			try
			{
				while (((DbDataReader)(object)reader).Read())
				{
					int device_id = reader.GetInt32("id");
					if (!list.Contains(device_id))
					{
						list.Add(device_id);
					}
				}
				return list;
			}
			finally
			{
				((IDisposable)reader)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)conn)?.Dispose();
		}
	}

	public static string GenerateToken(string username, string roleId)
	{
		string payload = $"{username}@{DateTime.Now:yyyy/MM/dd HH:mm:ss}@{roleId}";
		string base64 = MF.Base64Encode(payload);
		return AES.EncryptAndEncode(base64).ToLower();
	}

	public static string ParseToken(string token)
	{
		token = token.Replace("Bearer ", "");
		string plantText = AES.DecodeAndDecrypt(token);
		return MF.Base64Decode(plantText);
	}

	public static string GetUsernameFromToken(string token)
	{
		token = token.Replace("Bearer ", "");
		string plantText = AES.DecodeAndDecrypt(token);
		string info = MF.Base64Decode(plantText);
		return info.Split("@")[0];
	}

	public bool HasExpiredToken(string token)
	{
		DateTime now = DateTime.Now;
		try
		{
			string tk = ParseToken(token);
			if (tk.Contains("@"))
			{
				string time = tk.Split("@")[1];
				if (now <= DateTime.ParseExact(time, "yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture).AddDays(3.0))
				{
					return false;
				}
			}
		}
		catch
		{
		}
		return true;
	}

	public static List<DeviceInfo> sortDeviceByUsernameDeviceSort(string username, List<DeviceInfo> listDevice)
	{
		VitriotoUser user = GetByUsername(username);
		if (user == null || user.device_sort == null || user.device_sort.Count == 0)
		{
			return listDevice.OrderBy((DeviceInfo x) => x.Name).ToList();
		}
		List<long> ruleSortDevice = user.device_sort;
		Dictionary<long, int> orderIndex = new Dictionary<long, int>();
		for (int i = 0; i < ruleSortDevice.Count; i++)
		{
			if (!orderIndex.ContainsKey(ruleSortDevice[i]))
			{
				orderIndex[ruleSortDevice[i]] = i;
			}
		}
		int value;
		return (from x in listDevice
			orderby (!orderIndex.ContainsKey(x.Id)) ? 1 : 0, orderIndex.TryGetValue(x.Id, out value) ? value : int.MaxValue, x.Name
			select x).ToList();
	}
}
