using System;

namespace VNET_MEDIA_SERVER.Models;

public static class MediaConstants
{
	public const string DATE_DIR_FORMAT = "yy-MM-dd";

	public const string DATE_DIR_FORMAT_LONG = "yyyy-MM-dd";

	public static readonly string[] DATE_DIR_FORMATS = new string[2] { "yy-MM-dd", "yyyy-MM-dd" };

	public const string RESPONSE_DATETIME_FORMAT = "yyyy-MM-dd HH:mm:ss";

	public static readonly TimeSpan VN_UTC_OFFSET = TimeSpan.FromHours(7.0);

	public const string JPEG_MIME_TYPE = "image/jpeg";

	public static readonly string[] IMAGE_EXTENSIONS = new string[2] { ".jpg", ".jpeg" };

	public const string DEBUG_DATE_DIR_FORMAT = "%y-%m-%d";

	public static readonly string[] DEBUG_IMAGE_PATTERNS = new string[2] { "*.jpg", "*.jpeg" };
}
