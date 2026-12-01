using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace VNET_REPORT_APIS.Utils;

public class AES
{
	private static byte[] keyAndIvBytes;

	static AES()
	{
		keyAndIvBytes = Encoding.UTF8.GetBytes("GYR76wZHjMtCRuVn");
	}

	public static string ByteArrayToHexString(byte[] ba)
	{
		return BitConverter.ToString(ba).Replace("-", "");
	}

	public static byte[] StringToByteArray(string hex)
	{
		string hex2 = hex;
		return (from x in Enumerable.Range(0, hex2.Length)
			where x % 2 == 0
			select Convert.ToByte(hex2.Substring(x, 2), 16)).ToArray();
	}

	public static string DecodeAndDecrypt(string cipherText)
	{
		return AesDecrypt(StringToByteArray(cipherText));
	}

	public static string EncryptAndEncode(string plaintext)
	{
		return ByteArrayToHexString(AesEncrypt(plaintext));
	}

	public static string AesDecrypt(byte[] inputBytes)
	{
		string plaintext = string.Empty;
		using MemoryStream memoryStream = new MemoryStream(inputBytes);
		using CryptoStream cryptoStream = new CryptoStream(memoryStream, GetCryptoAlgorithm().CreateDecryptor(keyAndIvBytes, keyAndIvBytes), CryptoStreamMode.Read);
		using StreamReader srDecrypt = new StreamReader(cryptoStream);
		return srDecrypt.ReadToEnd();
	}

	public static byte[] AesEncrypt(string inputText)
	{
		byte[] inputBytes = Encoding.UTF8.GetBytes(inputText);
		byte[] result = null;
		using MemoryStream memoryStream = new MemoryStream();
		using CryptoStream cryptoStream = new CryptoStream(memoryStream, GetCryptoAlgorithm().CreateEncryptor(keyAndIvBytes, keyAndIvBytes), CryptoStreamMode.Write);
		cryptoStream.Write(inputBytes, 0, inputBytes.Length);
		cryptoStream.FlushFinalBlock();
		return memoryStream.ToArray();
	}

	private static RijndaelManaged GetCryptoAlgorithm()
	{
		RijndaelManaged algorithm = new RijndaelManaged();
		algorithm.Padding = PaddingMode.PKCS7;
		algorithm.Mode = CipherMode.CBC;
		algorithm.KeySize = 128;
		algorithm.BlockSize = 128;
		return algorithm;
	}
}
