using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using SharpCompress.Archives;
using SharpCompress.Common;
using VNET_AT_Backend.Models.Common;

namespace VNET_AT_Backend.Ultils;

public class MF
{
	public static int[] crctab16 = new int[256]
	{
		0, 4489, 8978, 12955, 17956, 22445, 25910, 29887, 35912, 40385,
		44890, 48851, 51820, 56293, 59774, 63735, 4225, 264, 13203, 8730,
		22181, 18220, 30135, 25662, 40137, 36160, 49115, 44626, 56045, 52068,
		63999, 59510, 8450, 12427, 528, 5017, 26406, 30383, 17460, 21949,
		44362, 48323, 36440, 40913, 60270, 64231, 51324, 55797, 12675, 8202,
		4753, 792, 30631, 26158, 21685, 17724, 48587, 44098, 40665, 36688,
		64495, 60006, 55549, 51572, 16900, 21389, 24854, 28831, 1056, 5545,
		10034, 14011, 52812, 57285, 60766, 64727, 34920, 39393, 43898, 47859,
		21125, 17164, 29079, 24606, 5281, 1320, 14259, 9786, 57037, 53060,
		64991, 60502, 39145, 35168, 48123, 43634, 25350, 29327, 16404, 20893,
		9506, 13483, 1584, 6073, 61262, 65223, 52316, 56789, 43370, 47331,
		35448, 39921, 29575, 25102, 20629, 16668, 13731, 9258, 5809, 1848,
		65487, 60998, 56541, 52564, 47595, 43106, 39673, 35696, 33800, 38273,
		42778, 46739, 49708, 54181, 57662, 61623, 2112, 6601, 11090, 15067,
		20068, 24557, 28022, 31999, 38025, 34048, 47003, 42514, 53933, 49956,
		61887, 57398, 6337, 2376, 15315, 10842, 24293, 20332, 32247, 27774,
		42250, 46211, 34328, 38801, 58158, 62119, 49212, 53685, 10562, 14539,
		2640, 7129, 28518, 32495, 19572, 24061, 46475, 41986, 38553, 34576,
		62383, 57894, 53437, 49460, 14787, 10314, 6865, 2904, 32743, 28270,
		23797, 19836, 50700, 55173, 58654, 62615, 32808, 37281, 41786, 45747,
		19012, 23501, 26966, 30943, 3168, 7657, 12146, 16123, 54925, 50948,
		62879, 58390, 37033, 33056, 46011, 41522, 23237, 19276, 31191, 26718,
		7393, 3432, 16371, 11898, 59150, 63111, 50204, 54677, 41258, 45219,
		33336, 37809, 27462, 31439, 18516, 23005, 11618, 15595, 3696, 8185,
		63375, 58886, 54429, 50452, 45483, 40994, 37561, 33584, 31687, 27214,
		22741, 18780, 15843, 11370, 7921, 3960
	};

	private const string GPS_DATE_FORMAT = "ddMMyy";

	private const string GPS_DATETIME_FORMAT = "ddMMyyHHmmss";

	private const int GPS_DATE_LENGTH = 6;

	private const int GPS_DATETIME_LENGTH = 12;

	private const int FIRST_FIRMWARE_BUGGY_MONTH = 10;

	private const int LAST_MONTH_SHIFTED_BY_FIRMWARE_BUG = 2;

	private const int MAX_GPS_DATE_DEVIATION_DAYS = 365;

	public static double CalMinute(DateTime Time1, DateTime Time2)
	{
		double totalMinutes = 0.0;
		try
		{
			totalMinutes = Time2.Subtract(Time1).TotalMinutes;
		}
		catch (Exception)
		{
		}
		return totalMinutes;
	}

	public static double CalcDistance(double Lat1, double Long1, double Lat2, double Long2)
	{
		double minValue = double.MinValue;
		double d = Lat1 * (Math.PI / 180.0);
		double num3 = Long1 * (Math.PI / 180.0);
		double num4 = Lat2 * (Math.PI / 180.0);
		double num5 = Long2 * (Math.PI / 180.0);
		double num6 = num5 - num3;
		double num7 = num4 - d;
		double num8 = Math.Pow(Math.Sin(num7 / 2.0), 2.0) + Math.Cos(d) * Math.Cos(num4) * Math.Pow(Math.Sin(num6 / 2.0), 2.0);
		double num9 = 2.0 * Math.Atan2(Math.Sqrt(num8), Math.Sqrt(1.0 - num8));
		minValue = 6376.5 * num9;
		if (minValue < 0.0)
		{
			minValue = 0.0;
		}
		return minValue;
	}

