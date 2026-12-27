using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Debugger;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Vsix.Capabilities.Debugging.Inspection;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    public async Task<ModuleListResult> ListModulesAsync(ModuleListRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        if (request.ProcessId is <= 0)
            throw new ArgumentOutOfRangeException(nameof(request.ProcessId));

        var debugger = await GetDebuggerAsync();
        if (debugger.CurrentMode != EnvDTE.dbgDebugMode.dbgBreakMode)
            throw new InvalidDebuggerStateException("Pause the debugger before listing modules and symbol status.");

        return ReadModules(request, cancellationToken);
    }

    // Read debugger-owned state; never load symbols or evaluate debuggee expressions.
    private static ModuleListResult ReadModules(ModuleListRequest request, CancellationToken cancellationToken)
    {
        var processes = DkmProcess.GetProcesses();
        if (processes.Length == 0)
            return new ModuleListResult(false, "The active debugger engine does not expose Concord modules.", Array.Empty<ModuleInfo>());

        var result = new List<ModuleInfo>();
        var matchedProcess = false;
        foreach (var process in processes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (process.IsUnloaded || (request.ProcessId.HasValue && process.LivePart?.Id != request.ProcessId))
                continue;

            matchedProcess = true;
            foreach (var runtime in process.GetRuntimeInstances())
            {
                foreach (var module in runtime.GetModuleInstances())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (module.IsUnloaded || (!string.IsNullOrWhiteSpace(request.Name)
                        && module.Name.IndexOf(request.Name, StringComparison.OrdinalIgnoreCase) < 0
                        && module.FullName.IndexOf(request.Name, StringComparison.OrdinalIgnoreCase) < 0))
                        continue;

                    var symbolProbe = OptionalDebuggerProbe.Read(() => module.Module);
                    var symbols = symbolProbe.Value;
                    string? loadInformation = null, loadInformationReason = null;
                    if (request.IncludeSymbolLoadInformation)
                    {
                        var search = OptionalDebuggerProbe.Read(() => module.GetSymbolLoadInformation());
                        loadInformation = search.Value;
                        loadInformationReason = search.Reason;
                    }
                    result.Add(new ModuleInfo(process.LivePart?.Id, process.UniqueId, module.UniqueId,
                        module.Name, module.FullName, module.Version?.FileVersionString, module.BaseAddress, module.Size,
                        symbols is not null,
                        !symbolProbe.Supported ? "unknown" : symbols is not null ? "loaded" : (module.Flags & DkmModuleFlags.SymbolsUnavailable) != 0 ? "unavailable" : "notLoaded",
                        symbols?.FilePath,
                        loadInformation, symbolProbe.Reason, loadInformationReason));
                }
            }
        }

        if (!matchedProcess)
            throw new InvalidDebuggerStateException("The requested process is not available through the active Concord debugger.");

        return new ModuleListResult(true, null, result);
    }
}
