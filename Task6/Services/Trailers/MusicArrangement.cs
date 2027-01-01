using MeltySynth;
using Task6.Models;

namespace Task6.Services.Trailers;

internal record MusicStyle(int[] Lead, int[] Strings, int[] Bass, int[] Accent,
    int[] Scale, int[][] Progressions, double Pulse, int NoteInterval, int DrumVelocity);
internal record MusicNote(double Time, int Channel, int Pitch, int Velocity, bool On);

internal class MusicArrangement(MusicStyle style, Random random)
{
    private const int Lead = 0;
    private const int Strings = 1;
    private const int Bass = 2;
    private const int Accent = 3;
    private const int Timpani = 4;
    private const int Drums = 9;

    private readonly List<MusicNote> _notes = new();

    public List<MusicNote> Compose(Trailer trailer, Synthesizer synth)
    {
        SetInstrument(synth, Lead, Pick(style.Lead), 90, 56, 49);
        SetInstrument(synth, Strings, Pick(style.Strings), 82, 43, 62);
        SetInstrument(synth, Bass, Pick(style.Bass), 85, 66, 22);
        SetInstrument(synth, Accent, Pick(style.Accent), 70, 76, 52);
        SetInstrument(synth, Timpani, 47, 76, 62, 37);
        synth.ProcessMidiMessage(Drums, 0xB0, 7, 70);

        int root = 45 + random.Next(12);
        var progression = Pick(style.Progressions);
        var times = SectionTimes(trailer, progression.Length);
        int[] motif = [random.Next(3), random.Next(3), random.Next(3), random.Next(3)];

        for (int i = 0; i < progression.Length; i++)
            AddPhrase(Chord(root, progression[i]), motif, times, i);

        AddFinalChord(Chord(root, progression[0]), trailer.TitleStart, trailer.Duration);
        return _notes;
    }

    private static double[] SectionTimes(Trailer trailer, int count)
    {
        var times = new double[count + 1];
        times[count] = trailer.TitleStart;
        var cuts = Enumerable.Range(1, trailer.Clips.Count - 1).Select(trailer.Time).ToArray();
        for (int i = 1; i < count; i++)
        {
            // По возможности меняем аккорд вместе с кадром.
            double ideal = trailer.TitleStart * i / count;
            double near = cuts.MinBy(t => Math.Abs(t - ideal));
            times[i] = Math.Abs(near - ideal) < .75 && near > times[i - 1] + 1.5 ? near : ideal;
        }
        return times;
    }

    private int[] Chord(int root, int degree)
    {
        int[] scale = style.Scale;
        int Note(int step) => root + scale[step % scale.Length] + 12 * (step / scale.Length);
        return [Note(degree), Note(degree + 2), Note(degree + 4)];
    }

    private void AddPhrase(int[] chord, int[] motif, double[] times, int phrase)
    {
        double start = times[phrase];
        double length = times[phrase + 1] - start;
        int intensity = 46 + phrase * 5 + random.Next(5);

        foreach (int pitch in chord)
            AddNote(Strings, pitch + 12, start + .05, length - .12, intensity);
        AddNote(Bass, chord[0] - 12, start, length * .82, intensity + 8);

        double pulse = style.Pulse * (.94 + random.NextDouble() * .12);
        int beats = Math.Max(2, (int)Math.Round(length / pulse));
        double beatLength = length / beats;
        for (int beat = 0; beat < beats; beat++)
        {
            double time = start + beat * beatLength;
            bool lastBeat = beat == beats - 1;
            if (beat % style.NoteInterval == 0 || lastBeat)
            {
                int pitch = chord[motif[(beat + phrase) % motif.Length]] + 12;
                if (phrase > 0 && lastBeat && random.Next(3) == 0) pitch += 12;
                double duration = beatLength * (.62 + random.NextDouble() * .32);
                AddNote(Lead, pitch, time + .035, duration, intensity + 12);
            }

            if (style.DrumVelocity == 0 || (phrase == 0 && beat > 0)) continue;
            if (beat % 2 == 0)
                AddNote(Drums, beat == 0 ? 36 : 45, time, .15, style.DrumVelocity + phrase * 3);
            if (phrase >= times.Length - 3 && beat % 3 == 2)
                AddNote(Timpani, chord[0], time, .28, intensity);
        }
        if (phrase > 0)
            AddNote(Accent, chord[2] + 12, start + length * .25, length * .66, intensity - 5);
    }

    private void AddFinalChord(int[] chord, double start, double end)
    {
        foreach (int pitch in chord)
        {
            AddNote(Lead, pitch + 12, start, end - start - .25, 82);
            AddNote(Strings, pitch, start, end - start - .35, 76);
        }
        AddNote(Bass, chord[0] - 12, start, end - start - .45, 80);
        if (style.DrumVelocity > 0) AddNote(Timpani, chord[0], start, 1.1, 85);
    }

    private void AddNote(int channel, int pitch, double start, double duration, int velocity)
    {
        if (duration <= 0) return;
        _notes.Add(new MusicNote(start, channel, pitch, Math.Clamp(velocity, 1, 127), true));
        _notes.Add(new MusicNote(start + duration, channel, pitch, 0, false));
    }

    private static void SetInstrument(Synthesizer synth, int channel, int program, int volume, int pan, int reverb)
    {
        synth.ProcessMidiMessage(channel, 0xC0, program, 0);
        synth.ProcessMidiMessage(channel, 0xB0, 7, volume);
        synth.ProcessMidiMessage(channel, 0xB0, 10, pan);
        synth.ProcessMidiMessage(channel, 0xB0, 91, reverb);
    }

    private T Pick<T>(T[] choices) => choices[random.Next(choices.Length)];
}
