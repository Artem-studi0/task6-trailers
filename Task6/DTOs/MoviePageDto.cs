using Task6.Models;

namespace Task6.DTOs;

public class MoviePageDto
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<Movie> Movies { get; set; } = [];
}
