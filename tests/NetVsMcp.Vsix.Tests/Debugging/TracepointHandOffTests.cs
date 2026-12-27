using System;
using System.Linq;
using Microsoft.VisualStudio.Debugger.Interop;
using NetVsMcp.Vsix.Capabilities.Debugging.Exceptions;
using NetVsMcp.Vsix.Capabilities.Debugging.Execution;
using NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

namespace NetVsMcp.Vsix.Tests.Debugging;

public sealed class TracepointHandOffTests
{
    private static TracepointSource A => new("Order.cs, line 10 character 9", "pricing", "C:/App/Order.cs", 10, "offset={offset}");
    private static TracepointSource B => new("Order.cs, line 20 character 9", null, "C:/App/Order.cs", 20, "b={b}");

    [Theory]
    [InlineData("{System.DateTimeOffset}", "System.DateTimeOffset", true)]
    [InlineData("{Plain}", "Plain", true)]
    [InlineData("{12/15/2026 10:30:00 AM}", "System.DateTime", false)]
    [InlineData("Id=7, Name=\"Ada\"", "Customer", false)]
    [InlineData("{}", "", false)]
    public void TypeNameOnlyValuesAreRecognized(string value, string type, bool expected) =>
        Assert.Equal(expected, TracepointValueFallback.IsTypeNameOnly(value, type));

    [Theory]
    [InlineData("error CS0103: The name 'nosuch' does not exist in the current context", false)]
    [InlineData("error BC30451: 'nosuch' is not declared.", false)]
    [InlineData("Evaluation of method System.DateTimeOffset.ToString requires calling method System.Globalization.DateTimeFormatInfo.get_DateTimeOffsetPattern, which cannot be called in this context.", true)]
    [InlineData("Die Auswertung der Methode erfordert einen Aufruf, der in diesem Kontext nicht möglich ist.", true)]
    [InlineData("Expression evaluation failed (0x80004005).", true)]
    public void OnlyCompileErrorsAreKeptAsErrors(string failure, bool mayNeedRealCall) =>
        Assert.Equal(mayNeedRealCall, TracepointValueFallback.MayNeedRealCall(failure));

    // Side-effect-free results observed live in VS 18 for count++, ToUpper(), a DateTimeOffset,
    // a plain object, a DateTime, a missing name and a null dereference.
    [Theory]
    [InlineData(null, null, "This expression causes side effects and will not be evaluated", true, "Refused")]
    [InlineData(null, null, "Dieser Ausdruck verursacht Nebenwirkungen und wird nicht ausgewertet.", true, "Refused")]
    [InlineData("{System.DateTimeOffset}", "System.DateTimeOffset", null, false, "NeedsVisualStudio")]
    [InlineData("{TpFixture.Plain}", "TpFixture.Plain", null, false, "NeedsVisualStudio")]
    // Regression (review): an object holding a DateTimeOffset on some hits only.
    [InlineData("{System.DateTimeOffset}", "object {System.DateTimeOffset}", null, false, "NeedsVisualStudio")]
    [InlineData("0", "object {int}", null, false, "Show")]
    [InlineData("{Mut#1}", "TpFixture.MutatingToString", null, false, "NeedsVisualStudio")]
    [InlineData("{Mut#1}", "object {TpFixture.MutatingToString}", null, false, "NeedsVisualStudio")]
    [InlineData("{int[5]}", "int[]", null, false, "Show")]
    [InlineData("Id=7, Name=\"Ada\"", "Customer", null, false, "Show")]
    [InlineData("{12/31/2026 11:59:58 PM}", "System.DateTime", null, false, "Show")]
    [InlineData(null, null, "error CS0103: The name 'noSuchSymbol' does not exist in the current context", false, "KeepError")]
    [InlineData(null, null, "Evaluation of method System.DateTimeOffset.ToString requires calling method System.Globalization.DateTimeFormatInfo.get_DateTimeOffsetPattern, which cannot be called in this context.", false, "NeedsVisualStudio")]
    [InlineData("'nul.Length' threw an exception of type 'System.NullReferenceException'", "int {System.NullReferenceException}", null, false, "Show")]
    public void SideEffectFreeCheckRoutesEachExpression(string? value, string? type, string? failure, bool refused, string expected) =>
        Assert.Equal(expected, TracepointValueFallback.Classify(value, type, failure, refused).ToString());

