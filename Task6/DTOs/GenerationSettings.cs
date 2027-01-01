using System.ComponentModel.DataAnnotations;
using Task6.Services;

namespace Task6.DTOs;

public class GenerationSettings
{
    [Required]
    public string Locale { get; set; } = string.Empty;

    [Range(0d, SeedService.MaxSeed)]
    public long Seed { get; set; }

    [Range(0d, 10d)]
    public double LikesPerMovie { get; set; }

    [Range(0d, 10d)]
    public double ReviewsPerMovie { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;
}
