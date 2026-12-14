# Diagnose A Breakpoint That Does Not Hit

Call `breakpoint_diagnostics` with an explicit route before launch, while running or paused. It never enables, binds or removes breakpoints. Follow `nextOffset`; after edits, restart at zero because the IDE collection is volatile.

`bindingState`: `notDebugging`, `disabled`, `pending`, `bound`, or `unknown`. Enabled does not mean bound. `automationType` retains DTE root type; pending parents may have bound children. Rows include available source/process bindings, total count and truncation (20 locations/root, 200/response). Unavailable COM properties stay unknown; filenames/on-disk PDBs never prove binding. Conditions, filters, hit counts or unreachable code can prevent a bound breakpoint from hitting.

`errorNotifications` contains up to 32 historical warnings/errors from this generation: timestamps, available process/engine identity, `errorType` (`warning`/`error`/`unknown`), supported `rawFlags` and up to 2,048 text characters. These are **historical notifications**, never current per-row errors or automatic name/file/line correlations. Breakpoints may since be fixed/removed. Empty notifications do not prove binding: observation may start late or the engine may omit events. Check `errorObservationAvailable`/truncation.

For pending bindings, inspect engine messages; pause and use `module_list` for process/module/symbol identity and `debug_source_evidence` for disk/editor agreement. Check project/configuration, conditions and filters before changing execution. Native engines remain unqualified.

The evidence follows the SDK distinction between [pending/bound children](https://learn.microsoft.com/en-us/dotnet/api/envdte.breakpoint.children) and [breakpoint error notifications](https://learn.microsoft.com/en-us/visualstudio/extensibility/debugger/binding-breakpoints).
