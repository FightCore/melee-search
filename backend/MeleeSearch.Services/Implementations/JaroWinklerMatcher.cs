using MeleeSearch.Services.Interfaces;
using MeleeSearch.Services.Utilities;

namespace MeleeSearch.Services.Implementations;

public class JaroWinklerMatcher : IStringMatcher
{
    public int CalculateMatchScore(string text1, string text2) =>
        JaroWinklerDistance.CalculateAsScore(text1, text2);
}
