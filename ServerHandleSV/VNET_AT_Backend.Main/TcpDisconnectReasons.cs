namespace VNET_AT_Backend.Main;

public static class TcpDisconnectReasons
{
	public const string REMOTE_CLOSED = "remote_closed";

	public const string SOCKET_ERROR = "socket_error";

	public const string INVALID_PROTOCOL = "invalid_protocol";

	public const string PROCESSING_ERROR = "processing_error";

	public const string SERVER_SHUTDOWN = "server_shutdown";

	public const string IDLE_TIMEOUT = "idle_timeout";

	public const string OTHER = "other";
}
