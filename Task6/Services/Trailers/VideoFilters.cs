using Task6.Models;
using static System.FormattableString;

namespace Task6.Services.Trailers;

internal static class VideoFilters
{
    private const int Fps = Trailer.Fps;

    public static string Build(Trailer trailer)
    {
        var filters = new List<string>();
        var clips = trailer.Clips;
        for (int i = 0; i < clips.Count; i++)
        {
            int overlap = i + 1 < clips.Count ? clips[i + 1].Overlap : 0;
            filters.Add(Clip(clips[i], i, clips[i].Frames + overlap));
            if (i > 0) filters.Add(Join(trailer, i));
        }
        filters.Add(Finish(trailer));
        AddAudio(filters, trailer);
        return string.Join(";", filters);
    }

    private static string Clip(TrailerClip clip, int index, int frames)
    {
        var timing = Invariant($"setpts=(PTS-STARTPTS)/{clip.PlaybackRate},fps={Fps},trim=end_frame={frames}");
        int width = (int)Math.Round(640 * clip.Zoom) * 2;
        return $"[{index}:v]{timing},scale={width}:-2,crop=1280:720,setsar=1[v{index}]";
    }

    private static string Join(Trailer trailer, int index)
    {
        string previous = index == 1 ? "v0" : $"cut{index - 1}";
        int frames = trailer.Clips[index].Overlap;
        double seconds = frames / (double)Fps;
        return Invariant($"[{previous}][v{index}]xfade=transition={trailer.Transition}:duration={seconds:0.######}:offset={trailer.Time(index):0.######}[cut{index}]");
    }

    private static string Finish(Trailer trailer)
    {
        int count = trailer.Clips.Count;
        var fade = Invariant($"fade=in:d=0.15,fade=out:st={trailer.TitleStart - .24:0.###}:d=0.24");
        var card = Invariant($"color=c=0x0b1118:s=1280x720:r={Fps}:d={Trailer.TitleFrames / (double)Fps:0.######},setsar=1[card]");
        return $"[cut{count - 1}]format=yuv420p,{Grade(trailer.ColorGrade)},{fade},setpts=PTS-STARTPTS[footage];{card};[footage][card]concat=n=2:v=1:a=0,fps={Fps},ass=titles.ass[video]";
    }

    private static string Grade(string grade) => grade switch
    {
        "cold" => "eq=saturation=0.80:contrast=1.04:gamma_b=1.07",
        "amber" => "eq=saturation=1.02:contrast=1.03:gamma_r=1.06:gamma_b=0.96",
        "bright" => "eq=saturation=1.12:contrast=1.03",
        _ => "eq=saturation=0.90:contrast=1.04:brightness=-0.01"
    };

    private static void AddAudio(List<string> filters, Trailer trailer)
    {
        int musicInput = trailer.Clips.Count;
        double fade = trailer.Duration - .6;
        filters.Add(Invariant($"[{musicInput}:a]volume=0.9,afade=in:d=0.15,afade=out:st={fade:0.###}:d=0.6[score]"));
        var tracks = new List<string> { "[score]" };
        for (int i = 0; i < trailer.Sounds.Count; i++)
        {
            filters.Add(Effect(trailer.Sounds[i], musicInput + i + 1, i));
            tracks.Add($"[fx{i}]");
        }
        filters.Add(Invariant($"{string.Concat(tracks)}amix=inputs={tracks.Count}:duration=first:normalize=0,alimiter=limit=0.9:level=0,atrim=duration={trailer.Duration:0.######}[audio]"));
    }

    private static string Effect(SoundCue sound, int input, int index)
    {
        double fade = Math.Min(.24, sound.Duration / 3);
        int delay = (int)Math.Round(sound.Start * 1000);
        var trim = Invariant($"[{input}:a]atrim=start={sound.Offset:0.###}:duration={sound.Duration:0.###}");
        var volume = Invariant($"volume={sound.Volume:0.###}");
        var fades = Invariant($"afade=in:d={fade:0.###},afade=out:st={sound.Duration - fade:0.###}:d={fade:0.###}");
        return $"{trim},asetpts=PTS-STARTPTS,{volume},{fades},adelay={delay}:all=1[fx{index}]";
    }
}
