namespace VNET_AT_Backend.Processors.Kafka;

public class ThirdPartyIOState
{
	public bool Acc;

	public bool Ben;

	public bool Door;

	public bool Air;

	public bool Engine;

	public ThirdPartyIOState(byte state)
	{
		Acc = GetIO(1, state);
		Ben = GetIO(2, state);
		Door = GetIO(3, state);
		Air = GetIO(4, state);
		Engine = GetIO(5, state);
	}

	private static bool GetIO(int bitNumber, byte b)
	{
		return (b & (1 << bitNumber - 1)) != 0;
	}

	public int getAcc()
	{
		return Acc ? 1 : 0;
	}

	public int getBen()
	{
		return Ben ? 1 : 0;
	}

	public int getDoor()
	{
		return Door ? 1 : 0;
	}

	public int getAir()
	{
		return Air ? 1 : 0;
	}

	public int getEngine()
	{
		return Engine ? 1 : 0;
	}
}
