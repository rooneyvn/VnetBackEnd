using System;

namespace VNET_AT_Backend.TransferModule.C08;

public class C08MediaMessage
{
	public string license_plate { get; set; } = string.Empty;


	public long timestamp { get; set; }

	public string location { get; set; } = string.Empty;


	public string driver_license_number { get; set; } = string.Empty;


	public string image_guid { get; set; } = Guid.NewGuid().ToString();


	public C08CameraView camera_view { get; set; } = C08CameraView.Driver;


	public string image_data { get; set; } = string.Empty;


	public uint image_checksum { get; set; }

	public string provider_id { get; set; } = string.Empty;


	public string? camera_id { get; set; }

	public string? sender_image_link { get; set; }

	public override string ToString()
	{
		return $"{C08EnumHelper.NullOrValue(license_plate)}|{timestamp}|{C08EnumHelper.NullOrValue(location)}|{C08EnumHelper.NullOrValue(driver_license_number)}|{C08EnumHelper.NullOrValue(image_guid)}|{C08EnumHelper.GetBinaryValue(camera_view)}|{C08EnumHelper.NullOrValue(image_data)}|{image_checksum}|{provider_id}|{C08EnumHelper.NullOrValue(camera_id)}|{C08EnumHelper.NullOrValue(sender_image_link)}";
	}
}
