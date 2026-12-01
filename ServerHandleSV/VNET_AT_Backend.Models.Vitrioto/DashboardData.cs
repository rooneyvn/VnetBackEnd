using System;
using System.Collections.Generic;
using System.Linq;

namespace VNET_AT_Backend.Models.Vitrioto;

public class DashboardData
{
	public ActiveInfomationData activeInfomationData { get; set; } = new ActiveInfomationData();


	public ExpireInfomationData expireInfomationData { get; set; } = new ExpireInfomationData();


	public DeviceStateData deviceStateData { get; set; } = new DeviceStateData();


	public List<VehicleType> vehicleTypeInfo { get; set; } = new List<VehicleType>();


	public List<DeviceType> deviceTypeInfo { get; set; } = new List<DeviceType>();


	public List<Storage> storageInfo { get; set; } = new List<Storage>();


	public DashboardData()
	{
	}

	public DashboardData(List<DeviceInfo> devices)
	{
		DateTime now = DateTime.UtcNow;
		activeInfomationData.total_device = devices.Count;
		expireInfomationData.total_device = devices.Count;
		Dictionary<int, VehicleType> vehicleTypes = VehicleType.GetAllDict();
		Dictionary<int, DeviceType> deviceTypes = DeviceType.GetAllDict();
		Dictionary<int, Storage> storages = Storage.GetAllDict();
		for (int i = 0; i < devices.Count; i++)
		{
			DeviceInfo device = devices[i];
			if (device.Active == 1 && device.NextPayTime.HasValue)
			{
				activeInfomationData.active_device++;
				double avaiableDay = (device.NextPayTime.Value - now).TotalDays;
				if (avaiableDay < 0.0)
				{
					expireInfomationData.expired_device++;
				}
				else
				{
					expireInfomationData.active_device++;
					deviceStateData.total_device++;
					if (avaiableDay <= 10.0)
					{
						expireInfomationData.nearing_expired_device++;
					}
					if (device.HistoryTransfering == 1)
					{
						deviceStateData.history_transfer_device++;
					}
					if (device.UpdateTimeUTC == 0L)
					{
						deviceStateData.bad_gprs_device++;
					}
					else if (device.General.Status == Constants.DevStatus.LOST_GPRS)
					{
						deviceStateData.bad_gprs_device++;
					}
					else if (device.General.Status == Constants.DevStatus.LOST_GPS)
					{
						deviceStateData.parking_device++;
					}
					else if (device.General.Status == Constants.DevStatus.RUNNING)
					{
						deviceStateData.running_device++;
					}
					else if (device.General.Status == Constants.DevStatus.STOPPED)
					{
						deviceStateData.stoped_device++;
					}
				}
				if (storages.ContainsKey(device.StorageId))
				{
					storages[device.StorageId].number_of_device++;
				}
				if (vehicleTypes.ContainsKey(device.TransportType.Id))
				{
					vehicleTypes[device.TransportType.Id].number_of_device++;
				}
				string devType = device.DevType;
				if (int.TryParse(devType, out var intDevType) && deviceTypes.ContainsKey(intDevType))
				{
					deviceTypes[intDevType].number_of_device++;
				}
			}
			else
			{
				activeInfomationData.inactive_device++;
			}
		}
		vehicleTypeInfo = vehicleTypes.Values.ToList();
		deviceTypeInfo = deviceTypes.Values.ToList();
		storageInfo = storages.Values.ToList();
	}
}
