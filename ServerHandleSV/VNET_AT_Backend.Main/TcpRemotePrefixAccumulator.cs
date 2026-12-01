using VNET_AT_Backend.Models.Monitoring;

namespace VNET_AT_Backend.Main;

internal sealed class TcpRemotePrefixAccumulator
{
	private long _inactive;

	private long _noData;

	private long _unidentified;

	internal string remote_prefix { get; } = string.Empty;


	internal long current_connections { get; private set; }

	internal TcpRemotePrefixAccumulator(string remotePrefix)
	{
		remote_prefix = remotePrefix;
	}

	internal void Add(TcpConnectionFacts facts)
	{
		current_connections++;
		if (!facts.is_active)
		{
			_inactive++;
		}
		if (facts.has_no_data)
		{
			_noData++;
		}
		if (string.IsNullOrEmpty(facts.imei))
		{
			_unidentified++;
		}
	}

	internal TcpRemotePrefixStatus Build()
	{
		return new TcpRemotePrefixStatus
		{
			remote_prefix = remote_prefix,
			current_connections = current_connections,
			inactive_connections = _inactive,
			no_data_connections = _noData,
			unidentified_connections = _unidentified
		};
	}
}
