namespace Task6.Models;

public class Trailer
{
    internal const int Fps = 24;
    internal const int TitleFrames = 60;
    internal double Time(int index) => Clips.Take(index).Sum(clip => clip.Frames) / (double)Fps;
    internal TrailerStyle Look { get; init; } = null!;
    internal string PreviewName { get; set; } = string.Empty;
    public string PreviewUrl => $"/media/previews/{PreviewName}.jpg";
    public string MusicStyle { get; init; } = string.Empty;
    public int AudioSeed { get; init; }
    public List<SoundCue> Sounds { get; init; } = [];
    public string ColorGrade { get; init; } = string.Empty;
    public string Transition { get; init; } = string.Empty;
    public string TitleAnimation { get; init; } = string.Empty;
    public string Style { get; init; } = string.Empty;
    public double TitleStart => Time(Clips.Count);
    public double Duration => TitleStart + TitleFrames / (double)Fps;
    public List<TrailerClip> Clips { get; init; } = [];
}

public record TrailerClip(string Name, string Caption, double StartTime, double PlaybackRate, double Zoom,
    int Frames, int Overlap)
{
    public bool CaptionLeft { get; init; }
    public bool CaptionLower { get; init; }
    public double CaptionDetail { get; init; }
    public string VideoUrl => $"/media/videos/{Name}.mp4";
}

public record SoundCue(string Name, double Start, double Duration, double Offset, double Volume)
{
    public string Url => $"/media/effects/{Name}.mp3";
}
