using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace VNET_MEDIA_SERVER.Models.DebugScan;

public class DebugScanDateDir
{
	public string name { get; set; } = string.Empty;


	public bool is_dir { get; set; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public int? file_count_all { get; set; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public int? file_count_matched_patterns { get; set; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public List<string>? files_sample { get; set; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public List<object>? parse_check { get; set; }
}
