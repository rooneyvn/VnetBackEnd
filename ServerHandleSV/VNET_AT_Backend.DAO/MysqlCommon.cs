using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using MySqlConnector;
using VNET_AT_Backend.Connectors;

namespace VNET_AT_Backend.DAO;

public class MysqlCommon
{
	public static void MigrateCreateTableDB()
	{
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		MySqlTransaction myTrans = connection.BeginTransaction();
		MySqlCommand command = new MySqlCommand();
		command.Connection = connection;
		command.Transaction = myTrans;
		command.CommandType = CommandType.Text;
		try
		{
			command.CommandText = "CREATE TABLE IF NOT EXISTS `tbl_geolocation_cache` (\r\n                      `id` BIGINT NOT NULL AUTO_INCREMENT,\r\n                      `cache_type` VARCHAR(20) NOT NULL COMMENT 'Type: wifi, lbs, or combined',\r\n                      `cache_key` VARCHAR(255) NOT NULL COMMENT 'MD5 hash of input data',\r\n                      `input_data` TEXT NULL COMMENT 'Original input data (JSON)',\r\n                      `latitude` DOUBLE NOT NULL,\r\n                      `longitude` DOUBLE NOT NULL,\r\n                      `accuracy` DOUBLE NOT NULL DEFAULT 0,\r\n                      `hit_count` INT NOT NULL DEFAULT 1 COMMENT 'Number of times this cache was used',\r\n                      `created_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,\r\n                      `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,\r\n                      PRIMARY KEY (`id`),\r\n                      UNIQUE KEY `uk_cache_key` (`cache_key`),\r\n                      KEY `idx_cache_type` (`cache_type`),\r\n                      KEY `idx_created_at` (`created_at`)\r\n                    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='Cache for Google Geolocation API results'";
			command.ExecuteNonQuery();
			myTrans.Commit();
			Logger.PrintLog("[Migration] tbl_geolocation_cache created or already exists", ConsoleColor.Green);
		}
		catch (Exception ex)
		{
			Console.WriteLine("FUNC: MigrateCreateTableDB Error -> " + ex.Message);
			myTrans.Rollback();
		}
	}

	public static void MigrateAlterTableDB()
	{
		string[] cmdList = new string[9] { "ALTER TABLE `tbl_devices` ADD COLUMN `updated_at` DATETIME NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP();", "ALTER TABLE `tbl_lastdata_topgps` ADD COLUMN `week_driving_total` DOUBLE NULL DEFAULT 0 AFTER `history_speed`, ADD COLUMN `today_stop_count` INT NULL DEFAULT 0 AFTER `week_driving_total`, ADD COLUMN `today_number_speed_violations` INT NULL DEFAULT 0 AFTER `today_stop_count`;", "ALTER TABLE `tbl_devices` ADD COLUMN `storage_id` INT NULL DEFAULT 0;", "ALTER TABLE `tbl_devices` CHANGE COLUMN `sort_order` `sort_order` DECIMAL(10,3) NULL DEFAULT '0';", "ALTER TABLE `tbl_drivers` ADD COLUMN `updated_at` DATETIME NULL DEFAULT NULL ON UPDATE CURRENT_TIMESTAMP() AFTER `image`;", "ALTER TABLE `tbl_devices` ADD COLUMN `is_debug` INT NULL DEFAULT '0' AFTER `storage_id`;", "ALTER TABLE `tbl_drivers` ADD COLUMN `device_id` BIGINT NULL AFTER `drivercode`;", "ALTER TABLE `tbl_lastdata_topgps` ADD COLUMN `last_recalculate_today_stats` BIGINT NULL DEFAULT 0 AFTER `today_number_speed_violations`;", "ALTER TABLE `tbl_lastdata_topgps` ADD COLUMN `rfid_tag` VARCHAR(50) NULL DEFAULT '' AFTER `driver_name`;" };
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		MySqlTransaction myTrans = connection.BeginTransaction();
		MySqlCommand command = new MySqlCommand();
		command.Connection = connection;
		command.Transaction = myTrans;
		command.CommandType = CommandType.Text;
		string[] array = cmdList;
		foreach (string cmd in array)
		{
			try
			{
				command.CommandText = cmd;
				command.ExecuteNonQuery();
			}
			catch (Exception ex)
			{
				Console.WriteLine("FUNC: MigrateAlterTableDB Error -> " + ex.Message);
			}
		}
		try
		{
			myTrans.Commit();
		}
		catch (Exception ex2)
		{
			Console.WriteLine("FUNC: MigrateAlterTableDB Error -> " + ex2.Message);
		}
	}

