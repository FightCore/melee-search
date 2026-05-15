using MeleeSearch.Data.Context;
using MeleeSearch.Models.Search;
using MeleeSearch.Repositories.Caching;
using MeleeSearch.Services.Interfaces;
using MeleeSearch.Services.Utilities;
using Microsoft.EntityFrameworkCore;

namespace MeleeSearch.Services.Implementations;

public class MoveAliasPreprocessor : IQueryPreprocessor
{
    private const double JaroWinklerThreshold = 0.8;
    private const string CacheKey = "move-aliases";

    public int Priority => 3;

    private readonly MeleeSearchDbContext _context;
    private readonly ICacheService _cache;

    public MoveAliasPreprocessor(MeleeSearchDbContext context, ICacheService cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<SearchContext> PreprocessQueryAsync(SearchContext searchContext, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchContext.Query))
            return searchContext;

        var aliases = await GetMoveAliasesAsync(cancellationToken);
        var compactQuery = TextNormalizer.NormalizeCompact(searchContext.Query);

        foreach (var (term, replacement) in aliases)
        {
            var score = JaroWinklerDistance.Calculate(TextNormalizer.NormalizeCompact(term), compactQuery);
            if (score >= JaroWinklerThreshold)
            {
                searchContext.Query = replacement;
                return searchContext;
            }
        }

        return searchContext;
    }

    private async Task<List<(string Term, string Replacement)>> GetMoveAliasesAsync(CancellationToken cancellationToken)
    {
        var cached = await _cache.GetAsync<List<(string, string)>>(CacheKey, cancellationToken);
        if (cached != null) return cached;

        var aliases = await _context.Aliases
            .AsNoTracking()
            .Where(a => a.AliasType == "move")
            .Select(a => new ValueTuple<string, string>(a.Term, a.Replacement))
            .ToListAsync(cancellationToken);

        await _cache.SetAsync(CacheKey, aliases, TimeSpan.FromHours(1), cancellationToken);
        return aliases;
    }
}
