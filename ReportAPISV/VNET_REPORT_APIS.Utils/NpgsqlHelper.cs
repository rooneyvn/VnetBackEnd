using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Reflection;
using Newtonsoft.Json;
using Npgsql;
using NpgsqlTypes;

namespace VNET_REPORT_APIS.Utils;

public class NpgsqlHelper
{
	private static Dictionary<Type, NpgsqlDbType> typeMap = new Dictionary<Type, NpgsqlDbType>
	{
		[typeof(string)] = (NpgsqlDbType)22,
		[typeof(short)] = (NpgsqlDbType)9,
		[typeof(ushort)] = (NpgsqlDbType)18,
		[typeof(int)] = (NpgsqlDbType)9,
		[typeof(long)] = (NpgsqlDbType)1,
		[typeof(bool)] = (NpgsqlDbType)2,
		[typeof(decimal?)] = (NpgsqlDbType)8,
		[typeof(decimal)] = (NpgsqlDbType)8,
		[typeof(float)] = (NpgsqlDbType)8,
		[typeof(double)] = (NpgsqlDbType)8,
		[typeof(double?)] = (NpgsqlDbType)8,
		[typeof(DateTime?)] = (NpgsqlDbType)21,
		[typeof(DateTime)] = (NpgsqlDbType)21,
		[typeof(DateTimeOffset)] = (NpgsqlDbType)21,
		[typeof(TimeSpan)] = (NpgsqlDbType)21,
		[typeof(List<>)] = (NpgsqlDbType)19,
		[typeof(List<string>)] = (NpgsqlDbType)19,
		[typeof(List<object>)] = (NpgsqlDbType)19,
		[typeof(List<object>)] = (NpgsqlDbType)19
	};

