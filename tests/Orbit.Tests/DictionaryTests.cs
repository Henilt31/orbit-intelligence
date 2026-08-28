using Orbit.Core.Intelligence;

namespace Orbit.Tests;

public class DictionaryTests
{
    [Fact]
    public void Extracts_term_from_angry_meaning()
    {
        Assert.True(OrbitDictionary.TryExtractTerm("angry meaning", out var term));
        Assert.Equal("angry", term);
    }

    [Fact]
    public void Extracts_term_from_meaning_of_phrase()
    {
        Assert.True(OrbitDictionary.TryExtractTerm("meaning of break a leg", out var term));
        Assert.Equal("break a leg", term);
    }

    [Fact]
    public void Looks_like_dictionary_query()
    {
        Assert.True(OrbitDictionary.LooksLikeDictionaryQuery("define happy"));
        Assert.True(OrbitKnowledge.LooksLikeQuestion("angry meaning"));
        Assert.False(OrbitDictionary.LooksLikeDictionaryQuery("open notepad"));
    }

    [Fact]
    public async Task Angry_meaning_returns_definition()
    {
        var answer = await OrbitDictionary.LookupAsync("angry meaning");
        Assert.NotNull(answer);
        Assert.Contains("angry", answer!.Text, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(answer.Source));
    }
}