	public static int GetCrc16(byte[] package, int length)
	{
		int fcs = 65535;
		for (int i = 0; i < length; i++)
		{
			fcs = (fcs >> 8) ^ crctab16[(fcs ^ package[i]) & 0xFF];
		}
		return ~fcs & 0xFFFF;
	}

	public static bool CheckPackageCRC(byte[] package)
	{
		bool result = false;
		int len = package.Length;
		int calculatedCRC = GetCrc16(package, len - 4);
		int packageCRC = package[len - 3] * 256 + package[len - 4];
		if (calculatedCRC - packageCRC == 0)
		{
			return true;
		}
		return false;
	}

	public static string ReverseByte(string hexString)
	{
		byte[] array = HexToBytesVnet(hexString);
		Array.Reverse(array);
		return BitConverter.ToString(array, 0, array.Length).Replace("-", string.Empty);
	}

	public static byte[] HexToBytesVnet(string hexString)
	{
		if (hexString == null)
		{
			throw new ArgumentNullException("hexString");
		}
		if (((uint)hexString.Length & (true ? 1u : 0u)) != 0)
		{
			throw new ArgumentOutOfRangeException("hexString", hexString, "hexString must contain an even number of characters.");
		}
		byte[] buffer = new byte[hexString.Length / 2];
		for (int i = 0; i < hexString.Length; i += 2)
		{
			buffer[i / 2] = byte.Parse(hexString.Substring(i, 2), NumberStyles.HexNumber);
		}
		return buffer;
	}

	public static byte[] HexStringToByteArray(string hex)
	{
		string hex2 = hex;
		return (from x in Enumerable.Range(0, hex2.Length)
			where x % 2 == 0
			select Convert.ToByte(hex2.Substring(x, 2), 16)).ToArray();
	}

	public static double HexStringToLatitude(string BCDHexString)
	{
		double a = double.Parse(BCDHexString.Substring(0, 2));
		double b = double.Parse(BCDHexString.Substring(2, 2));
		double c = double.Parse(BCDHexString.Substring(4, 4));
		return a + (b + c / 10000.0) / 60.0;
	}

	public static double HexStringToLongitude(string BCDHexString)
	{
		double a = double.Parse(BCDHexString.Substring(0, 3));
		double b = double.Parse(BCDHexString.Substring(3, 2));
		double c = double.Parse(BCDHexString.Substring(5, 5));
		return a + (b + c / 100000.0) / 60.0;
	}

	public static string RemoveSpecialChar(string oldString)
	{
		return Regex.Replace(oldString, "[^0-9A-Za-z _-]", "");
	}

	public static bool StringIsHex(string hexString)
	{
		return Regex.IsMatch(hexString.Trim(), "\\A\\b[0-9a-fA-F]+\\b\\Z");
	}

	public static string FixDateMonth00Error(string DateMonth)
	{
		return FixDateMonth00Error(DateMonth, DateTime.Now);
	}

	public static string FixDateMonth00Error(string DateMonth, DateTime now)
	{
		if (DateMonth == null || DateMonth.Length != 6)
		{
			return now.ToString("ddMMyy");
		}
		return FixGpsDate(FixFirmwareMonth(DateMonth, now), now);
	}

	private static string FixFirmwareMonth(string DateMonth, DateTime now)
	{
		string deviceMonth = DateMonth.Substring(2, 2);
		bool isMonth0 = deviceMonth == "00";
		int deviceMonthNumber;
		bool isShiftedEndOfYearMonth = now.Month >= 10 && int.TryParse(deviceMonth, out deviceMonthNumber) && deviceMonthNumber >= 1 && deviceMonthNumber <= 2;
		if (!isMonth0 && !isShiftedEndOfYearMonth)
		{
			return DateMonth;
		}
		return DateMonth.Remove(2, 2).Insert(2, now.ToString("MM"));
	}

