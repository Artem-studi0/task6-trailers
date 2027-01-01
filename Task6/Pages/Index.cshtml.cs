using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Task6.DTOs;
using Task6.Services;

namespace Task6.Pages;

public class IndexModel(LocalizationService localization, MovieGenerator generator) : PageModel
{
    public IReadOnlyDictionary<string, string> Languages => localization.Languages;
    public Dictionary<string, string> Labels => GetLabels(Settings.Locale);
    public Dictionary<string, string> GetLabels(string code) => localization.Get(code).Labels;
    public MoviePageDto Catalog { get; private set; } = new();
    public GenerationSettings Settings { get; private set; } = new() { Seed = 12345, LikesPerMovie = 3.7, ReviewsPerMovie = 2.3 };

    public void OnGet()
    {
        Settings.Locale = Request.GetTypedHeaders().AcceptLanguage?
            .OrderByDescending(language => language.Quality ?? 1)
            .Select(language => language.Value.ToString())
            .FirstOrDefault(Languages.ContainsKey) ?? Languages.Keys.First();
        Catalog = generator.GeneratePage(Settings);
    }

    public IActionResult OnGetMovies([FromQuery] GenerationSettings settings)
    {
        if (!ModelState.IsValid || !Languages.ContainsKey(settings.Locale)) return BadRequest();
        Settings = settings;
        Catalog = generator.GeneratePage(settings);
        return Partial("_Movies", this);
    }
}
