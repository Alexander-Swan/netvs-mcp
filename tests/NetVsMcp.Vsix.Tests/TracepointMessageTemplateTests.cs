using System;
using System.Collections.Generic;
using NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

namespace NetVsMcp.Vsix.Tests;

public sealed class TracepointMessageTemplateTests
{
    [Fact]
    public void SeparatesKeywordsExpressionsAndLiteralEscapes()
    {
        var parts = TracepointMessageTemplate.Parse(@"price={price,nq} $PID $TID \{literal\} {{braces}} $UNKNOWN \$PID");
        var text = TracepointMessageTemplate.Render(parts, e => "value:" + e, k => "keyword:" + k, out var error);
        Assert.Null(error);
        Assert.Equal("price=value:price,nq keyword:$PID keyword:$TID {literal} {braces} $UNKNOWN $PID", text);
    }

    [Theory]
    [InlineData("{new[] { 1, 2 }[0]}", "new[] { 1, 2 }[0]")]
    [InlineData("{\"}\"}", "\"}\"")]
    [InlineData("{@\"a\"\"}b\"}", "@\"a\"\"}b\"")]
    [InlineData("{value /* } */}", "value /* } */")]
    public void PreservesNestedAndQuotedExpressionSyntax(string input, string expected)
    {
        var expression = Assert.Single(TracepointMessageTemplate.Parse(input));
        Assert.True(expression.Expression); Assert.Equal(expected, expression.Text);
    }

    [Fact]
    public void FailedExpressionsAreNeverRetriedAndLaterPartsRemainReadable()
    {
        var calls = new List<string>();
        var text = TracepointMessageTemplate.Render(TracepointMessageTemplate.Parse("before {Increment()} after {i}"), e =>
        {
            calls.Add(e); if (e == "Increment()") throw new InvalidOperationException("timeout"); return "4";
        }, k => k, out var error);
        Assert.Equal(new[] { "Increment()", "i" }, calls);
        Assert.Equal("before <error: timeout> after 4", text); Assert.Equal("timeout", error);
    }

    [Theory]
    [InlineData("value={i")]
    [InlineData("value={\"unterminated}")]
    [InlineData("value={i /* unterminated}")]
    public void RejectsIncompleteExpressionsBeforeEvaluation(string input) =>
        Assert.Throws<FormatException>(() => TracepointMessageTemplate.Parse(input));

    [Fact]
    public void LongMessagesAndLiteralKeywordPrefixesArePreserved()
    {
        var input = new string('x', 500000) + "$PID_extra";
        Assert.Equal(input, TracepointMessageTemplate.Render(TracepointMessageTemplate.Parse(input), e => e, k => "wrong", out _));
    }
}
