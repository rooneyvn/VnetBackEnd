using VNET_AT_Backend.Ultils;

namespace VNET_AT_Backend.Connectors;

public class TrackingVNDeviceState
{
	public int NONE;

	public int POWER;

	public int IGNITION;

	public int ENGINE;

	public int RUN;

	public int LOSTGPS;

	public int GEO_FENCE;

	public int BATTERY;

	public int BACK_LOG;

	public int BEN;

	public int PASSENGER;

	public int OVERSPEED;

	public int SLEEP_MODE;

	public int STOP_TOO_LONG;

	public int BEN_INVALID_POSITION;

	public int SOS;

	public int TEMPERATURE;

	public int DOOR;

	public int SIDEDOOR;

	public int AIR_CONDITION;

	public int GPRS_LOST;

	public int CONTAINER;

	public int IMAGE;

	public int FUEL;

	public int START_DAY;

	public int CARGO;

	public int RFID_TAG;

	public int DRIVER;

	public int WORK;

	public int BON_QUAY_TRON;

	public int BON_QUAY_DO;

	public int CUT_OIL;

	public int ON_SIREN;

	public int DRIVER_10H;

	public int DRIVER_4H;

	public int SCHEDULE;

	public int OVER_TEMPERATURE;

	public int OIL_PRESSURE_OVER;

	public int COOLANT_TEMPERATURE_OVER;

	public TrackingVNDeviceState(ulong S)
	{
		int length = 63;
		string bin_str = MF.ToBinaryString64(S);
		NONE = ((bin_str[length] != '0') ? 1 : 0);
		POWER = ((bin_str[length] != '0') ? 1 : 0);
		IGNITION = ((bin_str[length - 1] != '0') ? 1 : 0);
		ENGINE = ((bin_str[length - 2] != '0') ? 1 : 0);
		RUN = ((bin_str[length - 3] != '0') ? 1 : 0);
		LOSTGPS = ((bin_str[length - 4] != '0') ? 1 : 0);
		GEO_FENCE = ((bin_str[length - 5] != '0') ? 1 : 0);
		BATTERY = ((bin_str[length - 6] != '0') ? 1 : 0);
		BACK_LOG = ((bin_str[length - 7] != '0') ? 1 : 0);
		BEN = ((bin_str[length - 8] != '0') ? 1 : 0);
		PASSENGER = ((bin_str[length - 9] != '0') ? 1 : 0);
		OVERSPEED = ((bin_str[length - 10] != '0') ? 1 : 0);
		SLEEP_MODE = ((bin_str[length - 11] != '0') ? 1 : 0);
		STOP_TOO_LONG = ((bin_str[length - 12] != '0') ? 1 : 0);
		BEN_INVALID_POSITION = ((bin_str[length - 13] != '0') ? 1 : 0);
		SOS = ((bin_str[length - 14] != '0') ? 1 : 0);
		TEMPERATURE = ((bin_str[length - 15] != '0') ? 1 : 0);
		DOOR = ((bin_str[length - 16] != '0') ? 1 : 0);
		SIDEDOOR = ((bin_str[length - 17] != '0') ? 1 : 0);
		AIR_CONDITION = ((bin_str[length - 18] != '0') ? 1 : 0);
		GPRS_LOST = ((bin_str[length - 19] != '0') ? 1 : 0);
		CONTAINER = ((bin_str[length - 20] != '0') ? 1 : 0);
		IMAGE = ((bin_str[length - 21] != '0') ? 1 : 0);
		FUEL = ((bin_str[length - 22] != '0') ? 1 : 0);
		START_DAY = ((bin_str[length - 23] != '0') ? 1 : 0);
		CARGO = ((bin_str[length - 24] != '0') ? 1 : 0);
		RFID_TAG = ((bin_str[length - 25] != '0') ? 1 : 0);
		DRIVER = ((bin_str[length - 26] != '0') ? 1 : 0);
		WORK = ((bin_str[length - 27] != '0') ? 1 : 0);
		BON_QUAY_TRON = ((bin_str[length - 28] != '0') ? 1 : 0);
		BON_QUAY_DO = ((bin_str[length - 29] != '0') ? 1 : 0);
		CUT_OIL = ((bin_str[length - 30] != '0') ? 1 : 0);
		ON_SIREN = ((bin_str[length - 31] != '0') ? 1 : 0);
		DRIVER_10H = ((bin_str[length - 32] != '0') ? 1 : 0);
		DRIVER_4H = ((bin_str[length - 33] != '0') ? 1 : 0);
		SCHEDULE = ((bin_str[length - 34] != '0') ? 1 : 0);
		OVER_TEMPERATURE = ((bin_str[length - 35] != '0') ? 1 : 0);
		OIL_PRESSURE_OVER = ((bin_str[length - 36] != '0') ? 1 : 0);
		COOLANT_TEMPERATURE_OVER = ((bin_str[length - 37] != '0') ? 1 : 0);
	}
}
