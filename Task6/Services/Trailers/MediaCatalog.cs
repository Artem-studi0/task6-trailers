using System.Text.Json;
using Task6.Models;

namespace Task6.Services.Trailers;

public class MediaCatalog
{
    private record ClipData(Dictionary<string, string[]> ByTag, Dictionary<string, ClipProfile> Profiles);
    private record SoundData(Dictionary<string, string[]> ByClip, Dictionary<string, double> Durations);

    private readonly ClipData _clips;
    private readonly SoundData _sounds;
    internal Dictionary<string, TrailerStyle> Styles { get; }

    public MediaCatalog(IWebHostEnvironment env)
    {
        string folder = Path.Combine(env.ContentRootPath, "Resources", "Media");
        _clips = Read<ClipData>(folder, "clips.json");
        _sounds = Read<SoundData>(folder, "sounds.json");
        Styles = Read<Dictionary<string, TrailerStyle>>(folder, "styles.json");
    }

    internal static T Read<T>(string folder, string file) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(folder, file)))
        ?? throw new InvalidDataException(file);

    internal ClipProfile Profile(string clip) => _clips.Profiles[clip];

    internal string[] ChooseClips(Shot[] shots, HashSet<string> used, Random random)
    {
        var selected = new HashSet<string>();
        var names = new string[shots.Length];
        for (int i = 0; i < shots.Length; i++)
        {
            var previous = i == 0 ? null : Profile(names[i - 1]);
            var candidates = _clips.ByTag[shots[i].Tag]
                .Where(name => !selected.Contains(name))
                .OrderByDescending(name => Rank(name, previous, used, random));

            names[i] = candidates.FirstOrDefault(name => CanFinish(shots, i + 1, new HashSet<string>(selected) { name }))
                ?? throw new InvalidDataException($"No distinct clip for {shots[i].Tag}");
            selected.Add(names[i]);
        }
        return names;
    }

    // Если для финала есть только один клип, его нельзя занять в начале.
    private bool CanFinish(Shot[] shots, int index, HashSet<string> selected)
    {
        if (index == shots.Length) return true;
        foreach (var name in _clips.ByTag[shots[index].Tag])
        {
            if (!selected.Add(name)) continue;
            if (CanFinish(shots, index + 1, selected)) return true;
            selected.Remove(name);
        }
        return false;
    }

    private double Rank(string name, ClipProfile? previous, HashSet<string> used, Random random)
    {
        var profile = Profile(name);
        double score = (used.Contains(name) ? 0 : 1.8) + profile.Quality * .6;
        if (previous == null) return score + random.NextDouble();

        double distance = Math.Abs(profile.Brightness - previous.Brightness)
                        + Math.Abs(profile.Warmth - previous.Warmth)
                        + Math.Abs(profile.Saturation - previous.Saturation) * .5;
        return score - distance * .85 + random.NextDouble();
    }

    internal List<SoundCue> ChooseSounds(List<TrailerClip> clips, Random random)
    {
        var sounds = new List<SoundCue>();
        double start = 0;
        foreach (var clip in clips)
        {
            double length = clip.Frames / (double)Trailer.Fps;
            if (_sounds.ByClip.TryGetValue(clip.Name, out var choices))
            {
                string name = choices[random.Next(choices.Length)];
                double sourceDuration = _sounds.Durations[name];
                double duration = Math.Min(sourceDuration, length + .16);
                double offset = random.NextDouble() * Math.Max(0, sourceDuration - duration - .04);
                double volume = .65 + random.NextDouble() * .23;
                sounds.Add(new SoundCue(name, Math.Max(0, start - .08), duration, offset, volume));
            }
            start += length;
        }
        return sounds;
    }
}

internal record ClipProfile(double Brightness, double Warmth, double Saturation, double Quality,
    double UpperLeft, double UpperRight, double LowerLeft, double LowerRight, double Duration)
{
    internal double PreviewWeight => Quality + .45 * (1 - Math.Abs(Brightness - .43));

    internal (bool Left, bool Lower, double Detail) Placement(bool preferLower)
    {
        (bool Left, bool Lower, double Detail)[] areas =
            [(true, false, UpperLeft), (false, false, UpperRight),
             (true, true, LowerLeft), (false, true, LowerRight)];
        return areas.MinBy(area => area.Detail + (area.Lower == preferLower ? 0 : .12));
    }
}
