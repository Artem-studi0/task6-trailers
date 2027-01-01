using Bogus;
using Task6.DTOs;
using Task6.Models;
using Task6.Services.Trailers;

namespace Task6.Services;

public class MovieGenerator(LocalizationService localization, MediaCatalog media)
{
    public const int PageSize = 10;
    private const int PagesPerBlock = 6;

    public MoviePageDto GeneratePage(GenerationSettings settings)
    {
        var locale = localization.Get(settings.Locale);
        var stories = new StoryGenerator(locale);
        var trailers = new TrailerGenerator(media);
        var result = new MoviePageDto { Page = settings.Page, PageSize = PageSize };

        int firstPage = settings.Page - (settings.Page - 1) % PagesPerBlock;
        for (long page = firstPage; page <= settings.Page; page++)
        {
            var current = new GenerationSettings { Seed = settings.Seed, Locale = settings.Locale, Page = (int)page };
            var plots = stories.ForPage(current);

            for (int i = 0; i < PageSize; i++)
            {
                int position = i + 1;
                var random = new Randomizer(SeedService.GetSeed(current, position, SeedPart.Movie));
                var story = stories.Create(plots[i], random);
                int seed = SeedService.GetSeed(current, position, SeedPart.Trailer);
                var trailer = trailers.Generate(story, seed);

                if (page != settings.Page) continue;
                long index = (page - 1) * PageSize + position;
                var movie = CreateMovie(index, story, trailer, random, locale);
                AddFeedback(movie, settings, locale, position);
                result.Movies.Add(movie);
            }
        }
        return result;
    }

    private static Movie CreateMovie(long index, MovieStory story, Trailer trailer, Randomizer random, LocaleData locale)
    {
        var faker = new Faker(locale.BogusLocale) { Random = random };
        return new Movie
        {
            Index = index,
            Title = story.Title,
            Genre = story.Genre,
            Description = story.Description,
            Trailer = trailer,
            Director = faker.Name.FullName(),
            Year = random.Int(1980, 2025),
            Duration = random.Int(80, 160),
            AgeRating = random.ArrayElement(locale.AgeRatings),
            Actors = faker.Make(random.Int(2, 4), () => faker.Name.FullName()).ToList()
        };
    }

    private static void AddFeedback(Movie movie, GenerationSettings settings, LocaleData locale, int position)
    {
        int likesSeed = SeedService.GetSeed(settings, position, SeedPart.Likes);
        int reviewsSeed = SeedService.GetSeed(settings, position, SeedPart.ReviewCount);
        movie.Likes = GetCount(settings.LikesPerMovie, likesSeed);
        int count = GetCount(settings.ReviewsPerMovie, reviewsSeed);
        if (count == 0) return;

        var templates = locale.Reviews.ToList();
        for (int i = 1; i <= count; i++)
        {
            int seed = SeedService.GetSeed(settings, position, SeedPart.Review, i);
            var faker = new Faker(locale.BogusLocale) { Random = new Randomizer(seed) };
            var template = faker.PickRandom(templates);
            templates.Remove(template);
            var text = template.Replace("{title}", movie.Title).Replace("{director}", movie.Director);
            movie.Reviews.Add(new Review(faker.Name.FullName(), text));
        }
    }

    private static int GetCount(double average, int seed)
    {
        int whole = (int)average;
        return new Random(seed).NextDouble() < average - whole ? whole + 1 : whole;
    }
}