	private static string FixGpsDate(string DateMonth, DateTime now)
	{
		if (!DateTime.TryParseExact(DateMonth, "ddMMyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gpsDate) || Math.Abs((gpsDate - now.Date).TotalDays) > 365.0)
		{
			return now.ToString("ddMMyy");
		}
		return DateMonth;
	}

	public static DateTime ParseGpsDateTime(string dateTimeStr, DateTime now)
	{
		if (dateTimeStr == null || dateTimeStr.Length != 12)
		{
			throw new FormatException("Invalid GPS datetime `" + dateTimeStr + "`, expected ddMMyyHHmmss");
		}
		string fixedDate = FixDateMonth00Error(dateTimeStr.Substring(0, 6), now);
		string fixedDateTime = fixedDate + dateTimeStr.Substring(6);
		return DateTime.ParseExact(fixedDateTime, "ddMMyyHHmmss", CultureInfo.InvariantCulture);
	}

	public static int CheckInput(int iInput, int iInputType)
	{
		int num = 0;
		int num2 = Convert.ToInt16(Math.Pow(2.0, iInputType));
		if ((iInput & num2) != 0)
		{
			num = 1;
		}
		return num;
	}

	public static double LatLong2WPT(string slatlon, bool lat)
	{
		double num = 0.0;
		if (slatlon.Length > 0)
		{
			bool flag = slatlon.Substring(0, 1) == "-";
			double num2;
			double num3;
			if (flag)
			{
				if (lat)
				{
					num2 = Convert.ToDouble(slatlon.Substring(1, 2));
					num3 = Convert.ToDouble(slatlon.Substring(3, 2) + "." + slatlon.Substring(slatlon.Length - 4, 4));
				}
				else
				{
					num2 = Convert.ToDouble(slatlon.Substring(1, 3));
					num3 = Convert.ToDouble(slatlon.Substring(4, 2) + "." + slatlon.Substring(slatlon.Length - 4, 4));
				}
			}
			else if (lat)
			{
				num2 = Convert.ToDouble(slatlon.Substring(0, 2));
				num3 = Convert.ToDouble(slatlon.Substring(2, 2) + "." + slatlon.Substring(slatlon.Length - 4, 4));
			}
			else
			{
				num2 = Convert.ToDouble(slatlon.Substring(0, 3));
				num3 = Convert.ToDouble(slatlon.Substring(3, 2) + "." + slatlon.Substring(slatlon.Length - 4, 4));
			}
			return (num2 + num3 / 60.0) * (flag ? (-1.0) : 1.0);
		}
		return num;
	}

	public static double LatToWPT(string slat)
	{
		return LatLong2WPT(slat, lat: true);
	}

	public static double LongToWPT(string lon)
	{
		double longitude = LatLong2WPT(lon, lat: false);
		if (longitude > 180.0 || longitude < -180.0)
		{
			longitude /= 10.0;
		}
		return longitude;
	}

	public static string IntToBin(int value)
	{
		return Convert.ToString(value, 2);
	}

	public static int ParseGsmPercent(int gsmSignal)
	{
		int percent = 0;
		if (gsmSignal < 0)
		{
			gsmSignal = 0;
		}
		if (gsmSignal >= 99)
		{
			gsmSignal = 0;
		}
		gsmSignal *= 100;
		return Convert.ToInt32(gsmSignal / 31);
	}

	public static double ParseBatteryPercentFromVoltage(double batteryVoltage)
	{
		double percent = 0.0;
		if (batteryVoltage <= 0.0)
		{
			return percent;
		}
		if (batteryVoltage >= 4.13)
		{
			return 100.0;
		}
		if (batteryVoltage >= 4.09)
		{
			return 95.0;
		}
		if (batteryVoltage >= 4.06)
		{
			return 90.0;
		}
		if (batteryVoltage >= 4.02)
		{
			return 85.0;
		}
		if (batteryVoltage >= 3.96)
		{
			return 80.0;
		}
		if (batteryVoltage >= 3.93)
		{
			return 75.0;
		}
		if (batteryVoltage >= 3.9)
		{
			return 70.0;
		}
		if (batteryVoltage >= 3.87)
		{
			return 65.0;
		}
		if (batteryVoltage >= 3.84)
		{
			return 60.0;
		}
		if (batteryVoltage >= 3.82)
		{
			return 55.0;
		}
		if (batteryVoltage >= 3.8)
		{
			return 50.0;
		}
		if (batteryVoltage >= 3.78)
		{
			return 45.0;
		}
		if (batteryVoltage >= 3.76)
		{
			return 40.0;
		}
		if (batteryVoltage >= 3.75)
		{
			return 35.0;
		}
		if (batteryVoltage >= 3.74)
		{
			return 30.0;
		}
		if (batteryVoltage >= 3.73)
		{
			return 25.0;
		}
		if (batteryVoltage >= 3.71)
		{
			return 20.0;
		}
		if (batteryVoltage >= 3.67)
		{
			return 15.0;
		}
		if (batteryVoltage >= 3.62)
		{
			return 10.0;
		}
		if (batteryVoltage >= 3.55)
		{
			return 5.0;
		}
		return 0.0;
	}

	public static string HexToStr(string s)
	{
		byte[] bytes = new byte[s.Length / 2];
		int num = 0;
		for (int i = 0; i < s.Length; i += 2)
		{
			bytes[num++] = Convert.ToByte(s.Substring(i, 2), 16);
		}
		return Encoding.Default.GetString(bytes);
	}

	public static byte[] HexStringToBytes(string hex)
	{
		int length = hex.Length;
		byte[] bytes = new byte[length / 2];
		for (int i = 0; i < length; i += 2)
		{
			bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
		}
		return bytes;
	}

	public static string HexToString(string hexString)
	{
		byte[] bytes = HexStringToBytes(hexString);
		string normalString = Encoding.UTF8.GetString(bytes);
		return normalString.Trim('\0');
	}

	public static string FindSimNo(string message, string regex = "(?<=SMS:)(.*?)(?=,)")
	{
		string result = string.Empty;
		Regex rgx = new Regex(regex);
		return rgx.Match(message).Value;
	}

	public static string FindContentSimStatus(string message, string regex = "(?<=SMS:.*\\,)(.*)")
	{
		string result = string.Empty;
		Regex rgx = new Regex(regex);
		return rgx.Match(message).Value;
	}

	public static string FindContent(string message, string regex)
	{
		string result = string.Empty;
		Regex rgx = new Regex(regex);
		return rgx.Match(message).Value;
	}

	public static int SetBit(int value, bool status, int pos)
	{
		value = ((!status) ? (value & ~(1 << pos)) : (value | (1 << pos)));
		return value;
	}

	public static bool GetBit(int value, int pos)
	{
		return (value & (1 << pos - 1)) != 0;
	}

	public static int SetBit(int value, int pos, bool status)
	{
		value = ((!status) ? (value & ~(1 << pos)) : (value | (1 << pos)));
		return value;
	}

	public static long ToTimestamp(DateTime dateTime)
	{
		return (long)(dateTime - new DateTime(1970, 1, 1, 0, 0, 0)).TotalSeconds;
	}

	public static bool CheckNumberplate(string numberplate, out string numberplateProcessed)
	{
		numberplateProcessed = numberplate;
		if (!string.IsNullOrEmpty(numberplate))
		{
			string regexReplace = "[^a-zA-Z0-9]";
			Regex rgx = new Regex(regexReplace);
			numberplateProcessed = rgx.Replace(numberplate, "").ToUpper();
			string regex = "^[0-9]{2}[A-Z]{1,2}[0-9]{4,5}$";
			return Regex.Match(numberplateProcessed, regex, RegexOptions.IgnoreCase).Success;
		}
		return false;
	}

	public static string RemoveUnicode(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		string[] arr1 = new string[67]
		{
			"á", "à", "ả", "ã", "ạ", "â", "ấ", "ầ", "ẩ", "ẫ",
			"ậ", "ă", "ắ", "ằ", "ẳ", "ẵ", "ặ", "đ", "é", "è",
			"ẻ", "ẽ", "ẹ", "ê", "ế", "ề", "ể", "ễ", "ệ", "í",
			"ì", "ỉ", "ĩ", "ị", "ó", "ò", "ỏ", "õ", "ọ", "ô",
			"ố", "ồ", "ổ", "ỗ", "ộ", "ơ", "ớ", "ờ", "ở", "ỡ",
			"ợ", "ú", "ù", "ủ", "ũ", "ụ", "ư", "ứ", "ừ", "ử",
			"ữ", "ự", "ý", "ỳ", "ỷ", "ỹ", "ỵ"
		};
		string[] arr2 = new string[67]
		{
			"a", "a", "a", "a", "a", "a", "a", "a", "a", "a",
			"a", "a", "a", "a", "a", "a", "a", "d", "e", "e",
			"e", "e", "e", "e", "e", "e", "e", "e", "e", "i",
			"i", "i", "i", "i", "o", "o", "o", "o", "o", "o",
			"o", "o", "o", "o", "o", "o", "o", "o", "o", "o",
			"o", "u", "u", "u", "u", "u", "u", "u", "u", "u",
			"u", "u", "y", "y", "y", "y", "y"
		};
		for (int i = 0; i < arr1.Length; i++)
		{
			text = text.Replace(arr1[i], arr2[i]);
			text = text.Replace(arr1[i].ToUpper(), arr2[i].ToUpper());
		}
		return text;
	}

	public static object RawDeserialize(byte[] rawData, int position, Type anyType)
	{
		int rawsize = Marshal.SizeOf(anyType);
		if (rawsize > rawData.Length)
		{
			return null;
		}
		nint buffer = Marshal.AllocHGlobal(rawsize);
		Marshal.Copy(rawData, position, buffer, rawsize);
		object retobj = Marshal.PtrToStructure(buffer, anyType);
		Marshal.FreeHGlobal(buffer);
		return retobj;
	}

	public static int ConvertBase64ByteToInt(byte[] strByteHex)
	{
		int intValue = 0;
		string hex = BitConverter.ToString(strByteHex).Replace("-", string.Empty);
		return int.Parse(hex, NumberStyles.HexNumber);
	}

	public static string ConvertBase64ByteToString(byte[] strByteHex)
	{
		return BitConverter.ToString(strByteHex).Replace("-", string.Empty);
	}

	public static int ParseGsmPercentConcox(int gsmLevel)
	{
		int percent = 0;
		return gsmLevel switch
		{
			0 => 0, 
			1 => 25, 
			2 => 50, 
			3 => 75, 
			4 => 100, 
			_ => 0, 
		};
	}

	public static string ComputeMD5Hash(string input)
	{
		using MD5 md5 = MD5.Create();
		byte[] inputBytes = Encoding.UTF8.GetBytes(input);
		byte[] hashBytes = md5.ComputeHash(inputBytes);
		return Convert.ToHexString(hashBytes).ToLower();
	}

	public static string EncryptPass(string input)
	{
		using MD5 md5 = MD5.Create();
		byte[] inputBytes = Encoding.UTF8.GetBytes(input);
		byte[] hashBytes = md5.ComputeHash(inputBytes);
		return Convert.ToBase64String(hashBytes);
	}

	public static string Base64Encode(string plainText)
	{
		byte[] plainTextBytes = Encoding.UTF8.GetBytes(plainText);
		return Convert.ToBase64String(plainTextBytes);
	}

	public static string Base64Decode(string base64EncodedData)
	{
		byte[] base64EncodedBytes = Convert.FromBase64String(base64EncodedData);
		return Encoding.UTF8.GetString(base64EncodedBytes);
	}

	public static double CalFuellevel(ZData zdata)
	{
		if (zdata.input5 > 0)
		{
			return (double)zdata.input5 / 10.0;
		}
		if (zdata.input8 > 0)
		{
			return (double)zdata.input8 / 10.0;
		}
		if (zdata.input15 > 0)
		{
			return (double)zdata.input15 / 10.0;
		}
		return 0.0;
	}

	public static void ExtractArchives(string folderPath)
	{
		IEnumerable<string> archiveFiles = from f in Directory.GetFiles(folderPath, "*.*", SearchOption.TopDirectoryOnly)
			where f.EndsWith(".zip") || f.EndsWith(".rar")
			select f;
		foreach (string archivePath in archiveFiles)
		{
			string fileName = Path.GetFileNameWithoutExtension(archivePath);
			string extractPath = Path.Combine(folderPath, fileName);
			if (Directory.Exists(extractPath))
			{
				continue;
			}
			Directory.CreateDirectory(extractPath);
			if (archivePath.EndsWith(".zip"))
			{
				ZipFile.ExtractToDirectory(archivePath, extractPath);
			}
			else
			{
				if (!archivePath.EndsWith(".rar"))
				{
					continue;
				}
				using IArchive archive = ArchiveFactory.Open(archivePath);
				foreach (IArchiveEntry entry2 in archive.Entries.Where((IArchiveEntry entry) => !entry.IsDirectory))
				{
					entry2.WriteToDirectory(extractPath, new ExtractionOptions
					{
						ExtractFullPath = true,
						Overwrite = true
					});
				}
			}
		}
	}

	public static string GetClientIp(HttpContext context)
	{
		if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedIps))
		{
			string ip = forwardedIps.FirstOrDefault();
			if (!string.IsNullOrWhiteSpace(ip))
			{
				return ip.Split(',').First().Trim();
			}
		}
		string remoteIp = context.Connection.RemoteIpAddress?.ToString();
		if (remoteIp == "::1")
		{
			remoteIp = "127.0.0.1";
		}
		return remoteIp ?? "Unknown";
	}