    // A value the collector evaluated for real that still needs a real call, or shows only
    // "{Type}", sends the hit to VS.
    [Theory]
    [InlineData("\"P1-G0\"", "string", null, false)]
    [InlineData("{TpFixture.Plain}", "TpFixture.Plain", null, true)]
    [InlineData("{Mut#2}", "TpFixture.MutatingToString", null, true)]
    [InlineData(null, null, "Evaluation of method Native.Call requires calling a method which cannot be called in this context.", true)]
    [InlineData(null, null, "Вычисление метода требует вызова, который невозможен в этом контексте.", true)]
    [InlineData(null, null, "error CS0103: The name 'missing' does not exist in the current context", false)]
    public void ARealEvaluationThatNeedsACallNeedsVisualStudio(string? value, string? type, string? failure, bool expected) =>
        Assert.Equal(expected, TracepointValueFallback.NeedsVisualStudioAfterRun(value, type, failure));

    // Rechecking every hit doubled the cost of plain values; types that cannot change how they
    // display are checked once per tracepoint.
    [Theory]
    [InlineData("int", true)]
    [InlineData("string", true)]
    [InlineData("int[]", true)]
    [InlineData("int?", true)]
    [InlineData("double[,]", true)]
    [InlineData("System.DateTime", true)]
    [InlineData("Integer()", true)]
    [InlineData("object", false)]
    [InlineData("object {int}", false)]
    [InlineData("TpFixture.Custom", false)]
    [InlineData("System.DateTimeOffset", false)]
    [InlineData(null, false)]
    public void OnlyTypesThatAlwaysDisplayAloneSkipTheCheck(string? type, bool expected) =>
        Assert.Equal(expected, TracepointValueFallback.IsSteadyType(type));

    // Regression (review R01): a call the side-effect-free check refuses cannot run in the hit
    // notification either. It goes to VS on its first hit, before anything has run.
    [Theory]
    [InlineData("offset={offset.ToString()}")]
    [InlineData("{count++} {offset.ToString()}")]
    [InlineData("{offset.ToString()} {count++}")]
    [InlineData("n={count++}")]
    public void RefusedExpressionsGoToVisualStudioBeforeAnythingRuns(string message)
    {
        var store = new TracepointResultsStore();
        var source = A with { Message = message };
        var evaluator = new FakeEvaluator
        {
            ["count++"] = new(TracepointCheck.Refused, false, "1"),
            ["offset.ToString()"] = new(TracepointCheck.Refused, false, null, "cannot be called in this context"),
        };

        var outcome = TracepointHitFlow.Run(store, source, TracepointMessageTemplate.Parse(message), evaluator);

        Assert.True(outcome.HandOff);
        Assert.Null(outcome.Error);
        Assert.Equal(0, evaluator.Evaluations);
        Assert.True(store.IsLeftToVisualStudio(source));
    }

    // A value that passed the check but needs a real call when evaluated also goes to VS on this
    // hit: it passed the side-effect-free check, so evaluating it changed nothing.
    [Fact]
    public void ARealEvaluationThatNeedsACallHandsOffTheSameHit()
    {
        var store = new TracepointResultsStore();
        var evaluator = new FakeEvaluator { ["offset"] = new(TracepointCheck.Show, false, "{System.DateTimeOffset}", NeedsVisualStudio: true) };

        var outcome = TracepointHitFlow.Run(store, A, TracepointMessageTemplate.Parse(A.Message), evaluator);

        Assert.True(outcome.HandOff);
        Assert.Equal(1, evaluator.Evaluations);
        Assert.True(store.IsLeftToVisualStudio(A));
    }

