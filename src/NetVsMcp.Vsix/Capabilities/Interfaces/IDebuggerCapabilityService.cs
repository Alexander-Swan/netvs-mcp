using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;
using NetVsMcp.Contracts.Debugging;

namespace NetVsMcp.Vsix.Capabilities.Interfaces;

internal interface IDebuggerCapabilityService
{
    Task<NetVsMcp.Contracts.Debugging.BreakpointGroupOperationResult> MutateBreakpointGroupAsync(NetVsMcp.Contracts.Debugging.BreakpointGroupMutationRequest request, CancellationToken cancellationToken);
    Task<NetVsMcp.Contracts.Debugging.DebugExceptionResult> GetExceptionAsync(NetVsMcp.Contracts.Debugging.DebugExceptionRequest request, CancellationToken cancellationToken);
    Task<NetVsMcp.Contracts.Debugging.DebugRunToResult> RunToAsync(NetVsMcp.Contracts.Debugging.DebugRunToRequest request, CancellationToken cancellationToken);
    Task<NetVsMcp.Contracts.Debugging.DebugSourceEvidenceResult> GetSourceEvidenceAsync(NetVsMcp.Contracts.Debugging.DebugSourceEvidenceRequest request, CancellationToken cancellationToken);
    Task<NetVsMcp.Contracts.Debugging.BreakpointDiagnosticsResult> GetBreakpointDiagnosticsAsync(NetVsMcp.Contracts.Debugging.BreakpointDiagnosticsRequest request, CancellationToken cancellationToken);
    Task<DebuggerStateInfo> StartAsync(CancellationToken cancellationToken);
    Task<DebuggerStateInfo> StartWithoutDebuggingAsync(CancellationToken cancellationToken);
    Task<DebuggerStateInfo> RestartAsync(CancellationToken cancellationToken);
    Task<DebuggerStateInfo> StopAsync(CancellationToken cancellationToken);
    Task<DebuggerStateInfo> ContinueAsync(CancellationToken cancellationToken);
    Task<DebuggerStateInfo> BreakAsync(CancellationToken cancellationToken);
    Task<DebuggerStateInfo> StepAsync(DebugStepKind stepKind, CancellationToken cancellationToken);
    Task<DebuggerStateInfo> GetStatusAsync(CancellationToken cancellationToken);
    Task<HotReloadApplyResult> ApplyHotReloadAsync(CancellationToken cancellationToken);
    Task<BreakpointInfo> SetBreakpointAsync(BreakpointSetRequest request, CancellationToken cancellationToken);
    Task<TracepointRemoveResult> RemoveTracepointsAsync(TracepointRemoveRequest request, CancellationToken cancellationToken);

    Task<TracepointResultsClearResult> ClearTracepointResultsAsync(TracepointResultsClearRequest request, CancellationToken cancellationToken);

    Task<TracepointResultsResult> GetTracepointResultsAsync(TracepointResultsRequest request, CancellationToken cancellationToken);

    Task<BreakpointListResult> ListBreakpointsAsync(CancellationToken cancellationToken);
    Task<BreakpointRemoveResult> RemoveBreakpointAsync(BreakpointRemoveRequest request, CancellationToken cancellationToken);
    Task<BreakpointEnableResult> SetBreakpointEnabledAsync(BreakpointEnableRequest request, CancellationToken cancellationToken);
    Task<CallStackResult> GetCallStackAsync(CallStackRequest request, CancellationToken cancellationToken);
    Task<DebugSelectFrameResult> SelectFrameAsync(DebugSelectFrameRequest request, CancellationToken cancellationToken);
    Task<DebugFrameInspectionResult> InspectFrameAsync(NetVsMcp.Contracts.Debugging.DebugFrameInspectionRequest request, CancellationToken cancellationToken);
    Task<LocalsResult> GetLocalsAsync(CancellationToken cancellationToken);
    Task<EvaluateExpressionResult> EvaluateAsync(EvaluateExpressionRequest request, CancellationToken cancellationToken);
    Task<DebugSetVariableResult> SetVariableAsync(DebugSetVariableRequest request, CancellationToken cancellationToken);
    Task<WatchOperationResult> AddWatchAsync(WatchAddRequest request, CancellationToken cancellationToken);
    Task<WatchOperationResult> RemoveWatchAsync(WatchRemoveRequest request, CancellationToken cancellationToken);
    Task<WatchListResult> ListWatchesAsync(WatchListRequest request, CancellationToken cancellationToken);
    Task<DebugThreadListResult> GetThreadsAsync(CancellationToken cancellationToken);
    Task<NetVsMcp.Contracts.Debugging.ModuleListResult> ListModulesAsync(NetVsMcp.Contracts.Debugging.ModuleListRequest request, CancellationToken cancellationToken);
    Task<DebuggedProcessListResult> ListDebuggedProcessesAsync(CancellationToken cancellationToken);
    Task<LocalProcessListResult> ListLocalProcessesAsync(CancellationToken cancellationToken);
    Task<DebugAttachResult> AttachAsync(DebugAttachRequest request, CancellationToken cancellationToken);
    Task<ProcessDetachResult> DetachAsync(ProcessDetachRequest request, CancellationToken cancellationToken);
    Task<ProcessTerminateResult> TerminateAsync(ProcessTerminateRequest request, CancellationToken cancellationToken);
    Task<ThreadSwitchResult> SwitchThreadAsync(ThreadSwitchRequest request, CancellationToken cancellationToken);
    Task<ThreadSetFrozenResult> SetThreadFrozenAsync(ThreadSetFrozenRequest request, CancellationToken cancellationToken);
    Task<ThreadCallStackResult> GetThreadCallStackAsync(ThreadCallStackRequest request, CancellationToken cancellationToken);
    Task<ImmediateExecuteResult> ExecuteImmediateAsync(ImmediateExecuteRequest request, CancellationToken cancellationToken);
    Task<ExceptionSettingsResult> GetExceptionSettingsAsync(ExceptionSettingsRequest request, CancellationToken cancellationToken);
    Task<ExceptionSettingsResult> SetExceptionSettingsAsync(ExceptionSettingsRequest request, CancellationToken cancellationToken);
    Task<ParallelStacksResult> GetParallelStacksAsync(CancellationToken cancellationToken);
    Task<ParallelWatchResult> GetParallelWatchAsync(CancellationToken cancellationToken);
}
