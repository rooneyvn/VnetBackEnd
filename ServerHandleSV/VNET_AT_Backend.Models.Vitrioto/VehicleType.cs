using System.Collections.Generic;
using System.Data;
using MySqlConnector;

namespace VNET_AT_Backend.Models.Vitrioto;

public class VehicleType
{
	public int id { get; set; }

	public string typenamevi { get; set; } = string.Empty;


	public string typenameen { get; set; } = string.Empty;


	public int id_type { get; set; }

	public double limit_speed { get; set; }

	public string qcvn_code { get; set; } = string.Empty;


	public int number_of_device { get; set; }

	public VehicleType()
	{
	}

	public VehicleType(MySqlDataReader data)
	{
		id = data.GetInt32("id");
		typenamevi = (data.IsDBNull("typenamevi") ? string.Empty : data.GetString("typenamevi"));
		typenameen = (data.IsDBNull("typenameen") ? string.Empty : data.GetString("typenameen"));
		id_type = ((!data.IsDBNull("id_type")) ? data.GetInt32("id_type") : 0);
		limit_speed = (data.IsDBNull("limit_speed") ? 80.0 : data.GetDouble("limit_speed"));
		qcvn_code = (data.IsDBNull("qcvn_code") ? "100" : data.GetString("qcvn_code"));
	}

	public static Dictionary<int, VehicleType> GetAllDict()
	{
		Dictionary<int, VehicleType> rs = new Dictionary<int, VehicleType>();
		using MySqlConnection connection = new MySqlConnection(Program.MYSQL_CONNECTION_STRING);
		connection.Open();
		using MySqlCommand command = new MySqlCommand("SELECT * FROM tbl_car_type", connection);
		using MySqlDataReader reader = command.ExecuteReader();
		while (reader.Read())
		{
			VehicleType vehicleType = new VehicleType(reader);
			rs[vehicleType.id] = vehicleType;
		}
		return rs;
	}
}
