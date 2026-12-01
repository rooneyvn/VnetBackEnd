namespace VNET_AT_Backend.Processors.Aithings;

public class AithingsMeasurementPackage : AithingsPackage
{
	public int input1 { get; set; }

	public int input2 { get; set; }

	public int input3 { get; set; }

	public int input4 { get; set; }

	public int input5 { get; set; }

	public int input6 { get; set; }

	public int input7 { get; set; }

	public int input8 { get; set; }

	public int input9 { get; set; }

	public int input10 { get; set; }

	public int input11 { get; set; }

	public int input12 { get; set; }

	public int input13 { get; set; }

	public int input14 { get; set; }

	public int input15 { get; set; }

	public bool IsAllInputsZero()
	{
		if (input1 == 0 && input2 == 0 && input3 == 0 && input4 == 0 && input5 == 0 && input6 == 0 && input7 == 0 && input8 == 0 && input9 == 0 && input10 == 0 && input11 == 0 && input12 == 0 && input13 == 0 && input14 == 0)
		{
			return input15 == 0;
		}
		return false;
	}
}
