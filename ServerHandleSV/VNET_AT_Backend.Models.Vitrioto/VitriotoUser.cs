using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MySqlConnector;
using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Models.Vitrioto;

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


	public VitriotoUser()
	{
	}

	public VitriotoUser(MySqlDataReader data)
	{
		MySqlDataReader data2 = data;
		try
		{
			username = ((HasColumn("username") && !data2.IsDBNull(data2.GetOrdinal("username"))) ? data2.GetString(data2.GetOrdinal("username")) : string.Empty);
			pass = ((HasColumn("pass") && !data2.IsDBNull(data2.GetOrdinal("pass"))) ? data2.GetString(data2.GetOrdinal("pass")) : string.Empty);
			name = ((HasColumn("name") && !data2.IsDBNull(data2.GetOrdinal("name"))) ? data2.GetString(data2.GetOrdinal("name")) : string.Empty);
			active = HasColumn("active") && !data2.IsDBNull(data2.GetOrdinal("active")) && data2.GetBoolean(data2.GetOrdinal("active"));
			groupid = ((HasColumn("groupid") && !data2.IsDBNull(data2.GetOrdinal("groupid"))) ? data2.GetByte(data2.GetOrdinal("groupid")) : 0);
			roleid = ((HasColumn("roleid") && !data2.IsDBNull(data2.GetOrdinal("roleid"))) ? new int?(data2.GetInt32(data2.GetOrdinal("roleid"))) : null);
			address = ((HasColumn("address") && !data2.IsDBNull(data2.GetOrdinal("address"))) ? data2.GetString(data2.GetOrdinal("address")) : string.Empty);
			phone = ((HasColumn("phone") && !data2.IsDBNull(data2.GetOrdinal("phone"))) ? data2.GetString(data2.GetOrdinal("phone")) : string.Empty);
			email = ((HasColumn("email") && !data2.IsDBNull(data2.GetOrdinal("email"))) ? data2.GetString(data2.GetOrdinal("email")) : string.Empty);
			createdate = ((HasColumn("createdate") && !data2.IsDBNull(data2.GetOrdinal("createdate"))) ? new DateTime?(data2.GetDateTime(data2.GetOrdinal("createdate"))) : null);
			createuser = ((HasColumn("createuser") && !data2.IsDBNull(data2.GetOrdinal("createuser"))) ? data2.GetString(data2.GetOrdinal("createuser")) : string.Empty);
			timeout = ((HasColumn("timeout") && !data2.IsDBNull(data2.GetOrdinal("timeout"))) ? data2.GetUInt32(data2.GetOrdinal("timeout")) : 30u);
			agent = ((HasColumn("agent") && !data2.IsDBNull(data2.GetOrdinal("agent"))) ? data2.GetString(data2.GetOrdinal("agent")) : string.Empty);
			description = ((HasColumn("description") && !data2.IsDBNull(data2.GetOrdinal("description"))) ? data2.GetString(data2.GetOrdinal("description")) : string.Empty);
			token = ((HasColumn("token") && !data2.IsDBNull(data2.GetOrdinal("token"))) ? data2.GetString(data2.GetOrdinal("token")) : string.Empty);
			token_expired = ((HasColumn("token_expired") && !data2.IsDBNull(data2.GetOrdinal("token_expired"))) ? new DateTime?(data2.GetDateTime(data2.GetOrdinal("token_expired"))) : null);
			tax_code = ((HasColumn("tax_code") && !data2.IsDBNull(data2.GetOrdinal("tax_code"))) ? data2.GetString(data2.GetOrdinal("tax_code")) : string.Empty);
			timezone = ((HasColumn("timezone") && !data2.IsDBNull(data2.GetOrdinal("timezone"))) ? data2.GetString(data2.GetOrdinal("timezone")) : string.Empty);
			language = ((HasColumn("language") && !data2.IsDBNull(data2.GetOrdinal("language"))) ? data2.GetString(data2.GetOrdinal("language")) : string.Empty);
			measurement_distance = ((HasColumn("measurement_distance") && !data2.IsDBNull(data2.GetOrdinal("measurement_distance"))) ? data2.GetString(data2.GetOrdinal("measurement_distance")) : string.Empty);
			measure_volume = ((HasColumn("measure_volume") && !data2.IsDBNull(data2.GetOrdinal("measure_volume"))) ? data2.GetString(data2.GetOrdinal("measure_volume")) : string.Empty);
			measure_temperature = ((HasColumn("measure_temperature") && !data2.IsDBNull(data2.GetOrdinal("measure_temperature"))) ? data2.GetString(data2.GetOrdinal("measure_temperature")) : string.Empty);
			measure_weight = ((HasColumn("measure_weight") && !data2.IsDBNull(data2.GetOrdinal("measure_weight"))) ? data2.GetString(data2.GetOrdinal("measure_weight")) : string.Empty);
			date_format = ((HasColumn("date_format") && !data2.IsDBNull(data2.GetOrdinal("date_format"))) ? data2.GetString(data2.GetOrdinal("date_format")) : string.Empty);
			time_format = ((HasColumn("time_format") && !data2.IsDBNull(data2.GetOrdinal("time_format"))) ? data2.GetString(data2.GetOrdinal("time_format")) : string.Empty);
			decimal_separator = ((HasColumn("decimal_separator") && !data2.IsDBNull(data2.GetOrdinal("decimal_separator"))) ? data2.GetString(data2.GetOrdinal("decimal_separator")) : string.Empty);
			week_first_day = ((HasColumn("week_first_day") && !data2.IsDBNull(data2.GetOrdinal("week_first_day"))) ? data2.GetString(data2.GetOrdinal("week_first_day")) : string.Empty);
			total_point = ((HasColumn("total_point") && !data2.IsDBNull(data2.GetOrdinal("total_point"))) ? data2.GetInt64(data2.GetOrdinal("total_point")) : 0);
			current_point = ((HasColumn("current_point") && !data2.IsDBNull(data2.GetOrdinal("current_point"))) ? data2.GetInt32(data2.GetOrdinal("current_point")) : 0);
			page_main = ((HasColumn("page_main") && !data2.IsDBNull(data2.GetOrdinal("page_main"))) ? data2.GetString(data2.GetOrdinal("page_main")) : string.Empty);
			follow_account = ((HasColumn("follow_account") && !data2.IsDBNull(data2.GetOrdinal("follow_account"))) ? data2.GetString(data2.GetOrdinal("follow_account")) : string.Empty);
			image = ((HasColumn("image") && !data2.IsDBNull(data2.GetOrdinal("image"))) ? data2.GetString(data2.GetOrdinal("image")) : string.Empty);
		}
		catch (Exception ex)
		{
			throw new Exception("Error initializing VitriotoUser from database: " + ex.Message, ex);
		}
		bool HasColumn(string columnName)
		{
			for (int i = 0; i < data2.FieldCount; i++)
			{
				if (data2.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			return false;
		}
	}

	public static VitriotoUser Login(string usrname, string original_password)
	{
		string hashpass = MF.EncryptPass(original_password);
		using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		conn.Open();
		MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE username=@username AND pass=@password", conn);
		cmd.Parameters.AddWithValue("@username", usrname);
		cmd.Parameters.AddWithValue("@password", hashpass);
		MySqlDataReader reader = cmd.ExecuteReader();
		if (reader.Read())
		{
			return new VitriotoUser(reader);
		}
		throw new Exception("username/password isn't valid!");
	}

	public static VitriotoUser GetByUsername(string usrname)
	{
		using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		conn.Open();
		MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE username=@username", conn);
		cmd.Parameters.AddWithValue("@username", usrname);
		MySqlDataReader reader = cmd.ExecuteReader();
		if (reader.Read())
		{
			return new VitriotoUser(reader);
		}
		throw new Exception("username not found!");
	}

	public static VitriotoUser GetAgent(string usrname)
	{
		VitriotoUser user = GetByUsername(usrname);
		if (!string.IsNullOrEmpty(user.agent))
		{
			return GetByUsername(user.agent);
		}
		VitriotoUser parent_user = GetByUsername(user.createuser);
		if (!string.IsNullOrEmpty(parent_user.agent))
		{
			return GetByUsername(parent_user.agent);
		}
		return new VitriotoUser();
	}

	public static List<VitriotoUser> GetAll()
	{
		List<VitriotoUser> list = new List<VitriotoUser>();
		using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		conn.Open();
		MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_users", conn);
		MySqlDataReader reader = cmd.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new VitriotoUser(reader));
		}
		return list;
	}

	public static List<VitriotoUser> GetListByGroupId(int group_id)
	{
		List<VitriotoUser> list = new List<VitriotoUser>();
		using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		conn.Open();
		MySqlCommand cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE groupid = @groupid;", conn);
		cmd.Parameters.AddWithValue("@groupid", group_id);
		MySqlDataReader reader = cmd.ExecuteReader();
		while (reader.Read())
		{
			list.Add(new VitriotoUser(reader));
		}
		return list;
	}

	public static List<VitriotoUser> GetChildUser(string username)
	{
		VitriotoUser currentUser = GetByUsername(username);
		Dictionary<string, VitriotoUser> childUsers = new Dictionary<string, VitriotoUser>();
		using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		conn.Open();
		MySqlCommand cmd;
		if (currentUser.groupid <= 3)
		{
			cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE agent = @username;", conn);
			cmd.Parameters.AddWithValue("@username", username);
		}
		else
		{
			cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE createuser = @username OR follow_account = @username;", conn);
			cmd.Parameters.AddWithValue("@username", username);
		}
		using (MySqlDataReader mySqlDataReader = cmd.ExecuteReader())
		{
			while (mySqlDataReader.Read())
			{
				VitriotoUser user2 = new VitriotoUser(mySqlDataReader);
				childUsers[user2.username] = user2;
			}
		}
		if (currentUser.groupid <= 3 && childUsers.Count > 0)
		{
			List<string> subUsernames = childUsers.Keys.ToList();
			string placeholders = string.Join(",", subUsernames.Select((string u, int i) => $"@usr{i}"));
			cmd = new MySqlCommand("SELECT * FROM tbl_users WHERE createuser IN (" + placeholders + ");", conn);
			cmd.Parameters.Clear();
			for (int j = 0; j < subUsernames.Count; j++)
			{
				cmd.Parameters.AddWithValue($"@usr{j}", subUsernames[j]);
			}
			using MySqlDataReader reader = cmd.ExecuteReader();
			while (reader.Read())
			{
				VitriotoUser user = new VitriotoUser(reader);
				childUsers[user.username] = user;
			}
		}
		return childUsers.Values.ToList();
	}

	public static List<long> GetDeviceIds(string username)
	{
		List<long> list = new List<long>();
		List<VitriotoUser> childs = GetChildUser(username);
		List<string> usernames = childs.Select((VitriotoUser a) => a.username).Distinct().ToList();
		if (!usernames.Contains(username))
		{
			usernames.Add(username);
		}
		using MySqlConnection conn = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		conn.Open();
		string query = "SELECT deviceid FROM tbl_subuserdevices WHERE username IN (" + string.Join(",", usernames.Select((string a) => "'" + a + "'")) + ")";
		MySqlCommand cmd = new MySqlCommand(query, conn);
		using (MySqlDataReader mySqlDataReader = cmd.ExecuteReader())
		{
			while (mySqlDataReader.Read())
			{
				int device_id2 = mySqlDataReader.GetInt32("deviceid");
				if (!list.Contains(device_id2))
				{
					list.Add(device_id2);
				}
			}
		}
		cmd.CommandText = "SELECT id FROM tbl_devices WHERE username IN (" + string.Join(",", usernames.Select((string a) => "'" + a + "'")) + ")";
		using MySqlDataReader reader = cmd.ExecuteReader();
		while (reader.Read())
		{
			int device_id = reader.GetInt32("id");
			if (!list.Contains(device_id))
			{
				list.Add(device_id);
			}
		}
		return list;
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
}
