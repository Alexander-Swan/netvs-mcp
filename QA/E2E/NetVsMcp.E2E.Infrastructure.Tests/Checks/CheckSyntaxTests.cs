using Capture = NetVsMcp.E2E.Infrastructure.Steps.Capture;

namespace NetVsMcp.E2E.Infrastructure.Tests.Checks;

/// <summary>What README.md says about checks and captures is true.</summary>
public sealed class CheckSyntaxTests
{
    private const string Reply =
        """{ "mode": "break", "frames": [ { "name": "Main", "line": 30 }, { "name": "Run", "line": 12 } ] }""";

    [Theory]
    [InlineData("mode == break")]
    [InlineData("frames.[0].name == Main")]
    [InlineData("frames.[-1].name == Run")]
    [InlineData("..line == 30")]
    [InlineData("frames.*.name == Run")]
    [InlineData("frames.all*.line >= 12")]
    [InlineData("frames.[?name=Run].line == 12")]
    [InlineData("#frames.[??name=Run] == 1")]
    [InlineData("#frames == 2")]
    [InlineData("#frames >= 2")]
    [InlineData("$text ~ MAIN")]
    [InlineData("""frames has {"name":"Main"}""")]
    [InlineData("""mode in ["break","run"]""")]
    [InlineData("#frames == 1+1")]
    [InlineData("missing != 1")]
    [InlineData("missing !~ a")]
    [InlineData("missing !exists")]
    public void TheseHold(string check) => Assert.Empty(ReplyCheck.Evaluate([check], succeeded: true, Reply));

    [Theory]
    [InlineData("frames.*.name == Other")]
    [InlineData("frames.all*.line == 30")]
    [InlineData("mode =~ BREAK")]
    [InlineData("..stopId exists")]
    [InlineData("missing == 1")]
    [InlineData("#missing == 0")]
    [InlineData("err")]
    public void TheseDoNotHold(string check) => Assert.Single(ReplyCheck.Evaluate([check], succeeded: true, Reply));

    [Fact]
    public void AnEmptyListHoldsForNegativeChecksOnly()
    {
        Assert.Empty(ReplyCheck.Evaluate(["all*.id != 5", "all*.id !~ 5"], succeeded: true, "[]"));
        Assert.Single(ReplyCheck.Evaluate(["all*.id == 5"], succeeded: true, "[]"));
    }

    [Fact]
    public void ARefusedCallHasToMentionTheText()
    {
        string[] check = ["err", "$text ~ 999999"];

        Assert.Empty(ReplyCheck.Evaluate(check, succeeded: false, "No code at line 999999."));
        Assert.Single(ReplyCheck.Evaluate(check, succeeded: false, "No code there."));
        Assert.Single(ReplyCheck.Evaluate(check, succeeded: true, "999999"));
        Assert.Empty(ReplyCheck.Evaluate(["err:not here"], succeeded: false, "It is not here."));
    }

    [Fact]
    public void ABrokenConnectionIsNotARefusal()
    {
        const string NoReply = ToolReply.TransportPrefix + "HttpRequestException: Connection refused.";

        Assert.Single(ReplyCheck.Evaluate(["err"], succeeded: false, NoReply));
        Assert.Single(ReplyCheck.Evaluate(["err:refused"], succeeded: false, NoReply));
    }

    [Fact]
    public void CapturesTakeAPathOrTheGroupOfAnExpression()
    {
        Assert.Equal(30L, Capture.ByPath(Reply, "..line"));
        Assert.Equal("000012", Capture.ByPath("""{"text":"id=ui-000012;"}""", @"..text=~^id=ui-(\d{6});"));
    }
}