	public static void CreateZSpeedTableIfNotExist(string IMEI)
	{
		string tablename = "tbl_zspeed_" + IMEI.Substring(IMEI.Length - 3, 3);
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		MySqlCommand command = new MySqlCommand();
		command.Connection = connection;
		command.CommandType = CommandType.Text;
		command.CommandText = $"CREATE TABLE IF NOT EXISTS `{tablename}` (\r\n                  `id` bigint unsigned NOT NULL AUTO_INCREMENT,\r\n                  `device_id` bigint DEFAULT NULL,\r\n                  `device_imei` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  `user_id` bigint DEFAULT NULL,\r\n                  `timestamp_utc` bigint DEFAULT NULL,\r\n                  `updatetime_utc` bigint DEFAULT NULL,\r\n                  `latitude` double DEFAULT NULL,\r\n                  `longitude` double DEFAULT NULL,\r\n                  `address` varchar(200) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  `driver_code` varchar(20) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  `speed` int DEFAULT NULL,\r\n                  `history` varchar(250) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  PRIMARY KEY (`id`) USING BTREE,\r\n                  KEY `idx_device_id` (`device_id`) USING BTREE,\r\n                  KEY `idx_device_imei` (`device_imei`) USING BTREE,\r\n                  KEY `idx_username` (`user_id`) USING BTREE\r\n                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;";
		command.ExecuteNonQuery();
	}

