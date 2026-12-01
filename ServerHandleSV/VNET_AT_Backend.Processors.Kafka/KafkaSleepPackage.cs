using System;
using Newtonsoft.Json;

namespace VNET_AT_Backend.Processors.Kafka;

public class KafkaSleepPackage
{
	private string _addinfo { get; set; } = string.Empty;


	public string deviceno { get; set; } = string.Empty;


	public double lat { get; set; }

	public double lng { get; set; }

	public double speed { get; set; }

	public int direction { get; set; }

	public double altitude { get; set; }

	public DateTime dateTime { get; set; }

	public string carlicense { get; set; } = string.Empty;


	public string groupName { get; set; } = string.Empty;


	public string address { get; set; } = string.Empty;


	public string addinfo
	{
		get
		{
			return _addinfo;
		}
		set
		{
			_addinfo = value;
			if (value != null)
			{
				OriginalData = JsonConvert.DeserializeObject<AddInfoHubModel>(value);
			}
		}
	}

	public AddInfoHubModel OriginalData { get; set; }
}
