using MeltySynth;
using Task6.Models;

namespace Task6.Services.Trailers;

public class ScoreComposer
{
    internal const int SampleRate = 44100;
    private readonly SoundFont _font;
    private readonly Dictionary<string, MusicStyle> _styles;

    public ScoreComposer(IWebHostEnvironment env)
    {
        string folder = Path.Combine(env.ContentRootPath, "Resources", "Media");
        _font = new SoundFont(Path.Combine(folder, "GeneralUser-GS.sf2"));
        _styles = MediaCatalog.Read<Dictionary<string, MusicStyle>>(folder, "music.json");
    }

    public void Render(Trailer trailer, string destination)
    {
        var synth = new Synthesizer(_font, SampleRate);
        var music = new MusicArrangement(_styles[trailer.MusicStyle], new Random(trailer.AudioSeed));
        var notes = music.Compose(trailer, synth);

        int count = (int)Math.Ceiling(trailer.Duration * SampleRate);
        var left = new float[count];
        var right = new float[count];
        int position = 0;
        foreach (var note in notes.OrderBy(note => note.Time).ThenBy(note => note.On))
        {
            int target = Math.Clamp((int)(note.Time * SampleRate), position, count);
            int length = target - position;
            if (length > 0)
                synth.Render(left.AsSpan(position, length), right.AsSpan(position, length));
            position = target;

            if (note.On) synth.NoteOn(note.Channel, note.Pitch, note.Velocity);
            else synth.NoteOff(note.Channel, note.Pitch);
        }
        if (position < count) synth.Render(left.AsSpan(position), right.AsSpan(position));
        WriteSamples(destination, left, right);
    }

    private static void WriteSamples(string path, float[] left, float[] right)
    {
        using var writer = new BinaryWriter(File.Create(path));
        // Выравниваем громкость и оставляем запас до перегрузки.
        double rms = Math.Sqrt((left.Sum(x => (double)x * x) + right.Sum(x => (double)x * x)) / (2 * left.Length));
        double peak = Math.Max(left.Max(x => Math.Abs(x)), right.Max(x => Math.Abs(x)));
        double gain = Math.Min(.82 / Math.Max(.001, peak), .12 / Math.Max(.001, rms));

        // FFmpeg читает стереопары по 16 бит на канал.
        for (int i = 0; i < left.Length; i++)
        {
            writer.Write((short)(left[i] * gain * short.MaxValue));
            writer.Write((short)(right[i] * gain * short.MaxValue));
        }
    }
}
