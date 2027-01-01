using MeltySynth;
using Task6.Models;

namespace Task6.Services.Trailers;

public class ScoreComposer
{
    internal const int SampleRate = 24000;
    private readonly SoundFont _font;
    private readonly Dictionary<string, MusicStyle> _styles;

    public ScoreComposer(IWebHostEnvironment env)
    {
        string folder = Path.Combine(env.ContentRootPath, "Resources", "Media");
        _font = new SoundFont(Path.Combine(folder, "GeneralUser-GS.sf2"));
        _styles = MediaCatalog.Read<Dictionary<string, MusicStyle>>(folder, "music.json");
    }

    public byte[] Render(Trailer trailer)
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
        return WriteWave(left, right);
    }

    private static byte[] WriteWave(float[] left, float[] right)
    {
        int bytes = left.Length * 4;
        using var stream = new MemoryStream(44 + bytes);
        using var writer = new BinaryWriter(stream);
        writer.Write("RIFF"u8);
        writer.Write(36 + bytes);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)2);
        writer.Write(SampleRate);
        writer.Write(SampleRate * 4);
        writer.Write((short)4);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(bytes);
        // Выравниваем громкость и оставляем запас до перегрузки.
        double energy = 0, peak = 0;
        for (int i = 0; i < left.Length; i++)
        {
            double l = left[i], r = right[i];
            energy += l * l + r * r;
            peak = Math.Max(peak, Math.Max(Math.Abs(l), Math.Abs(r)));
        }
        double rms = Math.Sqrt(energy / (2 * left.Length));
        double gain = Math.Min(.82 / Math.Max(.001, peak), .12 / Math.Max(.001, rms));
        for (int i = 0; i < left.Length; i++)
        {
            writer.Write((short)(left[i] * gain * short.MaxValue));
            writer.Write((short)(right[i] * gain * short.MaxValue));
        }
        return stream.ToArray();
    }
}
