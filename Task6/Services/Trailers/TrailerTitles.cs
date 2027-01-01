using System.Text;
using Task6.Models;
using static System.FormattableString;

namespace Task6.Services.Trailers;

internal static class TrailerTitles
{
    private const int Width = 1280;
    private const int Height = 720;
    private const int Margin = 84;
    private const int CaptionWidth = 550;

    private const string Header = """
        [Script Info]
        ScriptType: v4.00+
        PlayResX: 1280
        PlayResY: 720
        ScaledBorderAndShadow: yes
        WrapStyle: 2

        [V4+ Styles]
        Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
        Style: Default,Arial,49,&H00F3F8FC,&HFF000000,&H80070503,&H93030201,0,0,0,0,100,100,0,0,1,1,2,5,0,0,0,1
        [Events]
        Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
        """;

    public static string Create(Movie movie)
    {
        var script = new StringBuilder(Header).AppendLine();
        var trailer = movie.Trailer;
        for (int i = 0; i < trailer.Clips.Count; i++)
            if (!string.IsNullOrWhiteSpace(trailer.Clips[i].Caption))
                Caption(script, trailer, i);
        Title(script, movie);
        return script.ToString();
    }

    private static void Caption(StringBuilder script, Trailer trailer, int i)
    {
        var clip = trailer.Clips[i];
        var style = trailer.Look;
        double start = trailer.Time(i) + .12;
        double end = trailer.Time(i + 1) - .08;
        string text = Escape(clip.Caption);
        int size = Fit(clip.Caption.Length, CaptionWidth, 54);
        int x = clip.CaptionLeft ? Margin : Width - Margin;
        int y = clip.CaptionLower ? Height * 72 / 100 : Height * 25 / 100;
        int align = clip.CaptionLeft ? 4 : 6;
        var tags = $@"\an{align}\fn{style.Font}\fs{size}\pos({x},{y})\bord2\shad2\fad(100,100)\fsp1";
        if (clip.CaptionDetail > .48) CaptionShade(script, clip.CaptionLeft, x, y, size, clip.Caption.Length, start, end);
        Add(script, start, end, tags, text, 1);
    }

    private static void CaptionShade(StringBuilder script, bool left, int x, int y, int size, int textLength, double start, double end)
    {
        int width = Math.Min(CaptionWidth, (int)(textLength * size * .62)) + 48;
        int height = size + 48;
        int center = x + (left ? width / 2 - 24 : -width / 2 + 24);
        string tags = $@"\an5\pos({center},{y})\bord0\shad0\blur23\1c&H000000&\1a&H70&\fad(100,100)\p1";
        Add(script, start, end, tags, $"m 0 0 l {width} 0 {width} {height} 0 {height}");
    }

    private static void Title(StringBuilder script, Movie movie)
    {
        var trailer = movie.Trailer;
        var style = trailer.Look;
        var title = style.Uppercase ? movie.Title.ToUpperInvariant() : movie.Title;
        var lines = BreakTitle(title);
        int size = Fit(lines.Max(line => line.Length), Width - Margin * 2, style.TitleSize);
        string text = string.Join(@"\N", lines.Select(Escape));
        string tags = $@"\an5\fn{style.Font}\fs{size}\fsp{style.Tracking}\bord1\shad1\fad(180,240)";
        Add(script, trailer.TitleStart, trailer.Duration, tags + Motion(trailer.TitleAnimation), text, 1);
        Add(script, trailer.TitleStart + .45, trailer.Duration - .1,
            $@"\fn{style.Font}\fs25\fsp3\1c&H{style.Accent}&\pos(640,520)\fad(180,180)",
            Escape($"{movie.Genre}  ·  {movie.Year}"), 1);
    }

    private static string[] BreakTitle(string title)
    {
        if (title.Length <= 24) return [title];
        int split = -1;
        double middle = (title.Length - 1) / 2.0;
        for (int i = 0; i < title.Length; i++)
            if (title[i] == ' ' && Math.Abs(i - middle) < Math.Abs(split - middle))
                split = i;
        return split < 0 ? [title] : [title[..split], title[(split + 1)..]];
    }

    private static int Fit(int length, int width, int preferred) =>
        Math.Clamp((int)(width / (Math.Max(1, length) * .62)), 24, preferred);

    private static string Motion(string name) => name == "rise"
        ? @"\move(640,385,640,360,0,350)"
        : @"\pos(640,360)\blur8\t(0,350,\blur0)";

    private static string Escape(string text) => text.Replace("\\", "／").Replace("{", "﹛").Replace("}", "﹜");

    private static void Add(StringBuilder script, double start, double end, string tags, string text, int layer = 0)
    {
        if (end <= start) return;
        var time = Invariant($"0:00:{start:00.00},0:00:{end:00.00}");
        script.AppendLine($"Dialogue: {layer},{time},Default,,0,0,0,,{{{tags}}}{text}");
    }
}
