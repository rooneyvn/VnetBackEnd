using System;
using System.Collections.Generic;
using MySqlConnector;

namespace VNET_AT_Backend.Models.Vitrioto;

public class Storage
{
	public int id { get; set; }

	public string name { get; set; } = string.Empty;


	public string ftp_address { get; set; } = string.Empty;


	public string minio_address { get; set; } = string.Empty;


	public string minio_bucket_name { get; set; } = string.Empty;


	public string created_by { get; set; } = string.Empty;


	public DateTime? created_at { get; set; }

	public DateTime? updated_at { get; set; }

	public bool is_deleted { get; set; }

	public string api_address { get; set; } = string.Empty;


	public string api_domain { get; set; } = string.Empty;


	public string api_host { get; set; } = string.Empty;


	public int number_of_device { get; set; }

	public Storage()
	{
	}

	public Storage(MySqlDataReader data)
	{
		try
		{
			id = data.GetInt32("id");
			name = (data.IsDBNull(data.GetOrdinal("name")) ? string.Empty : data.GetString("name"));
			ftp_address = (data.IsDBNull(data.GetOrdinal("ftp_address")) ? string.Empty : data.GetString("ftp_address"));
			minio_address = (data.IsDBNull(data.GetOrdinal("minio_address")) ? string.Empty : data.GetString("minio_address"));
			minio_bucket_name = (data.IsDBNull(data.GetOrdinal("minio_bucket_name")) ? string.Empty : data.GetString("minio_bucket_name"));
			created_by = (data.IsDBNull(data.GetOrdinal("created_by")) ? string.Empty : data.GetString("created_by"));
			created_at = (data.IsDBNull(data.GetOrdinal("created_at")) ? null : new DateTime?(data.GetDateTime("created_at")));
			updated_at = (data.IsDBNull(data.GetOrdinal("updated_at")) ? null : new DateTime?(data.GetDateTime("updated_at")));
			is_deleted = !data.IsDBNull(data.GetOrdinal("is_deleted")) && data.GetBoolean("is_deleted");
			api_address = (data.IsDBNull(data.GetOrdinal("api_address")) ? string.Empty : data.GetString("api_address"));
			api_domain = (data.IsDBNull(data.GetOrdinal("api_domain")) ? string.Empty : data.GetString("api_domain"));
			api_host = (data.IsDBNull(data.GetOrdinal("api_host")) ? string.Empty : data.GetString("api_host"));
		}
		catch (Exception ex)
		{
			throw new Exception($"Error processing data with id = {data["id"]}. {ex.Message}");
		}
	}

	public static Dictionary<int, Storage> GetAllDict()
	{
		Dictionary<int, Storage> rs = new Dictionary<int, Storage>();
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		string cmd = "SELECT * FROM tbl_storages WHERE is_deleted = 0 ORDER BY id";
		using MySqlDataReader data = new MySqlCommand(cmd, connection).ExecuteReader();
		while (data.Read())
		{
			Storage storage = new Storage(data);
			rs[storage.id] = storage;
		}
		return rs;
	}
}
