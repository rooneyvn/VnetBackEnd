using System;
using System.Collections.Generic;
using System.Globalization;
using VNET_MEDIA_SERVER.Exceptions;
using VNET_MEDIA_SERVER.Models;
using VNET_MEDIA_SERVER.Models.Image;

namespace VNET_MEDIA_SERVER.Utils;

public static class ImageListQueryParser
{
	private const string QUERY_DATETIME_FORMAT = "yyyy-M-d H:m:s";

	private const string ORDER_ASC = "asc";

	private const string ORDER_DESC = "desc";

	private const int DEFAULT_PAGE_NO = 1;

	private const NumberStyles PYTHON_INT_STYLE = NumberStyles.Integer;

	public static ImageListQuery Parse(ImageListRequest request, int maxDays = 0)
	{
		string imei = Require(request.imei, "Missing imei parameter");
		string timeFrom = Require(request.from, "Missing from parameter");
		string timeTo = Require(request.to, "Missing to parameter");
		if (PathGuard.IsUnsafePathPart(imei))
		{
			throw BadRequest("Invalid imei");
		}
		string orderBy = (request.order_by ?? "asc").ToLowerInvariant();
		if (orderBy != "asc" && orderBy != "desc")
		{
			throw BadRequest("Invalid order_by parameter. Use 'asc' or 'desc'");
		}
		int pageNo = TryParseInt(request.page_no).GetValueOrDefault(1);
		if (pageNo < 1)
		{
			throw BadRequest("page_no must be greater than or equal to 1");
		}
		DateTime parsedFrom = ParseQueryDateTime(timeFrom);
		DateTime parsedTo = ParseQueryDateTime(timeTo);
		// Chan khoang thoi gian qua dai: moi ngay = 2 ten thu muc x so base dir lan kiem tra dia
		if (maxDays > 0 && (parsedTo.Date - parsedFrom.Date).TotalDays + 1 > maxDays)
		{
			throw BadRequest($"Time range too long. Maximum is {maxDays} days");
		}
		return new ImageListQuery
		{
			imei = imei,
			channel = (request.prefix ?? string.Empty),
			time_from = parsedFrom,
			time_to = parsedTo,
			page_size = TryParseInt(request.page_size),
			page_no = pageNo,
			is_descending = (orderBy == "desc")
		};
	}

	public static List<string> DateDirsInRange(DateTime timeFrom, DateTime timeTo)
	{
		List<string> dirs = new List<string>();
		DateTime day = timeFrom.Date;
		while (day <= timeTo.Date)
		{
			string[] dATE_DIR_FORMATS = MediaConstants.DATE_DIR_FORMATS;
			foreach (string format in dATE_DIR_FORMATS)
			{
				dirs.Add(day.ToString(format, CultureInfo.InvariantCulture));
			}
			day = day.AddDays(1.0);
		}
		return dirs;
	}

	private static DateTime ParseQueryDateTime(string value)
	{
		if (DateTime.TryParseExact(value, "yyyy-M-d H:m:s", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
		{
			return result;
		}
		throw BadRequest("Invalid date format. Use yyyy-MM-dd HH:mm:ss");
	}

	private static int? TryParseInt(string? value)
	{
		if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return null;
		}
		return result;
	}

	private static string Require(string? value, string message)
	{
		if (!string.IsNullOrEmpty(value))
		{
			return value;
		}
		throw BadRequest(message);
	}

	private static MediaRequestException BadRequest(string message)
	{
		return new MediaRequestException(400, message);
	}
}
