namespace VNET_AT_Backend.Models.Vitrioto;

public class DeviceStateData
{
	public int total_device { get; set; }

	public int non_connected_device { get; set; }

	public int history_transfer_device { get; set; }

	public int bad_gprs_device { get; set; }

	public int running_device { get; set; }

	public int stoped_device { get; set; }

	public int engine_on_stoped_device { get; set; }

	public int parking_device { get; set; }
}
