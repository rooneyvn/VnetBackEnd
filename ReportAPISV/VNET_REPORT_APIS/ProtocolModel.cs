using System.Collections.Generic;
using System.Linq;

namespace VNET_REPORT_APIS;

public class ProtocolModel
{
	public const string BGTVT = "BGTVT";

	public const string VNETGPS_2011 = "VNETGPS_2011";

	public const string VNETGPS_2014 = "VNETGPS_2014";

	public const string VNETLOG_2016 = "VNETLOG_2016";

	public const string VNETLOG_2018 = "VNETLOG_2018";

	public const string VNETGPS_TG102Li = "TG102Li";

	public const string VNETGPS_TG102 = "TG102";

	public const string VNETGPS_TG102_2014 = "TG102_2014";

	public const string CONCOX = "CONCOX";

	public const string CONCOX_GT02 = "GT02";

	public const string CONCOX_7878 = "CONCOX_7878";

	public const string CONCOX_HVT001 = "HVT001";

	public const string CONCOX_JV200 = "JV200";

	public const string CONCOX_KKSL = "KKSL";

	public const string CONCOX_OB22 = "OB22";

	public const string CONCOX_WETRACK = "WETRACK";

	public const string CONCOX_AT4 = "AT4";

	public const string CONCOX_CT10 = "CT10";

	public const string CONCOX_GT06N = "GT06N";

	public const string CONCOX_JM01 = "JM01";

	public const string CONCOX_VT03A = "VT03A";

	public const string CONCOX_TR07 = "TR07";

	public const string CONCOX_PROTRACK = "PROTRACK";

	public const string CONCOX_A064G = "A064G";

	public const string CONCOX_EV04 = "EV04";

	public const string CONCOX_GT03A = "GT03A";

	public const string CONCOX_GV40 = "GV40";

	public const string SINO_TRACK = "SINO_TRACK";

	public const string SINO_TRACK_ST901 = "ST901";

	public const string SINO_TRACK_GT102 = "GT102";

	public const string SINO_TRACK_LK720 = "LK720";

	public const string ITRIANGLE = "ITRIANGLE";

	public const string ITRIANGLE_TS101 = "TS101";

	public const string COBAN = "COBAN";

	public const string COBAN_TK103 = "TK103";

	public const string EASYROAD = "EASYROAD";

	public const string EASYROAD_GT08 = "GT08";

	public const string INSTEK = "INSTEK";

	public const string TELTONIKA = "TELTONIKA";

	public static string[] BGTVT_MODELS => new string[1] { "BGTVT" };

	public static string[] CONCOX_MODELS => new string[8] { "TG102E_WETRACK", "WETRACK", "JV200", "HVT001", "OB22", "AT4", "GT06N", "GT02" };

	public static string[] INSTEK_MODELS => new string[1] { "IST102" };

	public static string[] Models
	{
		get
		{
			List<string> models = new List<string>();
			string[] protocols = Protocols;
			for (int i = 0; i < protocols.Length; i++)
			{
				string[] modelsOfProtocol = GetModels(protocols[i]);
				for (int j = 0; j < modelsOfProtocol.Length; j++)
				{
					models.Add(modelsOfProtocol[j]);
				}
			}
			return models.ToArray();
		}
	}

	public static string[] Protocols => new string[7] { "VNETGPS_2011", "VNETGPS_2014", "CONCOX", "VNETLOG_2018", "TELTONIKA", "BGTVT", "INSTEK" };

	public static string[] TELTONIKA_MODELS => new string[1] { "FM3001" };

	public static string[] VNETGPS_2011_MODELS => new string[2] { "TG102", "TG102A" };

	public static string[] VNETGPS_2014_MODELS => new string[13]
	{
		"TG102_2014", "TG102A_2014", "TTAS01", "TG007", "NQ899", "EC126", "GH1199", "TG102S", "TG102SE", "TG102E",
		"TG102V", "TG102LE", "DHA18"
	};

	public static string[] VNETLOG_2018_MODELS => new string[2] { "NSHD2", "NSHD" };

	public static bool CheckModelByProtocol(string model = "", string protocol = "")
	{
		return GetModels(protocol.ToUpper()).Contains(model.ToUpper());
	}

	public static string DefineProtocol(string model)
	{
		string protocol = string.Empty;
		string[] protocols = Protocols;
		for (int i = 0; i < protocols.Length; i++)
		{
			if (GetModels(protocols[i]).Contains(model))
			{
				protocol = protocols[i];
				break;
			}
		}
		return protocol;
	}

	public static string[] GetModels(string protocol)
	{
		return protocol switch
		{
			"VNETGPS_2011" => VNETGPS_2011_MODELS, 
			"VNETGPS_2014" => VNETGPS_2014_MODELS, 
			"CONCOX" => CONCOX_MODELS, 
			"BGTVT" => BGTVT_MODELS, 
			"VNETLOG_2018" => VNETLOG_2018_MODELS, 
			"TELTONIKA" => TELTONIKA_MODELS, 
			"INSTEK" => INSTEK_MODELS, 
			_ => new string[0], 
		};
	}

	public static bool ModelSupported(string model = "")
	{
		return Models.Contains(model.ToUpper());
	}

	public static bool ProtocolSupported(string protocol = "")
	{
		return Protocols.Contains(protocol.ToUpper());
	}
}
