namespace VNET_AT_Backend.Main;

internal sealed class TcpRateBucket
{
	internal long second;

	internal long accepted;

	internal long disconnected;

	internal long received_bytes;

	internal long receive_callbacks;

	internal long short_lived;

	internal long closed_before_data;

	internal long invalid_protocol;

	internal long remote_closed;

	internal long socket_error;

	internal long invalid_protocol_reason;

	internal long processing_error;

	internal long server_shutdown;

	internal long idle_timeout;

	internal long other;

	internal void Reset(long currentSecond)
	{
		second = currentSecond;
		accepted = (disconnected = (received_bytes = (receive_callbacks = 0L)));
		short_lived = (closed_before_data = (invalid_protocol = 0L));
		remote_closed = (socket_error = (invalid_protocol_reason = 0L));
		processing_error = (server_shutdown = (idle_timeout = (other = 0L)));
	}
}
