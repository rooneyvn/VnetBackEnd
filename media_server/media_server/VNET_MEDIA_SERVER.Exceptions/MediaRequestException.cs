using System;

namespace VNET_MEDIA_SERVER.Exceptions;

public class MediaRequestException : Exception
{
	public int status_code { get; } = 400;


	public MediaRequestException(int statusCode, string message)
		: base(message)
	{
		status_code = statusCode;
	}
}
