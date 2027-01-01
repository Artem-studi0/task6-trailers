namespace Task6.Models;

public class Movie
{
    public long Index { get; set; }
    public string Title { get; set; } = string.Empty;
    public List<string> Actors { get; set; } = [];
    public string Director { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Genre { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Duration { get; set; }
    public int AgeRating { get; set; }
    public int Likes { get; set; }
    public List<Review> Reviews { get; set; } = [];
    public Trailer Trailer { get; set; } = new();
}

public record Review(string Author, string Text);
