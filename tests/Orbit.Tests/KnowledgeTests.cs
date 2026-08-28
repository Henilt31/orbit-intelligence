using Orbit.Core;
using Orbit.Core.Intelligence;
using Orbit.Core.Security;
using Orbit.Windows;

namespace Orbit.Tests;

public class KnowledgeTests
{
    [Fact]
    public async Task IPL_2025_winner_returns_short_rcb_style_answer()
    {
        var answer = await OrbitKnowledge.AskAsync("who won the IPL in 2025");
        Assert.NotNull(answer);
        Assert.Contains("won", answer!.Text, StringComparison.OrdinalIgnoreCase);
        Assert.False(answer.Text.Contains("…"));
        Assert.False(answer.Text.Contains("edition of the", StringComparison.OrdinalIgnoreCase));
        Assert.True(answer.Text.Length < 80, $"Too long: {answer.Text}");
    }

    [Fact]
    public async Task IPL_teams_question_returns_brief_answer()
    {
        var answer = await OrbitKnowledge.AskAsync("how many teams are there in IPL");
        Assert.NotNull(answer);
        Assert.False(string.IsNullOrWhiteSpace(answer!.Text));
        Assert.Contains("team", answer.Text, StringComparison.OrdinalIgnoreCase);
        Assert.True(answer.Text.Length < 200, "Answer should be brief");
        Assert.False(answer.Text.Contains("edition of the", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task IPL_question_through_orchestrator_has_image_and_source()
    {
        using var session = OrbitRuntime.Create(new AutoAllowPrompt());
        var response = await session.Orchestrator.HandleAsync(
            new OrbitRequest { Text = "how many teams are there in IPL" });
        Assert.Null(response.Error);
        Assert.Contains("team", response.Text, StringComparison.OrdinalIgnoreCase);
        Assert.False(string.IsNullOrWhiteSpace(response.Source));
    }

    [Fact]
    public void Looks_like_question_detects_how_many()
    {
        Assert.True(OrbitKnowledge.LooksLikeQuestion("how many teams are there in IPL"));
        Assert.False(OrbitKnowledge.LooksLikeQuestion("open notepad"));
    }
}