    [Fact]
    public void ShownValuesStayWithTheCollectorAndSteadyTypesAreCheckedOnce()
    {
        var store = new TracepointResultsStore();
        store.SetSources(new[] { A with { Message = "i={i} s={s}" } }, Array.Empty<(string, int)>());
        var source = A with { Message = "i={i} s={s}" };
        var evaluator = new FakeEvaluator
        {
            ["i"] = new(TracepointCheck.Show, true, "7"),
            ["s"] = new(TracepointCheck.Show, false, "{TpFixture.Custom}x"),
        };
        var parts = TracepointMessageTemplate.Parse(source.Message);

        var first = TracepointHitFlow.Run(store, source, parts, evaluator);
        var second = TracepointHitFlow.Run(store, source, parts, evaluator);

        Assert.False(first.HandOff);
        Assert.Equal("i=7 s={TpFixture.Custom}x", first.Message);
        Assert.Equal(first, second);
        Assert.Equal(1, evaluator.ChecksOf("i"));
        Assert.Equal(2, evaluator.ChecksOf("s"));
        Assert.Equal(4, evaluator.Evaluations);
        Assert.False(store.IsLeftToVisualStudio(source));
    }

    [Fact]
    public void CompileErrorsStayWithTheCollector()
    {
        var store = new TracepointResultsStore();
        var source = A with { Message = "x={missing}" };
        const string failure = "error CS0103: The name 'missing' does not exist in the current context";
        var evaluator = new FakeEvaluator { ["missing"] = new(TracepointCheck.KeepError, false, null, failure) };

        var outcome = TracepointHitFlow.Run(store, source, TracepointMessageTemplate.Parse(source.Message), evaluator);

        Assert.False(outcome.HandOff);
        Assert.Equal(failure, outcome.Error);
        Assert.Equal("x=<error: " + failure + ">", outcome.Message);
    }

    // Regression (review R02): an object that shows on one hit and needs a call on the next is
    // rechecked on every hit and goes to VS once it needs a call, before it is evaluated.
    [Fact]
    public void ValuesWhoseDisplayChangesBetweenHitsAreRoutedPerHit()
    {
        var store = new TracepointResultsStore();
        var evaluator = new FakeEvaluator { ["offset"] = new(TracepointCheck.Show, false, "0") };
        var parts = TracepointMessageTemplate.Parse(A.Message);

        Assert.Equal("offset=0", TracepointHitFlow.Run(store, A, parts, evaluator).Message);
        evaluator["offset"] = new(TracepointCheck.NeedsVisualStudio, false, "{System.DateTimeOffset}");
        Assert.True(TracepointHitFlow.Run(store, A, parts, evaluator).HandOff);

        Assert.Equal(2, evaluator.ChecksOf("offset"));
        Assert.Equal(1, evaluator.Evaluations);
        Assert.True(store.IsLeftToVisualStudio(A));
    }

    private sealed class FakeExpression(TracepointCheck route, bool steady, string? value, string? failure = null, bool NeedsVisualStudio = false)
    {
        public TracepointCheck Route { get; } = route;
        public bool Steady { get; } = steady;
        public string? Value { get; } = value;
        public string? Failure { get; } = failure;
        public bool NeedsVisualStudio { get; } = NeedsVisualStudio;
    }

    private sealed class FakeEvaluator : ITracepointHitEvaluator
    {
        private readonly System.Collections.Generic.Dictionary<string, FakeExpression> expressions = new();
        private readonly System.Collections.Generic.Dictionary<string, int> checks = new();

        internal int Evaluations { get; private set; }

        public FakeExpression this[string expression] { set => expressions[expression] = value; }

        internal int ChecksOf(string expression) => checks.TryGetValue(expression, out var count) ? count : 0;

