using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Task6.DTOs;
using Task6.Models;
using Task6.Services;
using Task6.Services.Trailers;

namespace Task6.Controllers;

[ApiController]
[Route("api/movies")]
public class MoviesController(MovieGenerator generator, LocalizationService localization, ScoreComposer composer) : ControllerBase
{
    [HttpGet]
    public ActionResult<MoviePageDto> GetMovies([FromQuery] GenerationSettings settings)
    {
        if (!localization.Languages.ContainsKey(settings.Locale)) return BadRequest("Unknown locale.");
        return generator.GeneratePage(settings);
    }

    [HttpGet("trailer")]
    public IActionResult GetTrailer([FromQuery] GenerationSettings settings, [Range(1, MovieGenerator.PageSize)] int position)
    {
        if (!localization.Languages.ContainsKey(settings.Locale)) return BadRequest("Unknown locale.");
        var movie = generator.GeneratePage(settings).Movies[position - 1];
        var look = movie.Trailer.Look;
        return Ok(new
        {
            movie.Title, movie.Genre, movie.Year, movie.Trailer, Fps = Trailer.Fps,
            Look = new { look.Font, look.Accent, look.Uppercase, look.TitleSize, look.Tracking }
        });
    }

    [HttpGet("score")]
    [ResponseCache(Duration = 600, Location = ResponseCacheLocation.Any)]
    public IActionResult GetScore([FromQuery] GenerationSettings settings, [Range(1, MovieGenerator.PageSize)] int position)
    {
        if (!localization.Languages.ContainsKey(settings.Locale)) return BadRequest("Unknown locale.");
        var trailer = generator.GeneratePage(settings).Movies[position - 1].Trailer;
        return File(composer.Render(trailer), "audio/wav");
    }

    [HttpGet("locales")]
    public IActionResult GetLocales()
    {
        return Ok(localization.Languages.Select(language => new { code = language.Key, name = language.Value }));
    }

    [HttpGet("seed")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetSeed() => Ok(new { seed = SeedService.CreateRandomSeed() });
}
