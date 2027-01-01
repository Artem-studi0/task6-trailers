using System.Text.Json;
using Task6.Models;

namespace Task6.Services;

public class LocalizationService
{
    private readonly Dictionary<string, LocaleData> _locales = new();
    public IReadOnlyDictionary<string, string> Languages { get; }

    public LocalizationService(IWebHostEnvironment env)
    {
        var folder = Path.Combine(env.ContentRootPath, "Resources");
        foreach (var file in Directory.GetFiles(folder, "*.json").Order(StringComparer.Ordinal))
            _locales.Add(Path.GetFileNameWithoutExtension(file), ReadLocale(file));

        if (_locales.Count == 0) throw new InvalidDataException("No locale files found.");
        Languages = _locales.ToDictionary(locale => locale.Key, locale => locale.Value.DisplayName);
    }

    private static LocaleData ReadLocale(string file)
    {
        var data = JsonSerializer.Deserialize<LocaleData>(File.ReadAllText(file));
        return data ?? throw new InvalidDataException($"Empty locale file: {file}");
    }

    public LocaleData Get(string code) => _locales[code];
}
