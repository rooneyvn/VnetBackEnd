using System;
using VNET_AT_Backend.Models;

namespace VNET_AT_Backend.Main;

public readonly struct TcpIdleCandidate
{
	public DeviceClient client { get; }

	public Action<DeviceClient, string> disconnect { get; }

	public TcpIdleCandidate(DeviceClient client, Action<DeviceClient, string> disconnect)
	{
		this.client = null;
		this.disconnect = null;
		this.client = client;
		this.disconnect = disconnect;
	}
}
