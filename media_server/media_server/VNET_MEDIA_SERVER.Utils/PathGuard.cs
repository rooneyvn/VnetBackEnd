namespace VNET_MEDIA_SERVER.Utils;

public static class PathGuard
{
	private const string PARENT_DIR_TOKEN = "..";

	private const char UNIX_SEPARATOR = '/';

	private const char WINDOWS_SEPARATOR = '\\';

	public static bool IsUnsafePathPart(string value)
	{
		if (!value.Contains("..") && !value.Contains('/'))
		{
			return value.Contains('\\');
		}
		return true;
	}
}