	public static void CreateZDataTableIfNotExist(string IMEI)
	{
		string tablename = "tbl_zdata_" + IMEI.Substring(IMEI.Length - 3, 3);
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		MySqlCommand command = new MySqlCommand();
		command.Connection = connection;
		command.CommandType = CommandType.Text;
		command.CommandText = $"CREATE TABLE IF NOT EXISTS `{tablename}` (\r\n                  `id` int NOT NULL AUTO_INCREMENT,\r\n                  `device_id` bigint DEFAULT NULL,\r\n                  `device_imei` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  `user_id` bigint DEFAULT NULL,\r\n                  `username` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  `timestamp_utc` bigint DEFAULT NULL,\r\n                  `updatetime_utc` bigint DEFAULT NULL,\r\n                  `trktime` datetime DEFAULT NULL,\r\n                  `updatetime` datetime DEFAULT NULL,\r\n                  `latitude` double DEFAULT NULL,\r\n                  `longitude` double DEFAULT NULL,\r\n                  `altitude` int DEFAULT NULL,\r\n                  `satellites` int DEFAULT NULL,\r\n                  `speed` double DEFAULT NULL,\r\n                  `direction` double DEFAULT NULL,\r\n                  `address` varchar(300) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  `gsm_signal` int DEFAULT NULL,\r\n                  `gsm_level` int DEFAULT '0',\r\n                  `input1` int DEFAULT NULL COMMENT 'analog-1',\r\n                  `input2` int DEFAULT NULL COMMENT 'analog-2',\r\n                  `input3` int DEFAULT NULL COMMENT 'analog-3',\r\n                  `input4` int DEFAULT NULL COMMENT 'analog-4',\r\n                  `input5` int DEFAULT NULL COMMENT 'analog-5',\r\n                  `input6` int DEFAULT NULL COMMENT 'digital-1',\r\n                  `input7` int DEFAULT NULL COMMENT 'digital-2',\r\n                  `input8` int DEFAULT NULL COMMENT 'digital-3',\r\n                  `input9` int DEFAULT NULL COMMENT 'digital-4',\r\n                  `input10` int unsigned DEFAULT NULL COMMENT 'digital-5',\r\n                  `input11` int unsigned DEFAULT NULL COMMENT 'rs232-1',\r\n                  `input12` int unsigned DEFAULT NULL COMMENT 'rs232-2',\r\n                  `input13` int unsigned DEFAULT NULL COMMENT 'rs232-3',\r\n                  `input14` int unsigned DEFAULT NULL COMMENT 'rs232-4',\r\n                  `input15` int unsigned DEFAULT NULL COMMENT 'rs232-5',\r\n                  `odo1` double unsigned DEFAULT NULL COMMENT 'odometer 1',\r\n                  `odo2` double unsigned DEFAULT NULL COMMENT 'odometer 2',\r\n                  `odo3` double unsigned DEFAULT NULL COMMENT 'odometer 3',\r\n                  `odo4` double unsigned DEFAULT NULL COMMENT 'odometer 4',\r\n                  `odo5` double unsigned DEFAULT NULL COMMENT 'odometer 5',\r\n                  `power_out_status` int DEFAULT NULL,\r\n                  `power_voltage` double DEFAULT NULL,\r\n                  `battery_voltage` double DEFAULT NULL,\r\n                  `battery_percent` double DEFAULT '0',\r\n                  `battery_level` int DEFAULT '0',\r\n                  `battery_ischarged` tinyint(1) DEFAULT '0',\r\n                  `memory_type` int unsigned DEFAULT NULL,\r\n                  `memory_status` int unsigned DEFAULT NULL,\r\n                  `device_temperature` int unsigned DEFAULT NULL,\r\n                  `device_uptime` double DEFAULT NULL,\r\n                  `status` int DEFAULT '0',\r\n                  `status_duration` double DEFAULT '0',\r\n                  `today_distance` double DEFAULT '0',\r\n                  `today_move_duration` double DEFAULT '0',\r\n                  `today_driving_total` double DEFAULT '0' COMMENT 'time duration',\r\n                  `today_driving_current` double DEFAULT '0' COMMENT 'time duration',\r\n                  `today_driving_over4h` int DEFAULT '0' COMMENT 'number of driving over 4h',\r\n                  `input` int DEFAULT '0',\r\n                  `mileage` double DEFAULT '0',\r\n                  `geofence_id` bigint DEFAULT '0',\r\n                  `driver_code` varchar(60) CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci DEFAULT NULL,\r\n                  `data_acquisition` json DEFAULT NULL,\r\n                  `obd_info` json DEFAULT NULL,\r\n                  `lbs_info` json DEFAULT NULL,\r\n                  `toll_station_id` bigint DEFAULT '0' COMMENT 'toll station id',\r\n                  `driver_info` json DEFAULT NULL,\r\n                  PRIMARY KEY (`id`) USING BTREE,\r\n                  UNIQUE KEY `idx_key` (`device_imei`,`user_id`,`timestamp_utc`,`trktime`,`latitude`,`longitude`),\r\n                  KEY `Index_username` (`user_id`) USING BTREE,\r\n                  KEY `idx_timestamp` (`timestamp_utc`) USING BTREE,\r\n                  KEY `idx_device_id` (`device_id`) USING BTREE,\r\n                  KEY `idx_trktime` (`trktime`) USING BTREE,\r\n                  KEY `idx_device_job` (`device_id`,`timestamp_utc`,`trktime`) USING BTREE\r\n                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;\r\n                ";
		command.ExecuteNonQuery();
	}

