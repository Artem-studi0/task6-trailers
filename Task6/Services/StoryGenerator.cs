using Bogus;
using Task6.DTOs;
using Task6.Models;

namespace Task6.Services;

internal record MovieStory(string Genre, string Title, string Description, Shot[] Shots, string Style, string MusicStyle);

internal class StoryGenerator(LocaleData locale)
{
    private readonly Dictionary<string, int> _storyUses = new();
    private readonly HashSet<string> _titles = new();

    public Story[] ForPage(GenerationSettings settings)
    {
        var random = new Random(SeedService.GetSeed(settings, 0, SeedPart.Story));
        var genres = locale.Stories.GroupBy(story => story.Genre).ToArray();
        random.Shuffle(genres);

        var selected = new Story[MovieGenerator.PageSize];
        var usedTags = new HashSet<string>();
        for (int i = 0; i < selected.Length; i++)
        {
            var choices = genres[i % genres.Length].ToArray();
            random.Shuffle(choices);
            var story = choices.OrderBy(item => _storyUses.GetValueOrDefault(item.SceneKey))
                .ThenBy(item => item.Shots.Count(shot => usedTags.Contains(shot.Tag)))
                .First();

            selected[i] = story;
            _storyUses[story.SceneKey] = _storyUses.GetValueOrDefault(story.SceneKey) + 1;
            usedTags.UnionWith(story.Shots.Select(shot => shot.Tag));
        }
        return selected;
    }

    public MovieStory Create(Story story, Randomizer random)
    {
        var city = random.ArrayElement(locale.Cities);
        var name = random.ArrayElement(locale.Names);
        int number = random.Int(11, 59);
        string Format(string text) => string.Format(text, name, city, number);

        var titles = story.Titles.Select(Format).ToArray();
        var available = titles.Where(title => !_titles.Contains(title)).ToArray();
        var title = random.ArrayElement(available.Length > 0 ? available : titles);
        _titles.Add(title);

        var shots = story.Shots.Select(shot => shot with { Caption = Format(shot.Caption) }).ToArray();
        return new MovieStory(story.Genre, title, Format(story.Description), shots,
            locale.StyleByGenre[story.Genre], story.MusicStyle);
    }
}
