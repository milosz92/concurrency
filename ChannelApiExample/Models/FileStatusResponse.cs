namespace ChannelApiExample.Models;

public class FileStatusResponse
{
    public string FileName { get; set; } = string.Empty;
    public bool Exists { get; set; }
    public string? FilePath { get; set; }
    public DateTime? CreatedAt { get; set; }
    public long? SizeInBytes { get; set; }
}