	public static void ExecuteMySqlQueryRows(List<string> mysql_driver_rows, List<string> mysql_sim_rows, List<string> mysql_vin_rows)
	{
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		MySqlTransaction myTrans = connection.BeginTransaction();
		MySqlCommand command = new MySqlCommand();
		command.Connection = connection;
		command.Transaction = myTrans;
		command.CommandType = CommandType.Text;
		CultureInfo info = CultureInfo.InvariantCulture;
		foreach (string query3 in mysql_driver_rows)
		{
			try
			{
				command.CommandText = query3;
				command.ExecuteNonQuery();
			}
			catch (Exception ex4)
			{
				Logger.PrintError("> DatabaseUpsert Mysql(Driver) error " + ex4.Message + ". Query error: " + query3);
				Logger.WriteErrorLog("> DatabaseUpsert Mysql(Driver) query error: " + query3);
			}
		}
		foreach (string query2 in mysql_sim_rows)
		{
			try
			{
				command.CommandText = query2;
				command.ExecuteNonQuery();
			}
			catch (Exception ex3)
			{
				Logger.PrintError("> DatabaseUpsert Mysql(Zsim) error " + ex3.Message + ". Query error: " + query2);
				Logger.WriteErrorLog("> DatabaseUpsert Mysql(Zsim) query error: " + query2);
			}
		}
		foreach (string query in mysql_vin_rows)
		{
			try
			{
				command.CommandText = query;
				command.ExecuteNonQuery();
			}
			catch (Exception ex2)
			{
				Logger.PrintError("> DatabaseUpsert Mysql(Vin) error " + ex2.Message + ". Query error: " + query);
				Logger.WriteErrorLog("> DatabaseUpsert Mysql(Vin) query error: " + query);
			}
		}
		try
		{
			myTrans.Commit();
		}
		catch (Exception ex)
		{
			Logger.PrintError("> DatabaseUpsert Mysql(Driver/Zsim/Vin) with total " + (mysql_driver_rows.Count + mysql_sim_rows.Count + mysql_vin_rows.Count) + " query error " + ex.Message);
		}
	}

	public static void ExecuteMySqlQueryRows(string type, List<string> queries)
	{
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		MySqlTransaction myTrans = connection.BeginTransaction();
		MySqlCommand command = new MySqlCommand();
		command.Connection = connection;
		command.Transaction = myTrans;
		command.CommandType = CommandType.Text;
		CultureInfo info = CultureInfo.InvariantCulture;
		foreach (string query in queries)
		{
			try
			{
				command.CommandText = query;
				command.ExecuteNonQuery();
			}
			catch (Exception ex2)
			{
				Logger.PrintError("> DatabaseUpsert Mysql(" + type + ") error " + ex2.Message + ". Query error: " + query);
				Logger.WriteErrorLog("> DatabaseUpsert Mysql(" + type + ") query error: " + query);
			}
		}
		try
		{
			myTrans.Commit();
		}
		catch (Exception ex)
		{
			Logger.PrintError("> DatabaseUpsert Mysql(" + type + ") with total  query error " + ex.Message);
		}
	}

	public static void UpsertDriverFromLastData()
	{
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		MySqlTransaction myTrans = connection.BeginTransaction();
		MySqlCommand command = new MySqlCommand();
		command.Connection = connection;
		command.Transaction = myTrans;
		command.CommandType = CommandType.Text;
		try
		{
			command.CommandText = $"INSERT INTO `tbl_drivers` (drivercode, device_id, username, licensenumber, drivername, groupid, last_id) \r\n                        SELECT drivercode, device_id, username, drivercode as licensenumber, driver_name as drivername, 0 as groupid, id as last_id FROM `tbl_lastdata_topgps` where drivercode != '' and drivercode is not null AND length(drivercode) = 12 \r\n                        ON DUPLICATE KEY UPDATE `device_id` = VALUES(device_id), `licensenumber` = VALUES(licensenumber), `drivername` = VALUES(drivername), `last_id` = VALUES(last_id);";
			int excuted = command.ExecuteNonQuery();
			myTrans.Commit();
			Logger.PrintLog("> UpsertDriverFromLastData: " + excuted + " rows affected.");
		}
		catch (Exception ex)
		{
			Console.WriteLine("FUNC: UpsertDriverFromLastData Error -> " + ex.Message);
			myTrans.Rollback();
		}
	}

