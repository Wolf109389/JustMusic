namespace JustMusic.Models;

public class ExternalMusicFile
{
    public string FileName { get; set; } = string.Empty;

    public string Reference { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;

    public TimeSpan Duration { get; set; }
}

