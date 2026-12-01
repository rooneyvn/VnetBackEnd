using System;
using System.Security.Cryptography;
using System.Text;

namespace VNET_KAFKA_HANDLE.Utils;

public class MF
{
	public static string MD5Hash(string input)
	{
		StringBuilder hash = new StringBuilder();
		MD5CryptoServiceProvider md5provider = new MD5CryptoServiceProvider();
		byte[] bytes = md5provider.ComputeHash(new UTF8Encoding().GetBytes(input));
		for (int i = 0; i < bytes.Length; i++)
		{
			hash.Append(bytes[i].ToString("x2"));
		}
		return hash.ToString();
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

	public static decimal GetRandomNumber(decimal maximum, decimal minimum)
	{
		Random random = new Random();
		return (decimal)random.NextDouble() * (maximum - minimum) + minimum;
	}
}