        public TracepointCheck Check(string expression, out bool steady)
        {
            checks[expression] = ChecksOf(expression) + 1;
            var fake = expressions[expression];
            steady = fake.Steady;
            return fake.Route;
        }

        public TracepointEvaluation Evaluate(string expression)
        {
            Evaluations++;
            var fake = expressions[expression];
            return new(fake.Value, fake.Failure, fake.NeedsVisualStudio);
        }

        public string Keyword(string keyword) => keyword;
    }

    [Fact]
    public void SteadyExpressionsAreForgottenWithTheirTracepoint()
    {
        var store = new TracepointResultsStore();
        store.SetSources(new[] { A }, Array.Empty<(string, int)>());
        store.MarkSteady(A, "i");
        Assert.True(store.IsSteady(A, "i"));
        Assert.False(store.IsSteady(A, "token"));
        Assert.False(store.IsSteady(A with { Message = "other {i}" }, "i"));
        store.SetSources(Array.Empty<TracepointSource>(), Array.Empty<(string, int)>());
        store.SetSources(new[] { A }, Array.Empty<(string, int)>());
        Assert.False(store.IsSteady(A, "i"));
    }

    [Theory]
    [InlineData("offset={offset}", "offset=1", true)]
    [InlineData("offset={offset}", "b=1", false)]
    [InlineData("a={a} b={b}", "b=1 a=2", false)]
    [InlineData("{a}", "anything", true)]
    [InlineData("in $FUNCTION: {a}", "in App.Order.Total(): line 1\r\nline 2", true)]
    [InlineData(@"\{literal\} {a}", @"\{literal\} 1", true)]
    [InlineData("{{literal}} {a}", "{literal} 1", true)]
    [InlineData("cost $5 {a}", "cost $5 1", true)]
    [InlineData("  padded  {a}  ", "padded 1", true)]
    [InlineData("open {a", "whatever Visual Studio says", true)]
    public void TextFitsAMessageWithTheSameFixedWords(string message, string text, bool expected) =>
        Assert.Equal(expected, TracepointMessageTemplate.Fits(message, text));

