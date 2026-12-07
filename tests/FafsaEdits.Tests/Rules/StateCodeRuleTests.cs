using FafsaEdits.Core.Engine;
using FafsaEdits.Core.Rules;
using FafsaEdits.Tests.Support;

namespace FafsaEdits.Tests.Rules;

public class StateCodeRuleTests
{
    private readonly StateCodeRule _rule = new();

    private RuleCheck Check(string? state) =>
        _rule.Evaluate(TestData.ValidApplication() with { StateOfResidence = state }, Engines.Context());

    [Theory]
    [InlineData("CA")]
    [InlineData("NY")]
    [InlineData("WY")]
    [InlineData("DC")]
    [InlineData("PR")]
    [InlineData("ca")]
    [InlineData(" tx ")]
    public void Valid_codes_pass(string state) => Assert.Equal(RuleOutcome.Passed, Check(state).Outcome);

    [Theory]
    [InlineData("XX")]
    [InlineData("C")]
    [InlineData("CAL")]
    [InlineData("California")]
    [InlineData("AA")] // military "state" codes are not a state of legal residence
    public void Invalid_codes_fail(string state)
    {
        var check = Check(state);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Equal(["stateOfResidence"], check.Fields);
        Assert.Contains(state, check.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Missing_state_fails(string? state)
    {
        var check = Check(state);

        Assert.Equal(RuleOutcome.Failed, check.Outcome);
        Assert.Contains("missing", check.Message);
    }

    [Fact]
    public void List_has_50_states_dc_and_5_territories() => Assert.Equal(56, StateCodeRule.ValidCodes.Count);
}
