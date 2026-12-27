# QA fixtures

Projects the QA cases run against. Each fixture in [../FIXTURES.md](../FIXTURES.md) maps to a solution here.

| Solution | Fixtures |
|---|---|
| `QaConsole.slnx` | FX-CONSOLE (QaConsole, QaHelper) |
| `QaFull.slnx` | FX-FULL, FX-TESTS, FX-WINFORMS, FX-WPF, FX-WEB, FX-BLAZOR, FX-VB, FX-FS (all .NET projects) |
| `QaTp.slnx` | FX-TP (QaTp, QaVb) |
| `QaNative.slnx` | FX-CPP (QaCpp, built with MSBuild) |
| `QA Проект 漢字/QaPaths.slnx` | FX-PATHS |
| made by the suite | FX-MULTI (copies of QaConsole in the run folder) |

Markers in the source tell the suite the lines and columns cases use:
- `// QA:name` at the end of a line sets `${fx.name}` to that line.
- `/*QA:lineName,columnName*/` placed directly before a token sets `${fx.lineName}` to its line and `${fx.columnName}` to its column (both 1-based).

Data files (`QaConsole/Data/*.txt`) are written byte-exactly by the suite. Don't edit them in an editor, which could change line endings or the BOM.

Programs write what they did to an oracle file (`oracle-*.jsonl`) in their project folder, and the gated ones read commands from a gate file there (`gate-*.txt`). Cases check results against these files, never against the tool's own output.
