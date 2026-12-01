using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using MySqlConnector;
using Newtonsoft.Json;

namespace VNET_AT_Backend.Ultils.Helpers;

public class WPMySqlHelper
{
	private static Dictionary<Type, MySqlDbType> typeMap = new Dictionary<Type, MySqlDbType>();

	public static void InitTypeMap()
	{
		typeMap = new Dictionary<Type, MySqlDbType>();
		typeMap[typeof(string)] = MySqlDbType.String;
		typeMap[typeof(short)] = MySqlDbType.Int16;
		typeMap[typeof(ushort)] = MySqlDbType.UInt16;
		typeMap[typeof(int)] = MySqlDbType.Int32;
		typeMap[typeof(long)] = MySqlDbType.Int64;
		typeMap[typeof(bool)] = MySqlDbType.Bool;
		typeMap[typeof(decimal)] = MySqlDbType.Decimal;
		typeMap[typeof(float)] = MySqlDbType.Double;
		typeMap[typeof(double)] = MySqlDbType.Double;
		typeMap[typeof(DateTime)] = MySqlDbType.DateTime;
		typeMap[typeof(DateTimeOffset)] = MySqlDbType.Timestamp;
		typeMap[typeof(TimeSpan)] = MySqlDbType.Timestamp;
		typeMap[typeof(List<string>)] = MySqlDbType.Text;
		typeMap[typeof(List<object>)] = MySqlDbType.Text;
	}

	public static IEnumerable<MySqlParameter> CreateParameters(object parametersObject)
	{
		List<MySqlParameter> parameters = new List<MySqlParameter>();
		PropertyInfo[] properties = parametersObject.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public);
		foreach (PropertyInfo property in properties)
		{
			parameters.Add(new MySqlParameter("@" + property.Name, property.GetValue(parametersObject, null)));
		}
		return parameters;
	}

	public static MySqlParameter CreateParameter(string key, MySqlDbType type, object? value)
	{
		MySqlParameter rs = new MySqlParameter(key, type);
		rs.Value = value;
		return rs;
	}

	public static string PreventInjection(string value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			return value.Replace("'", "").Replace("--", "").Replace("`", "");
		}
		return value;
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
				list_property_map.Add(" @" + name + " ");
			}
		}
		string str1 = string.Join(",", list_property);
		string str2 = string.Join(",", list_property_map);
		return $"INSERT INTO `{table_name}` ({str1}) VALUES ({str2});";
	}

	public static string BuildUpdateQuery(string table_name, object obj, List<string> ignore_properties, List<string> condition_properties = null)
	{
		List<string> list_property_update = new List<string>();
		List<string> list_property_condition = new List<string>();
		PropertyInfo[] properties = obj.GetType().GetProperties();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (!ignore_properties.Contains(name.ToLower()))
			{
				list_property_update.Add("`" + name + "` = @" + name + " ");
			}
			if (condition_properties != null && condition_properties.Contains(name.ToLower()))
			{
				list_property_condition.Add("`" + name + "` = @" + name + " ");
			}
		}
		string str1 = string.Join(" , ", list_property_update);
		string str2 = string.Join(" , ", list_property_condition);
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
				list_property_map.Add(" @" + name + " ");
				list_property_update.Add(name + " = VALUES(" + name + ")");
			}
		}
		string columns = string.Join(",", list_property);
		string values = string.Join(",", list_property_map);
		string updates = string.Join(",", list_property_update);
		return $"INSERT INTO `{table_name}` ({columns}) VALUES ({values}) ON DUPLICATE KEY UPDATE {updates};";
	}

	public static MySqlCommand BuildSqlCommand(MySqlCommand command, object obj)
	{
		PropertyInfo[] properties = obj.GetType().GetProperties();
		List<string> parameters = (from a in command.CommandText.Split(" ")
			where a.Contains("@")
			select a.Replace("@", "")).ToList();
		for (int i = 0; i < properties.Length; i++)
		{
			string name = properties[i].Name;
			if (parameters.Contains(name))
			{
				MySqlDbType type = MySqlDbType.String;
				if (typeMap.ContainsKey(properties[i].PropertyType))
				{
					type = typeMap[properties[i].PropertyType];
				}
				object value = properties[i].GetValue(obj, null);
				switch (type)
				{
				case MySqlDbType.Timestamp:
				case MySqlDbType.DateTime:
				{
					DateTime dt = (DateTime)value;
					MySqlParameter param = CreateParameter("@" + name, MySqlDbType.String, dt.ToString("yyyy-MM-dd HH:mm:ss"));
					command.Parameters.Add(param);
					break;
				}
				case MySqlDbType.Decimal:
				case MySqlDbType.Double:
				{
					decimal d = (decimal)value;
					MySqlParameter param2 = CreateParameter("@" + name, type, d.ToString("G", CultureInfo.InvariantCulture));
					command.Parameters.Add(param2);
					break;
				}
				case MySqlDbType.Text:
				{
					MySqlParameter param4 = CreateParameter("@" + name, type, JsonConvert.SerializeObject(value));
					command.Parameters.Add(param4);
					break;
				}
				default:
				{
					MySqlParameter param3 = CreateParameter("@" + name, type, value);
					command.Parameters.Add(param3);
					break;
				}
				}
			}
		}
		return command;
	}

	public static string GetGeneratedQuery(MySqlCommand dbCommand)
	{
		string query = dbCommand.CommandText;
		if (string.IsNullOrEmpty(query))
		{
			return string.Empty;
		}
		foreach (MySqlParameter parameter in dbCommand.Parameters)
		{
			object value = "NULL";
			if (parameter.Value == null)
			{
				query = query.Replace(parameter.ParameterName, value.ToString());
				continue;
			}
			value = parameter.Value;
			query = ((parameter.MySqlDbType != MySqlDbType.String && parameter.MySqlDbType != MySqlDbType.JSON) ? ((parameter.MySqlDbType != MySqlDbType.Date && parameter.MySqlDbType != MySqlDbType.DateTime) ? ((parameter.MySqlDbType != MySqlDbType.Double) ? query.Replace(parameter.ParameterName, value.ToString()) : query.Replace(parameter.ParameterName, "'" + ((double)value).ToString("G", CultureInfo.InvariantCulture) + "'")) : query.Replace(parameter.ParameterName, "'" + ((DateTime)value).ToString("yyyy-MM-dd HH:mm:ss") + "'")) : query.Replace(parameter.ParameterName, "'" + value.ToString() + "'"));
		}
		return query;
	}

	public static string EscapeForSql(string input)
	{
		return input.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
	}
}
