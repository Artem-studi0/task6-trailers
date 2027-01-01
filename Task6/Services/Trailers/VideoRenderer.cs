using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Task6.DTOs;
using Task6.Models;

namespace Task6.Services.Trailers;

public class VideoRenderer(MovieGenerator generator, IWebHostEnvironment env, IConfiguration config, ScoreComposer composer) : IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 96 * 1024 * 1024 });
    private readonly SemaphoreSlim _render = new(1);

    public async Task<byte[]> RenderAsync(GenerationSettings settings, int position, CancellationToken token)
    {
        var key = (settings.Locale, settings.Seed, settings.Page, position);
        if (_cache.TryGetValue(key, out byte[]? hit)) return hit!;

        await _render.WaitAsync(token);
        try
        {
            // Пока ждали FFmpeg, другой запрос мог уже собрать этот ролик.
            if (_cache.TryGetValue(key, out hit)) return hit!;
            var movie = generator.GeneratePage(settings).Movies[position - 1];
            var video = await RenderMovie(movie, token);
            var options = new MemoryCacheEntryOptions().SetSize(video.Length).SetSlidingExpiration(TimeSpan.FromMinutes(10));
            return _cache.Set(key, video, options);
        }
        finally { _render.Release(); }
    }

    private async Task<byte[]> RenderMovie(Movie movie, CancellationToken token)
    {
        var folder = Directory.CreateTempSubdirectory("Task6-");
        try
        {
            var subtitles = Path.Combine(folder.FullName, "titles.ass");
            await File.WriteAllTextAsync(subtitles, TrailerTitles.Create(movie), token);
            composer.Render(movie.Trailer, Path.Combine(folder.FullName, "score.pcm"));
            await RunFfmpeg(BuildCommand(movie.Trailer, folder.FullName), token);
            return await File.ReadAllBytesAsync(Path.Combine(folder.FullName, "movie.mp4"), token);
        }
        finally { folder.Delete(true); }
    }

    private ProcessStartInfo BuildCommand(Trailer trailer, string folder)
    {
        var start = new ProcessStartInfo(config["FFmpegPath"] ?? "ffmpeg")
        {
            WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true
        };
        void Add(params string[] values)
        {
            foreach (var value in values) start.ArgumentList.Add(value);
        }

        Add("-nostdin", "-loglevel", "error", "-filter_complex_threads", "3");
        foreach (var clip in trailer.Clips)
            Add("-ss", Number(clip.StartTime), "-threads", "2", "-i", MediaPath(clip.VideoUrl));

        Add("-f", "s16le", "-ar", Number(ScoreComposer.SampleRate), "-ac", "2", "-i", "score.pcm");
        foreach (var sound in trailer.Sounds)
            Add("-i", MediaPath(sound.Url));

        Add("-filter_complex", VideoFilters.Build(trailer));
        Add("-map", "[video]", "-map", "[audio]", "-t", Number(trailer.Duration));
        Add("-c:v", "libx264", "-preset", "veryfast", "-threads", "4", "-crf", "20");
        Add("-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart", "movie.mp4");
        return start;
    }

    private string MediaPath(string url) => Path.Combine(env.WebRootPath, url.TrimStart('/'));
    private static string Number(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    private static async Task RunFfmpeg(ProcessStartInfo start, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        using var stop = timeout.Token.Register(() => { if (!process.HasExited) process.Kill(); });
        await process.WaitForExitAsync();
        token.ThrowIfCancellationRequested();
        if (process.ExitCode != 0) throw new InvalidOperationException($"FFmpeg: {await errors}");
    }

    public void Dispose()
    {
        _cache.Dispose();
        _render.Dispose();
    }
}
