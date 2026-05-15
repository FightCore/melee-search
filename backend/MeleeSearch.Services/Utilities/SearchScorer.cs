using System.Text.Json;
using MeleeSearch.Models.Entities;
using MeleeSearch.Models.Search;
using MeleeSearch.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace MeleeSearch.Services.Utilities;

public class SearchScorer
{
    private readonly IStringMatcher _matcher;
    private readonly IStringMatcher _jwMatcher;

    public SearchScorer(
        IStringMatcher matcher,
        [FromKeyedServices("jarowinkler")] IStringMatcher jwMatcher)
    {
        _matcher = matcher;
        _jwMatcher = jwMatcher;
    }

    private const int TitleMaxScore = 100;
    private const int TitleMinThreshold = 60;

    private const int TagMaxScore = 40;
    private const int TagMinThreshold = 70;

    private const int DataMaxScore = 15;
    private const int DataMinThreshold = 60;

    public (int score, DataEntry entry) ScoreEntry(DataEntry entry, SearchContext context)
    {
        if (string.IsNullOrWhiteSpace(context.Query))
        {
            if (!string.IsNullOrWhiteSpace(context.Character) &&
                entry.Characters.Any(character => character.Name == context.Character))
            {
                return (50, entry);
            }

            return (0, entry);
        }

        if (!string.IsNullOrWhiteSpace(context.Character) && entry.Characters.All(character => character.Name != context.Character))
        {
            return (0, entry);
        }

        if (!string.IsNullOrWhiteSpace(context.PreferredDataEntryType))
        {
            var entryType = GetEntryType(entry);
            var normalizedEntryType = TextNormalizer.Normalize(entryType);
            var normalizedPreferredType = TextNormalizer.Normalize(context.PreferredDataEntryType);

            if (normalizedEntryType != normalizedPreferredType)
            {
                return (0, entry);
            }
        }

        var score = 0;
        score += ScoreTitleRepresentations(entry.Title, entry.Data, context.Query);
        score += ScoreTags(entry.Tags, context.Query);
        score += ScoreData(entry.Data, context.Query);

        return (score, entry);
    }

    private string GetEntryType(DataEntry entry) => entry switch
    {
        FrameData => "frame_data",
        CharacterAttribute => "character_attribute",
        _ => "unknown"
    };

    private int ScoreTitleRepresentations(string title, string data, string query)
    {
        if (string.IsNullOrWhiteSpace(title))
            return 0;

        var normalizedTitle = TextNormalizer.Normalize(title);
        var compactQuery = TextNormalizer.NormalizeCompact(query);

        // 1. FuzzySharp on normalized title vs query (original behaviour)
        var bestScore = _matcher.CalculateMatchScore(normalizedTitle, query);

        // 2. Jaro-Winkler on NormalizedMoveName vs compact query
        var normalizedMoveName = ExtractNormalizedMoveName(data);
        if (!string.IsNullOrWhiteSpace(normalizedMoveName))
        {
            var jwScore = _jwMatcher.CalculateMatchScore(normalizedMoveName, compactQuery);
            if (jwScore > bestScore) bestScore = jwScore;
        }

        // 3. Jaro-Winkler on each individual word of the title vs query
        var words = normalizedTitle.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            var wordScore = _jwMatcher.CalculateMatchScore(word, compactQuery);
            if (wordScore > bestScore) bestScore = wordScore;
        }

        // 4. Jaro-Winkler on cumulative-concatenated title words vs compact query
        var cumulative = string.Empty;
        foreach (var word in words)
        {
            cumulative += word;
            var cumulativeScore = _jwMatcher.CalculateMatchScore(cumulative, compactQuery);
            if (cumulativeScore > bestScore) bestScore = cumulativeScore;
        }

        if (bestScore < TitleMinThreshold)
            return 0;

        return (int)Math.Round(TitleMaxScore * (bestScore / 100.0));
    }

    private int ScoreTags(ICollection<Tag> tags, string query)
    {
        var totalScore = 0;

        foreach (var tag in tags)
        {
            if (string.IsNullOrWhiteSpace(tag.Name))
                continue;

            var normalizedTag = TextNormalizer.Normalize(tag.Name);
            var matchScore = _matcher.CalculateMatchScore(normalizedTag, query);

            if (matchScore >= TagMinThreshold)
                totalScore += (int)Math.Round(TagMaxScore * (matchScore / 100.0));
        }

        return totalScore;
    }

    private int ScoreData(string data, string query)
    {
        if (string.IsNullOrWhiteSpace(data))
            return 0;

        var normalizedData = TextNormalizer.Normalize(data);
        var matchScore = _matcher.CalculateMatchScore(normalizedData, query);

        if (matchScore < DataMinThreshold)
            return 0;

        return (int)Math.Round(DataMaxScore * (matchScore / 100.0));
    }

    private static string? ExtractNormalizedMoveName(string? jsonData)
    {
        if (string.IsNullOrWhiteSpace(jsonData)) return null;

        try
        {
            using var doc = JsonDocument.Parse(jsonData);
            if (doc.RootElement.TryGetProperty("NormalizedMoveName", out var prop))
                return prop.GetString();
        }
        catch (JsonException)
        {
            // Not valid JSON or field missing
        }

        return null;
    }
}