	public static IEnumerable<NpgsqlParameter> CreateParameters(object parametersObject)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Expected O, but got Unknown
		List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();
		PropertyInfo[] properties = parametersObject.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public);
		foreach (PropertyInfo property in properties)
		{
			parameters.Add(new NpgsqlParameter("@" + property.Name, property.GetValue(parametersObject, null)));
		}
		return parameters;
	}

	public static NpgsqlParameter CreateParameter(string key, NpgsqlDbType type, object? value)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Expected O, but got Unknown
		NpgsqlParameter rs = new NpgsqlParameter(key, type);
		((DbParameter)(object)rs).Value = value;
		return rs;
	}

	public static string PreventInjection(string value)
	{
		return value.Replace("'", "").Replace("--", "");
	}

	public static string GetSQLInsertString(decimal? value)
	{
		if (value.HasValue)
		{
			return value.Value.ToString("G", CultureInfo.InvariantCulture);
		}
		return "null";
	}

	public static string GetSQLInsertString(DateTime? value)
	{
		if (value.HasValue)
		{
			return "'" + value.Value.ToString("yyyy-MM-dd HH:mm:ss") + "'";
		}
		return "null";
	}

	public static string BuildSelectQuery(string table_name, object obj, List<string> condition_properties)
	{
		List<string> list_property_condition = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (condition_properties.Contains(name.ToLower()))
			{
				list_property_condition.Add("`" + name + "` = @" + name);
			}
		}
		string str2 = string.Join(" AND ", list_property_condition);
		return $"SELECT * FROM `{table_name}` WHERE {str2};";
	}

	public static string BuildInsertQuery(string table_name, object obj, List<string> ignore_properties)
	{
		List<string> list_property = new List<string>();
		List<string> list_property_map = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (!ignore_properties.Contains(name.ToLower()))
			{
				list_property.Add("`" + name + "`");
				list_property_map.Add("@" + name);
			}
		}
		string str1 = string.Join(", ", list_property);
		string str2 = string.Join(", ", list_property_map);
		return $"INSERT INTO `{table_name}` ({str1}) VALUES ({str2});";
	}

	public static string BuildUpdateQuery(string table_name, object obj, List<string> ignore_properties, List<string> condition_properties)
	{
		List<string> list_property_update = new List<string>();
		List<string> list_property_condition = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (!ignore_properties.Contains(name.ToLower()))
			{
				list_property_update.Add("`" + name + "` = @" + name);
			}
			if (condition_properties.Contains(name.ToLower()))
			{
				list_property_condition.Add("`" + name + "` = @" + name);
			}
		}
		string str1 = string.Join(", ", list_property_update);
		string str2 = string.Join(" AND ", list_property_condition);
		return $"UPDATE `{table_name}` SET {str1} WHERE {str2};";
	}

	public static string BuildUpsertQuery(string table_name, object obj, List<string> ignore_properties)
	{
		List<string> list_property = new List<string>();
		List<string> list_property_map = new List<string>();
		List<string> list_property_update = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (!ignore_properties.Contains(name.ToLower()))
			{
				list_property.Add("`" + name + "`");
				list_property_map.Add("@" + name);
				list_property_update.Add("`" + name + "` = VALUES(`" + name + "`)");
			}
		}
		string columns = string.Join(", ", list_property);
		string values = string.Join(", ", list_property_map);
		string updates = string.Join(", ", list_property_update);
		return $"INSERT INTO `{table_name}` ({columns}) VALUES ({values}) ON DUPLICATE KEY UPDATE {updates};";
	}

	public static string BuildUpsertQuery(string table_name, object obj, List<string> ignore_properties, List<string> update_properties)
	{
		List<string> list_property = new List<string>();
		List<string> list_property_map = new List<string>();
		List<string> list_property_update = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (!ignore_properties.Contains(name.ToLower()))
			{
				list_property.Add("`" + name + "`");
				list_property_map.Add("@" + name);
				if (update_properties.Contains(name.ToLower()))
				{
					list_property_update.Add("`" + name + "` = VALUES(`" + name + "`)");
				}
			}
		}
		string columns = string.Join(", ", list_property);
		string values = string.Join(", ", list_property_map);
		string updates = string.Join(", ", list_property_update);
		return $"INSERT INTO `{table_name}` ({columns}) VALUES ({values}) ON DUPLICATE KEY UPDATE {updates};";
	}

	public static string BuildDeleteQuery(string table_name, object obj)
	{
		List<string> list_property_condition = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			list_property_condition.Add("`" + name + "` = @" + name);
		}
		string str2 = string.Join(" AND ", list_property_condition);
		return $"DELETE FROM `{table_name}` WHERE {str2};";
	}

	public static string BuildDeleteQuery(string table_name, object obj, List<string> condition_properties)
	{
		List<string> list_property_condition = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (condition_properties.Contains(name.ToLower()))
			{
				list_property_condition.Add("`" + name + "` = @" + name);
			}
		}
		string str2 = string.Join(" AND ", list_property_condition);
		return $"DELETE FROM `{table_name}` WHERE {str2};";
	}

	public static NpgsqlCommand BuildSqlCommand(NpgsqlCommand command, object obj)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Invalid comparison between Unknown and I4
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Invalid comparison between Unknown and I4
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (((DbCommand)(object)command).CommandText.Contains("@" + name))
			{
				NpgsqlDbType type = (NpgsqlDbType)19;
				if (typeMap.ContainsKey(properties[i].PropertyType))
				{
					type = typeMap[properties[i].PropertyType];
				}
				object value = properties[i].GetValue(obj, null);
				if (value == null)
				{
					NpgsqlParameter param4 = CreateParameter("@" + name, type, null);
					command.Parameters.Add(param4);
				}
				else if ((int)type == 21)
				{
					DateTime dt = (DateTime)value;
					NpgsqlParameter param3 = CreateParameter("@" + name, (NpgsqlDbType)22, dt.ToString("yyyy-MM-dd HH:mm:ss"));
					command.Parameters.Add(param3);
				}
				else if ((int)type == 19)
				{
					NpgsqlParameter param2 = CreateParameter("@" + name, type, JsonConvert.SerializeObject(value));
					command.Parameters.Add(param2);
				}
				else
				{
					NpgsqlParameter param = CreateParameter("@" + name, type, value);
					command.Parameters.Add(param);
				}
			}
		}
		return command;
	}
}
