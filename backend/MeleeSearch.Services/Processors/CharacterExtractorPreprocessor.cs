using MeleeSearch.Data.Context;
using MeleeSearch.Data.Statics;
using MeleeSearch.Models.Search;
using MeleeSearch.Repositories.Caching;
using MeleeSearch.Services.Interfaces;
using MeleeSearch.Services.Utilities;
using Microsoft.EntityFrameworkCore;

namespace MeleeSearch.Services.Implementations;

public class CharacterExtractorPreprocessor : IQueryPreprocessor
{
    private const double JaroWinklerThreshold = 0.8;
    private const string CacheKey = "character-aliases";

    public int Priority => 2;

    private readonly MeleeSearchDbContext _context;
    private readonly ICacheService _cache;

    public CharacterExtractorPreprocessor(MeleeSearchDbContext context, ICacheService cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<SearchContext> PreprocessQueryAsync(SearchContext searchContext, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchContext.Query) || !string.IsNullOrWhiteSpace(searchContext.Character))
            return searchContext;

        var aliasMap = await GetCharacterAliasMapAsync(cancellationToken);
        var tokens = searchContext.Query.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var candidate = string.Empty;
        string? foundCharacter = null;
        int lastMatchIndex = -1;
        double highestScore = 0;

        for (var i = 0; i < tokens.Length; i++)
        {
            candidate += TextNormalizer.NormalizeCompact(tokens[i]);

            foreach (var (aliasTerm, canonicalName) in aliasMap)
            {
                var score = JaroWinklerDistance.Calculate(aliasTerm, candidate);
                if (score >= JaroWinklerThreshold && score > highestScore)
                {
                    highestScore = score;
                    foundCharacter = canonicalName;
                    lastMatchIndex = i;
                }
            }
        }

        if (foundCharacter != null)
        {
            searchContext.Character = foundCharacter;
            searchContext.Query = string.Join(' ', tokens[(lastMatchIndex + 1)..]);
        }

        return searchContext;
    }

    private async Task<Dictionary<string, string>> GetCharacterAliasMapAsync(CancellationToken cancellationToken)
    {
        var cached = await _cache.GetAsync<Dictionary<string, string>>(CacheKey, cancellationToken);
        if (cached != null) return cached;

        var dbAliases = await _context.Aliases
            .AsNoTracking()
            .Where(a => a.AliasType == "character")
            .Select(a => new { a.Term, a.Replacement })
            .ToListAsync(cancellationToken);

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Canonical character names map to themselves (already compact-normalized)
        foreach (var name in Characters.MeleeCharacters)
            map[name] = name;

        // DB aliases (term already compact-normalized in most cases, but apply NormalizeCompact to be safe)
        foreach (var alias in dbAliases)
            map[TextNormalizer.NormalizeCompact(alias.Term)] = alias.Replacement;

        await _cache.SetAsync(CacheKey, map, TimeSpan.FromHours(1), cancellationToken);
        return map;
    }
}
