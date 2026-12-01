using System.Collections.Generic;

namespace VNET_MEDIA_SERVER.Models.DebugScan;

public class DebugScanResponse
{
	public string date_dir_format { get; set; } = "%y-%m-%d";


	public string[] image_patterns { get; set; } = MediaConstants.DEBUG_IMAGE_PATTERNS;


	public List<DebugScanBaseDir> base_dirs { get; set; } = new List<DebugScanBaseDir>();

}
