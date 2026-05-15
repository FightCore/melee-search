using System.Text.Json;
using MeleeSearch.Models.Entities;
using MeleeSearch.Models.Search;
using MeleeSearch.Repositories.Caching;
using MeleeSearch.Repositories.DTOs;
using MeleeSearch.Repositories.Interfaces;
using MeleeSearch.Services.Interfaces;
using MeleeSearch.Services.Mappers;
using MeleeSearch.Services.Utilities;

namespace MeleeSearch.Services.Implementations;

public class SearchService : ISearchService
{
    private readonly ISearchRepository _repository;
    private readonly ICacheService _cache;
    private readonly ICardMapperFactory _mapperFactory;
    private readonly IEnumerable<IQueryPreprocessor> _queryPreprocessors;
    private readonly SearchScorer _scorer;
    private const string CacheKeyPrefix = "search";

    public SearchService(ISearchRepository repository, ICacheService cache, ICardMapperFactory mapperFactory, IEnumerable<IQueryPreprocessor> queryPreprocessors, SearchScorer scorer)
    {
        _repository = repository;
        _cache = cache;
        _mapperFactory = mapperFactory;
        _queryPreprocessors = queryPreprocessors;
        _scorer = scorer;
    }

    public async Task<IEnumerable<SearchCardDto>> SearchAsync(SearchContext context, CancellationToken cancellationToken = default)
    {
        foreach (var processor in _queryPreprocessors.OrderBy(processor => processor.Priority))
        {
            context = await processor.PreprocessQueryAsync(context, cancellationToken);
        }

        var cacheKey = BuildCacheKey(context.Query, context.Character, context.PreferredDataEntryType, context.Limit, context.IsMovesListRequest);

        var cachedResults = await _cache.GetAsync<List<SearchCardDto>>(cacheKey, cancellationToken);
        if (cachedResults != null)
        {
            return cachedResults;
        }

        var entries = await _repository.GetAllEntries(cancellationToken);

        List<SearchCardDto> scoredResults;

        if (context.IsMovesListRequest && !string.IsNullOrWhiteSpace(context.Character))
        {
            // Return all moves for the character ordered by title, no scoring
            scoredResults = entries
                .Where(e => e.Characters.Any(c => c.Name == context.Character))
                .OrderBy(e => e.Title)
                .Take(context.Limit)
                .Select(MapToCard)
                .ToList();
        }
        else
        {
            var scored = entries
                .Select(entry => _scorer.ScoreEntry(entry, context))
                .Where(result => result.score > 0)
                .OrderByDescending(result => result.score)
                .Take(context.Limit)
                .ToList();

            scored = ApplyPostSortRules(scored);

            scoredResults = scored
                .Select(result => MapToCard(result.entry))
                .ToList();
        }

        await _cache.SetAsync(cacheKey, scoredResults, TimeSpan.FromMinutes(15), cancellationToken);

        return scoredResults;
    }

    private static List<(int score, DataEntry entry)> ApplyPostSortRules(List<(int score, DataEntry entry)> results)
    {
        if (results.Count != 2)
            return results;

        var first = results[0].entry;
        var second = results[1].entry;

        // Up-B deduplication: if top result is "upb", the second is almost certainly the same move
        var firstNormalizedName = ExtractNormalizedMoveName(first.Data);
        if (firstNormalizedName == "upb")
            return [results[0]];

        // Aerial/special preference: prefer special move over aerial variant when both score equally
        if (first is FrameData firstFrame && second is FrameData)
        {
            var secondNormalizedName = ExtractNormalizedMoveName(second.Data) ?? string.Empty;
            if (secondNormalizedName.StartsWith("a") && IsSpecialMove(firstNormalizedName))
                return [results[0]];
        }

        return results;
    }

    private static bool IsSpecialMove(string? normalizedName)
    {
        if (string.IsNullOrEmpty(normalizedName)) return false;
        return normalizedName is "neutralb" or "sideb" or "downb" or "upb";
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
        catch (JsonException) { }

        return null;
    }

    private SearchCardDto MapToCard(DataEntry entry)
    {
        var mapper = _mapperFactory.GetMapper(entry);
        return mapper.MapToCard(entry);
    }

    private static string BuildCacheKey(string query, string? character, string? type, int limit, bool isMovesListRequest)
    {
        var key = $"{CacheKeyPrefix}:{query.ToLowerInvariant()}:limit:{limit}";

        if (!string.IsNullOrWhiteSpace(character))
            key += $":char:{character.ToLowerInvariant()}";

        if (!string.IsNullOrWhiteSpace(type))
            key += $":type:{type.ToLowerInvariant()}";

        if (isMovesListRequest)
            key += ":moveslist";

        return key;
    }
}
