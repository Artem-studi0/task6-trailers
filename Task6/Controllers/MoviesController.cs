using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Task6.DTOs;
using Task6.Services;
using Task6.Services.Trailers;

namespace Task6.Controllers;

[ApiController]
[Route("api/movies")]
public class MoviesController(MovieGenerator generator, LocalizationService localization, VideoRenderer renderer) : ControllerBase
{
    [HttpGet]
    public ActionResult<MoviePageDto> GetMovies([FromQuery] GenerationSettings settings)
    {
        if (!localization.Languages.ContainsKey(settings.Locale)) return BadRequest("Unknown locale.");
        return generator.GeneratePage(settings);
    }

    [HttpGet("trailer")]
    public async Task<IActionResult> GetTrailer([FromQuery] GenerationSettings settings, [Range(1, MovieGenerator.PageSize)] int position, CancellationToken token)
    {
        if (!localization.Languages.ContainsKey(settings.Locale)) return BadRequest("Unknown locale.");
        var video = await renderer.RenderAsync(settings, position, token);
        return File(video, "video/mp4", enableRangeProcessing: true);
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
