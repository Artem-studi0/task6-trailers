using Task6.Models;

namespace Task6.Services.Trailers;

internal class TrailerGenerator(MediaCatalog media)
{
    private const int MinCutFrames = 16 * Trailer.Fps;
    private const int MaxCutFrames = (int)(18.5 * Trailer.Fps);
    private const int MaxOverlapFrames = 9;
    private const int CutAttempts = 12;

    private readonly HashSet<string> _usedClips = new();
    private readonly HashSet<string> _usedCuts = new();
    private readonly Dictionary<string, int> _lastPreview = new();
    private int _movieNumber;

    public Trailer Generate(MovieStory story, int seed)
    {
        var random = new Random(seed);
        Trailer trailer;
        string[] names;
        int attempts = 0;
        do
        {
            trailer = CreateCut(story, random);
            names = trailer.Clips.Select(clip => clip.Name).ToArray();
            attempts++;
        }
        while (!_usedCuts.Add(string.Join('|', names)) && attempts < CutAttempts);

        _usedClips.UnionWith(names);
        // Сначала берём свободную обложку, иначе ту, которую дольше всего не показывали.
        trailer.PreviewName = names.OrderBy(name => _lastPreview.GetValueOrDefault(name))
            .ThenByDescending(name => media.Profile(name).PreviewWeight)
            .First();
        _movieNumber++;
        _lastPreview[trailer.PreviewName] = _movieNumber;
        return trailer;
    }

    private Trailer CreateCut(MovieStory story, Random random)
    {
        var style = media.Styles[story.Style];
        var shots = story.Shots;
        var lengths = GetLengths(shots, random);
        var names = media.ChooseClips(shots, _usedClips, random);
        var clips = new List<TrailerClip>();
        for (int i = 0; i < shots.Length; i++)
            clips.Add(CreateClip(names[i], shots[i], lengths[i], i == 0, style, random));

        return new Trailer
        {
            Style = story.Style,
            Look = style,
            Clips = clips,
            MusicStyle = story.MusicStyle,
            AudioSeed = random.Next(),
            Sounds = media.ChooseSounds(clips, random),
            Transition = Pick(style.Transitions, random),
            TitleAnimation = Pick(style.Animations, random),
            ColorGrade = Pick(style.Grades, random)
        };
    }

    private static int[] GetLengths(Shot[] shots, Random random)
    {
        const int min = 37;
        const int max = 78;
        int frames = random.Next(MinCutFrames, MaxCutFrames + 1);
        if (frames < shots.Length * min || frames > shots.Length * max)
            throw new InvalidDataException("Shot durations do not fit the cut.");

        // Сцены с длинной подписью держим на экране дольше.
        var weights = shots.Select(shot => 1 + Math.Min(shot.Caption.Length, 48) / 18d + random.NextDouble() * .35).ToArray();
        int remaining = frames - min * shots.Length;
        double total = weights.Sum();
        var lengths = weights.Select(weight => Math.Min(max, min + (int)(remaining * weight / total))).ToArray();

        int missing = frames - lengths.Sum();
        for (int i = 0; missing > 0; i = (i + 1) % lengths.Length)
        {
            if (lengths[i] == max) continue;
            lengths[i]++;
            missing--;
        }
        return lengths;
    }

    private TrailerClip CreateClip(string name, Shot shot, int frames, bool first, TrailerStyle style, Random random)
    {
        var profile = media.Profile(name);
        var placement = profile.Placement(style.LowerCaptions);
        int overlap = first ? 0 : random.Next(6, MaxOverlapFrames + 1);
        double rate = random.Next(98, 103) / 100d;
        double zoom = random.Next(100, 103) / 100d;
        double required = (frames + MaxOverlapFrames) * rate / Trailer.Fps;
        double start = random.NextDouble() * Math.Clamp(profile.Duration - required - .05, 0, 1.3);
        return new TrailerClip(name, shot.Caption, start, rate, zoom, frames, overlap)
        {
            CaptionLeft = placement.Left,
            CaptionLower = placement.Lower,
            CaptionDetail = placement.Detail
        };
    }

    private static string Pick(string[] items, Random random) => items[random.Next(items.Length)];
}
