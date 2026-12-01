namespace VNET_AT_Backend.Models.Others;

public class ImageModel
{
	public int CameraID { get; set; }

	public int DevID { get; set; }

	public string FileFolder { get; set; } = string.Empty;


	public string FileName { get; set; } = string.Empty;


	public bool Finish { get; set; }

	public int FrameNumber { get; set; }

	public int FramePos { get; set; }

	public int FrameSize { get; set; }

	public string ImgBuffer { get; set; } = string.Empty;


	public int PhotoBytes { get; set; }

	public string PhotoID { get; set; } = string.Empty;


	public ImageModel Clone()
	{
		return (ImageModel)MemberwiseClone();
	}
}
