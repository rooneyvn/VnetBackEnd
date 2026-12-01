using System;
using VNET_AT_Backend.Models.Monitoring;

namespace VNET_AT_Backend.Main;

internal sealed class TcpRateTotals
{
	internal long accepted;

	internal long accepted_peak;

	internal long disconnected;

	internal long disconnected_peak;

	internal long received_bytes;

	internal long receive_callbacks;

	internal long short_lived;

	internal long closed_before_data;

	internal long invalid_protocol;

	internal TcpDisconnectReasonStatus disconnect_reasons { get; } = new TcpDisconnectReasonStatus();


	internal void Add(TcpRateBucket bucket)
	{
		accepted += bucket.accepted;
		accepted_peak = Math.Max(accepted_peak, bucket.accepted);
		disconnected += bucket.disconnected;
		disconnected_peak = Math.Max(disconnected_peak, bucket.disconnected);
		received_bytes += bucket.received_bytes;
		receive_callbacks += bucket.receive_callbacks;
		short_lived += bucket.short_lived;
		closed_before_data += bucket.closed_before_data;
		invalid_protocol += bucket.invalid_protocol;
		disconnect_reasons.remote_closed += bucket.remote_closed;
		disconnect_reasons.socket_error += bucket.socket_error;
		disconnect_reasons.invalid_protocol += bucket.invalid_protocol_reason;
		disconnect_reasons.processing_error += bucket.processing_error;
		disconnect_reasons.server_shutdown += bucket.server_shutdown;
		disconnect_reasons.idle_timeout += bucket.idle_timeout;
		disconnect_reasons.other += bucket.other;
	}
}