	public static Dictionary<string, GeolocationCache> LoadGeolocationCache()
	{
		Dictionary<string, GeolocationCache> cache = new Dictionary<string, GeolocationCache>();
		try
		{
			using (MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING))
			{
				connection.Open();
				string sql = "SELECT * FROM tbl_geolocation_cache";
				using MySqlCommand command = new MySqlCommand(sql, connection);
				using MySqlDataReader reader = command.ExecuteReader();
				while (reader.Read())
				{
					GeolocationCache item = new GeolocationCache(reader);
					cache[item.CacheKey] = item;
				}
			}
			Logger.PrintLog($"[GeolocationCache] Loaded {cache.Count} cached locations from database", ConsoleColor.Green);
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GeolocationCache] Error loading cache: " + ex.Message);
		}
		return cache;
	}

	public static GeolocationCache? GetGeolocationCache(string cacheKey)
	{
		if (string.IsNullOrEmpty(cacheKey))
		{
			return null;
		}
		try
		{
			using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			connection.Open();
			string sql = "SELECT * FROM tbl_geolocation_cache WHERE cache_key = @cacheKey";
			using MySqlCommand command = new MySqlCommand(sql, connection);
			command.Parameters.AddWithValue("@cacheKey", cacheKey);
			using MySqlDataReader reader = command.ExecuteReader();
			if (reader.Read())
			{
				return new GeolocationCache(reader);
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GeolocationCache] Error getting cache: " + ex.Message);
		}
		return null;
	}

	public static bool UpsertGeolocationCache(string cacheType, string cacheKey, string inputData, double latitude, double longitude, double accuracy)
	{
		try
		{
			using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			connection.Open();
			string sql = "INSERT INTO tbl_geolocation_cache \r\n                        (cache_type, cache_key, input_data, latitude, longitude, accuracy, hit_count) \r\n                        VALUES (@cacheType, @cacheKey, @inputData, @latitude, @longitude, @accuracy, 1)\r\n                        ON DUPLICATE KEY UPDATE \r\n                            latitude = VALUES(latitude),\r\n                            longitude = VALUES(longitude),\r\n                            accuracy = VALUES(accuracy),\r\n                            hit_count = hit_count + 1,\r\n                            updated_at = CURRENT_TIMESTAMP";
			using MySqlCommand command = new MySqlCommand(sql, connection);
			command.Parameters.AddWithValue("@cacheType", cacheType);
			command.Parameters.AddWithValue("@cacheKey", cacheKey);
			command.Parameters.AddWithValue("@inputData", inputData);
			command.Parameters.AddWithValue("@latitude", latitude);
			command.Parameters.AddWithValue("@longitude", longitude);
			command.Parameters.AddWithValue("@accuracy", accuracy);
			command.ExecuteNonQuery();
			return true;
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GeolocationCache] Error upserting cache: " + ex.Message);
			return false;
		}
	}

	public static void IncrementCacheHitCount(string cacheKey)
	{
		try
		{
			using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			connection.Open();
			string sql = "UPDATE tbl_geolocation_cache SET hit_count = hit_count + 1, updated_at = CURRENT_TIMESTAMP WHERE cache_key = @cacheKey";
			using MySqlCommand command = new MySqlCommand(sql, connection);
			command.Parameters.AddWithValue("@cacheKey", cacheKey);
			command.ExecuteNonQuery();
		}
		catch (Exception)
		{
		}
	}

	public static void PrintGeolocationCacheStats()
	{
		try
		{
			using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
			connection.Open();
			string sql = "SELECT \r\n                        cache_type,\r\n                        COUNT(*) as count,\r\n                        SUM(hit_count) as total_hits,\r\n                        AVG(accuracy) as avg_accuracy\r\n                        FROM tbl_geolocation_cache \r\n                        GROUP BY cache_type";
			using MySqlCommand command = new MySqlCommand(sql, connection);
			using MySqlDataReader reader = command.ExecuteReader();
			Console.WriteLine("\n[GeolocationCache] Statistics:");
			Console.WriteLine("  Type       | Count | Total Hits | Avg Accuracy");
			Console.WriteLine("  -----------|-------|------------|-------------");
			while (reader.Read())
			{
				string type = reader.GetString("cache_type");
				int count = reader.GetInt32("count");
				long totalHits = reader.GetInt64("total_hits");
				double avgAccuracy = reader.GetDouble("avg_accuracy");
				Console.WriteLine($"  {type,-10} | {count,5} | {totalHits,10} | {avgAccuracy,8:F1}m");
			}
		}
		catch (Exception ex)
		{
			Logger.PrintError("[GeolocationCache] Error getting stats: " + ex.Message);
		}
	}
}
