using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Outline, definitions, references and call hierarchy.</summary>
public sealed class SymbolTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Asked while the solution still loads, the tool may refuse, but an empty answer would say that nothing uses the
    /// symbol.
    /// </summary>
    /// <remarks>Verified by: The same question once the solution has loaded.</remarks>
    [QaCase("S05-011", "References right after a solution opened are never silently empty",
        Priority.P1, Fixture.Console, Tools = "code_find_references solution_close solution_open")]
    public Task ReferencesRightAfterASolutionOpenedAreNeverSilentlyEmpty() => Contract(AskEarly);

    internal static async Task AskEarly(ContractSteps test)
    {
        var program = test.Run.Files.PathOf(test.FixtureText("program"));
        var call = new CodeFindReferences(program, test.FixtureLine("declLine"), test.FixtureLine("declColumn"));

        var rounds = RunSettings.LongEnabled ? 20 : 3;

        for (var round = 1; round <= rounds; round++)
        {
            await test.Ok(new SolutionClose());
            await test.Ok(new SolutionOpen(test.Run.Files.MainSolution));
            var early = await test.Try(call);

            await test.WaitFor(
                "the references",
                async () => (await test.Ok(call)) is { } found && JsonValue.Text(found).Contains("Program.cs")
                    ? found
                    : null);

            test.Check(
                !early.Succeeded || early.Text.Contains("Program.cs"),
                $"Round {round}: the first answer has the references or is an error: {early.Short()}");
        }
    }

    /// <summary>Every declared member appears with its correct line.</summary>
    /// <remarks>Verified by: Roslyn parse of the file.</remarks>
    [QaCase("S05-002", "Outline and document symbols", Priority.P0, Fixture.Console,
        Tools = "code_document_symbols document_outline", VerifiedBy = typeof(DeclarationsCheck))]
    public Task OutlineAndDocumentSymbols() => Run(async test =>
    {
        await test.Call(
            new DocumentOutline("${fx.program}"),
            expect: "types and members with lines",
            check: ["ok", "#$ >= 3", "$ ~ QaConsole.Program (NamedType)", @"$ =~ Main.*Program\.cs:\d+:\d+"]);

        await test.Call(
            new CodeDocumentSymbols("${fx.program}"),
            expect: "symbols with ranges",
            check: ["ok", "#$ >= 3", "$ ~ QaConsole.Program (NamedType)", @"$ =~ Double.*Program\.cs:\d+:\d+"]);
    });

    /// <summary>Locations are exact file:line:column.</summary>
    /// <remarks>Verified by: Grep for the symbol.</remarks>
    [QaCase("S05-003", "Definition, implementation, references", Priority.P0, Fixture.Console,
        Tools = "code_find_references code_go_to_definition code_go_to_implementation find_implementations",
        VerifiedBy = typeof(SymbolSourcesCheck))]
    public Task DefinitionImplementationReferences() => Run(async test =>
    {
        await test.Call(
            new CodeGoToDefinition("${fx.program}", "${fx.callLine}", "${fx.callColumn}"),
            expect: "declaration location",
            check: ["ok", """$ == ["${fx.program}:${fx.declLine}:${fx.declColumn}"]"""]);

        await test.Call(
            new CodeGoToImplementation("${fx.interfaceFile}", "${fx.interfaceLine}", "${fx.interfaceColumn}"),
            expect: "implementations",
            check:
            [
                "ok",
                "#implementations == 2",
                """implementations has {"symbol":"QaConsole.Circle"}""",
                """implementations has {"symbol":"QaConsole.Square"}"""
            ]);

        await test.Call(
            new FindImplementations("${fx.interfaceFile}", "${fx.interfaceLine}", "${fx.interfaceColumn}"),
            expect: "same set",
            check:
            [
                "ok",
                "#implementations == 2",
                """implementations has {"symbol":"QaConsole.Circle"}""",
                """implementations has {"symbol":"QaConsole.Square"}"""
            ]);

        await test.Call(
            new CodeFindReferences("${fx.program}", "${fx.declLine}", "${fx.declColumn}"),
            expect: "all reference locations",
            check:
            [
                "ok",
                "symbol.name == QaConsole.Program.Double",
                """references has {"location":"${fx.program}:${fx.callLine}:${fx.callColumn}"}"""
            ]);
    });

    /// <summary>Symbol search finds the type and context lines match disk.</summary>
    [QaCase("S05-004", "Workspace symbols and symbol context", Priority.P1, Fixture.Console,
        Tools = "code_workspace_symbols symbol_context")]
    public Task WorkspaceSymbolsAndSymbolContext() => Run(async test =>
    {
        await test.Call(
            new CodeWorkspaceSymbols("${fx.searchText}", maxResults: 20),
            expect: "type found",
            check: ["ok", """$ has {"name":"QaConsole.IShape","kind":"NamedType"}"""]);

        await test.Call(
            new SymbolContext("${fx.program}", "${fx.declLine}", "${fx.declColumn}", contextLines: 3),
            expect: "symbol kind and surrounding lines",
            check:
            [
                "ok",
                "snippet ~ ${fx.declLine}:",
                "snippet ~ Double(int value)",
                "symbol == QaConsole.Program.Double",
                "kind == Method",
                "definitions.[0] == QaConsole/Program.cs:${fx.declLine}:49"]);
    });

    /// <summary>Callers/callees match source.</summary>
    [QaCase("S05-005", "Call hierarchy both directions", Priority.P1, Fixture.Console, Tools = "call_hierarchy_get")]
    public Task CallHierarchyBothDirections() => Run(async test =>
    {
        await test.Call(
            new CallHierarchyGet("${fx.program}", "${fx.declLine}", "${fx.declColumn}", "incoming", maxDepth: 2),
            expect: "callers",
            check:
            [
                "ok",
                "symbol == QaConsole.Program.Double",
                """incoming has {"symbol":"QaConsole.Program.Main"}"""
            ]);

        await test.Call(
            new CallHierarchyGet("${fx.program}", "${fx.declLine}", "${fx.declColumn}", "outgoing", maxDepth: 2),
            expect: "Double calls nothing",
            check: ["ok", "symbol == QaConsole.Program.Double", "#incoming == 0", "#outgoing == 0"]);

        await test.Call(
            new CallHierarchyGet("${fx.program}", "${fx.mainLine}", 23, "outgoing", maxDepth: 2),
            expect: "Main calls Double at callLine",
            check:
            [
                "ok",
                "symbol == QaConsole.Program.Main",
                """outgoing has {"symbol":"QaConsole.Program.Double"}""",
                "outgoing.[?symbol=QaConsole.Program.Double].location == ${fx.program}:${fx.callLine}:${fx.callColumn}"
            ]);
    });

    /// <summary>Language services work per language or report a precise boundary.</summary>
    [QaCase("S05-010", "VB and F# navigation", Priority.P1, Fixture.VisualBasic,
        Tools = "code_go_to_definition document_outline")]
    public Task VBAndFNavigation() => Run(async test =>
    {
        await test.Call(
            new DocumentOutline("${fx.vbFile}"),
            expect: "VB members",
            check: ["ok", "$ ~ QaVb.Program (NamedType)", @"$ =~ Program\.vb:\d+:\d+"]);

        await test.Call(
            new CodeGoToDefinition("${fx.vbFile}", "${fx.vbCallLine}", "${fx.vbCallColumn}"),
            expect: "VB declaration",
            check: ["ok", @"$.[0] =~ ^QaVb/Calculator\.vb:\d+:\d+$"]);

        await test.Call(
            new DocumentOutline("${fx.fsFile}"),
            expect: "F# members or documented boundary",
            check: ["err", "$text ~ Roslyn workspace", "$text ~ F#", "$text ~ QaFs"]);
    });
}
