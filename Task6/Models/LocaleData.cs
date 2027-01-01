namespace Task6.Models;

public class LocaleData
{
    public required string DisplayName { get; init; }
    public required string BogusLocale { get; init; }
    public required Dictionary<string, string> Labels { get; init; }
    public required string[] Cities { get; init; }
    public required string[] Names { get; init; }
    public required Story[] Stories { get; init; }
    public required Dictionary<string, string> StyleByGenre { get; init; }
    public required int[] AgeRatings { get; init; }
    public required string[] Reviews { get; init; }
}

public record Story(string Genre, string[] Titles, string Description, Shot[] Shots, string MusicStyle)
{
    internal string SceneKey { get; } = string.Join("|", Shots.Select(shot => shot.Tag));
}

public record Shot(string Tag, string Caption = "");
