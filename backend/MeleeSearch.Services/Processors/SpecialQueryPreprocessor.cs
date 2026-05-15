using MeleeSearch.Models.Search;
using MeleeSearch.Services.Interfaces;
using MeleeSearch.Services.Utilities;

namespace MeleeSearch.Services.Implementations;

public class SpecialQueryPreprocessor : IQueryPreprocessor
{
    private const double JaroWinklerThreshold = 0.8;

    public int Priority => 5;

    public Task<SearchContext> PreprocessQueryAsync(SearchContext searchContext, CancellationToken cancellationToken = default)
    {
        // For Young Link, remove "link" from move query (e.g. "young link fair" -> "young fair")
        // This prevents link from taking priority.
        if (searchContext.Character == "younglink" && !string.IsNullOrWhiteSpace(searchContext.Query))
        {
            var tokens = searchContext.Query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var filtered = tokens.Where(t => !t.Equals("link", StringComparison.OrdinalIgnoreCase)).ToArray();
            searchContext.Query = string.Join(' ', filtered);
        }

        // "moves" keyword: user wants a full move list for the character
        if (!string.IsNullOrWhiteSpace(searchContext.Character) && !string.IsNullOrWhiteSpace(searchContext.Query))
        {
            var compactQuery = TextNormalizer.NormalizeCompact(searchContext.Query);
            if (JaroWinklerDistance.Calculate(compactQuery, "moves") >= JaroWinklerThreshold)
            {
                searchContext.IsMovesListRequest = true;
                searchContext.Query = string.Empty;
            }
        }

        return Task.FromResult(searchContext);
    }
}