	public static string ToBinaryString64(ulong value)
	{
		char[] bits = new char[64];
		for (int i = 63; i >= 0; i--)
		{
			bits[63 - i] = (((value & (ulong)(1L << i)) != 0L) ? '1' : '0');
		}
		return new string(bits);
	}

	public static List<ZData> FilterAnomalousPoints(List<ZData> zdatas)
	{
		if (zdatas == null || zdatas.Count < 2)
		{
			return zdatas ?? new List<ZData>();
		}
		List<ZData> result = new List<ZData>();
		result.Add(zdatas[0]);
		for (int i = 1; i < zdatas.Count; i++)
		{
			ZData prev = result.Last();
			ZData curr = zdatas[i];
			double d = CalcDistance(prev.latitude, prev.longitude, curr.latitude, curr.longitude);
			double timeDiffHours = (curr.timestamp - prev.timestamp).TotalHours;
			if (timeDiffHours > 0.0)
			{
				double impliedSpeed = d / timeDiffHours;
				if (impliedSpeed > (double)Constants.maxSpeed)
				{
					continue;
				}
			}
			if (result.Count >= 2)
			{
				ZData p1 = result[result.Count - 2];
				ZData p2 = prev;
				ZData p3 = curr;
				double d2 = CalcDistance(p1.latitude, p1.longitude, p2.latitude, p2.longitude);
				double d4 = CalcDistance(p2.latitude, p2.longitude, p3.latitude, p3.longitude);
				double d3 = CalcDistance(p1.latitude, p1.longitude, p3.latitude, p3.longitude);
				if (d3 > 0.01 && (d2 + d4) / d3 > 3.0)
				{
					result.RemoveAt(result.Count - 1);
					result.Add(curr);
					continue;
				}
				double bearing12 = CalcBearing(p1.latitude, p1.longitude, p2.latitude, p2.longitude);
				double bearing13 = CalcBearing(p2.latitude, p2.longitude, p3.latitude, p3.longitude);
				double bearingDelta = Math.Abs(bearing12 - bearing13);
				if (bearingDelta > 180.0)
				{
					bearingDelta = 360.0 - bearingDelta;
				}
				if (bearingDelta > 160.0 && d2 > 0.05 && d4 > 0.05)
				{
					result.RemoveAt(result.Count - 1);
					result.Add(curr);
					continue;
				}
			}
			result.Add(curr);
		}
		return result;
	}

	public static double CalcBearing(double lat1, double lon1, double lat2, double lon2)
	{
		double dLon = (lon2 - lon1) * Math.PI / 180.0;
		double lat1Rad = lat1 * Math.PI / 180.0;
		double lat2Rad = lat2 * Math.PI / 180.0;
		double y = Math.Sin(dLon) * Math.Cos(lat2Rad);
		double x = Math.Cos(lat1Rad) * Math.Sin(lat2Rad) - Math.Sin(lat1Rad) * Math.Cos(lat2Rad) * Math.Cos(dLon);
		return (Math.Atan2(y, x) * 180.0 / Math.PI + 360.0) % 360.0;
	}
}
