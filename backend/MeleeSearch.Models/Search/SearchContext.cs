namespace MeleeSearch.Models.Search;

/// <summary>
/// Represents the context for a search operation, including the query and optional filters.
/// </summary>
public class SearchContext
{
    /// <summary>
    /// The search query string.
    /// </summary>
    public required string Query { get; set; }

    /// <summary>
    /// Optional character filter to limit search results to a specific character.
    /// </summary>
    public string? Character { get; set; }

    /// <summary>
    /// Optional preferred data entry type filter (e.g., "frame_data", "character_attribute").
    /// </summary>
    public string? PreferredDataEntryType { get; set; }

    /// <summary>
    /// Maximum number of results to return. Defaults to 5, capped at 50.
    /// </summary>
    public int Limit { get; set; } = 5;

    /// <summary>
    /// Set when the user queries for a character's full move list.
    /// </summary>
    public bool IsMovesListRequest { get; set; }
}