    [Fact]
    public void TextOfALaterHitIsNotStoredUnderASkippedOne()
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A, 1, 42, 7);
        store.ExpectVisualStudioMessage(B, 1, 42, 7);
        Assert.True(store.CompleteVisualStudioMessage(42, 7, "b=2"));
        var records = store.Read(new()).Records.ToArray();
        Assert.Equal(2, records.Length);
        Assert.Equal((A.Name, TracepointResultsStore.MissingVisualStudioMessage), (records[0].Name, records[0].EvaluationError));
        Assert.Equal((B.Name, "b=2", null), (records[1].Name, records[1].Message, records[1].EvaluationError));
    }

    [Fact]
    public void TextThatFitsNoWaitingHitIsKeptWithAnError()
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A, 1, 42, 7);
        Assert.True(store.CompleteVisualStudioMessage(42, 7, "b=2"));
        var record = Assert.Single(store.Read(new()).Records);
        Assert.Equal(("b=2", TracepointResultsStore.UnexpectedVisualStudioMessage), (record.Message, record.EvaluationError));
    }

    [Fact]
    public void EqualWaitingHitsAreCompletedOneByOne()
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A, 1, 42, 7);
        store.ExpectVisualStudioMessage(A, 1, 42, 7);
        Assert.True(store.CompleteVisualStudioMessage(42, 7, "offset=1"));
        Assert.True(store.CompleteVisualStudioMessage(42, 7, "offset=2"));
        Assert.False(store.CompleteVisualStudioMessage(42, 7, "offset=3"));
        Assert.Equal(new[] { "offset=1", "offset=2" }, store.Read(new()).Records.Select(r => r.Message));
    }

    [Theory]
    [InlineData("offset={offset}", "offset=<EVALUATION ERROR>", true)]
    [InlineData("offset={offset}", "offset=1", false)]
    [InlineData("<EVALUATION ERROR> {offset}", "<EVALUATION ERROR> 1", false)]
    public void ValueVisualStudioCouldNotEvaluateIsReportedAsAnError(string template, string shown, bool failed)
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A with { Message = template }, 3, 42, 7);
        Assert.True(store.CompleteVisualStudioMessage(42, 7, shown));
        var record = Assert.Single(store.Read(new()).Records);
        Assert.Equal(shown, record.Message);
        Assert.Equal(failed ? TracepointResultsStore.FailedVisualStudioEvaluation : null, record.EvaluationError);
    }

    [Fact]
    public void HandedOffHitIsCompletedByVisualStudiosMessage()
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A, 3, 42, 7);
        Assert.Empty(store.Read(new()).Records);
        Assert.True(store.CompleteVisualStudioMessage(42, 7, "offset={12/15/2026 10:30:00 AM -06:00}\r\n"));
        var record = Assert.Single(store.Read(new()).Records);
        Assert.Equal("offset={12/15/2026 10:30:00 AM -06:00}", record.Message);
        Assert.Equal(A.Name, record.Name);
        Assert.Equal("pricing", record.GroupName);
        Assert.Equal(10, record.Line);
        Assert.Equal(3, record.Generation);
        Assert.Equal(42, record.ProcessId);
        Assert.Equal(7u, record.ThreadId);
        Assert.Null(record.EvaluationError);
    }

    [Fact]
    public void MessagesWithoutAWaitingHitAreIgnored()
    {
        var store = new TracepointResultsStore();
        Assert.False(store.CompleteVisualStudioMessage(42, 7, "unrelated"));
        store.ExpectVisualStudioMessage(A, 1, 42, 7);
        Assert.False(store.CompleteVisualStudioMessage(99, 7, "other process"));
        Assert.Empty(store.Read(new()).Records);
    }

    [Fact]
    public void MessagesMatchTheirThread()
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A, 1, 42, 7);
        store.ExpectVisualStudioMessage(A, 1, 42, 8);
        Assert.True(store.CompleteVisualStudioMessage(42, 8, "offset=8"));
        Assert.False(store.CompleteVisualStudioMessage(42, 8, "offset=8"));
        Assert.False(store.CompleteVisualStudioMessage(42, null, "offset=none"));
        Assert.True(store.CompleteVisualStudioMessage(42, 7, "offset=7"));
        Assert.Equal(new (uint?, string)[] { (8, "offset=8"), (7, "offset=7") },
            store.Read(new()).Records.Select(r => (r.ThreadId, r.Message)));
    }

    [Fact]
    public void HitsWithoutAKnownThreadTakeAnyThreadsMessage()
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A, 1, 42, null);
        store.ExpectVisualStudioMessage(B, 1, 42, 7);
        Assert.True(store.CompleteVisualStudioMessage(42, 7, "b=7"));
        Assert.True(store.CompleteVisualStudioMessage(42, 8, "offset=8"));
        Assert.Equal(new[] { (B.Name, "b=7"), (A.Name, "offset=8") }, store.Read(new()).Records.Select(r => (r.Name!, r.Message)));
    }

    [Fact]
    public void AbandonedHitsAreRecordedAsIncomplete()
    {
        var store = new TracepointResultsStore();
        store.ExpectVisualStudioMessage(A, 1, 42, 7);
        store.ExpectVisualStudioMessage(B, 1, 43, 8);
        store.AbandonVisualStudioMessages(42);
        var record = Assert.Single(store.Read(new()).Records);
        Assert.Equal(A.Name, record.Name);
        Assert.Equal(TracepointResultsStore.MissingVisualStudioMessage, record.EvaluationError);
        store.AbandonVisualStudioMessages(null);
        Assert.Equal(2, store.Read(new()).Records.Count);
        Assert.False(store.CompleteVisualStudioMessage(43, 8, "too late"));
    }

    [Fact]
    public async System.Threading.Tasks.Task HandedOffFileHitsAreWrittenToTheirFile()
    {
        var path = System.IO.Path.GetTempFileName();
        try
        {
            var store = new TracepointResultsStore();
            store.ExpectVisualStudioMessage(A with { FilePath = store.PrepareFile(path) }, 1, 42, 7);
            Assert.True(store.CompleteVisualStudioMessage(42, 7, "offset={12/15/2026 10:30:00 AM -06:00}"));
            await store.FlushFilesAsync();
            var line = Assert.Single(System.IO.File.ReadAllLines(path));
            Assert.Contains("12/15/2026 10:30:00 AM -06:00", line);
            Assert.Empty(store.Read(new()).Records);
        }
        finally { System.IO.File.Delete(path); }
    }

    [Fact]
    public void LeftToVisualStudioIsRememberedPerExactTracepointUntilItChangesOrGoes()
    {
        var store = new TracepointResultsStore();
        store.SetSources(new[] { A, B }, Array.Empty<(string, int)>());
        store.LeaveToVisualStudio(A);
        Assert.True(store.IsLeftToVisualStudio(A));
        Assert.False(store.IsLeftToVisualStudio(B));
        // An edited message is a different tracepoint: the collector evaluates it again.
        Assert.False(store.IsLeftToVisualStudio(A with { Message = "offset={offset.DateTime}" }));
        store.SetSources(new[] { B }, Array.Empty<(string, int)>());
        store.SetSources(new[] { A, B }, Array.Empty<(string, int)>());
        Assert.False(store.IsLeftToVisualStudio(A));
    }

    private sealed class Message(string text, enum_MESSAGETYPE reason = enum_MESSAGETYPE.MT_REASON_TRACEPOINT) : IDebugEvent2, IDebugMessageEvent2
    {
        public int GetAttributes(out uint attributes) { attributes = 0; return 0; }
        public int GetMessage(enum_MESSAGETYPE[] type, out string message, out uint flags, out string helpFile, out uint helpId)
        { type[0] = enum_MESSAGETYPE.MT_OUTPUTSTRING | reason; message = text; flags = 0; helpFile = string.Empty; helpId = 0; return 0; }
        public int SetResponse(uint response) => 0;
    }

    private sealed class Destroyed : IDebugEvent2, IDebugProgramDestroyEvent2
    {
        public int GetAttributes(out uint attributes) { attributes = 0; return 0; }
        public int GetExitCode(out uint exitCode) { exitCode = 0; return 0; }
    }

    [Fact]
    public void ObserverPassesMessageEventsToTheCollector()
    {
        var store = new TracepointResultsStore();
        using var bridge = TracepointCollectionBridge.Attach(store, () => 1);
        var execution = new DebugExecutionTracker();
        execution.Initialize("dbgRunMode");
        var observer = new DebugExceptionEventObserver(execution, new DebugExceptionTracker());
        store.ExpectVisualStudioMessage(A, 1, null, null);
        var messageId = typeof(IDebugMessageEvent2).GUID;
        // Program output and the collector's own text carry no tracepoint reason.
        Assert.Equal(0, observer.Event(null!, null!, null!, null!, new Message("offset=1\n", 0), ref messageId, 0));
        Assert.Empty(store.Read(new()).Records);
        Assert.Equal(0, observer.Event(null!, null!, null!, null!, new Message("offset={real value}\n"), ref messageId, 0));
        Assert.Equal("offset={real value}", Assert.Single(store.Read(new()).Records).Message);

        store.ExpectVisualStudioMessage(B, 1, null, null);
        var destroyId = typeof(IDebugProgramDestroyEvent2).GUID;
        Assert.Equal(0, observer.Event(null!, null!, null!, null!, new Destroyed(), ref destroyId, 0));
        Assert.Equal(TracepointResultsStore.MissingVisualStudioMessage, store.Read(new()).Records.Last().EvaluationError);
    }
}
