# Native breakpoint dependencies

`breakpoint_set(..., dependsOnBreakpointName: "<exact prerequisite name>")`
configures Visual Studio's **Only enable when the following breakpoint is hit**
relationship. Choose the name returned by `breakpoint_set` or `breakpoint_list`;
it must identify exactly one native breakpoint. The prerequisite retains its
normal stopping, conditions, and hit-count filtering. Only stopping breakpoints
can currently be prerequisites. Non-stopping tracepoint prerequisites are
rejected before creation: the tracepoint collector suppresses the native hit
notification that Visual Studio uses to activate dependents.

The VSIX probes Visual Studio's own `IBreakpoint170.PrerequisiteBreakpoint`
interface through a small reflection adapter. This is an internal, versioned COM
interface, not a supported EnvDTE API. Its metadata comes from Visual Studio's
installed `Microsoft.VisualStudio.Debugger.Interop.Internal` assembly; that
assembly is neither referenced at build time nor bundled in the VSIX. Hosts
without this interface fail before creating the dependent breakpoint.

Visual Studio owns activation, session reset, module rebinding, and prerequisite
deletion semantics. The documented native deletion behavior converts dependents
to ordinary line breakpoints when their prerequisite is deleted:
[Visual Studio dependent breakpoints](https://learn.microsoft.com/en-us/visualstudio/debugger/using-breakpoints?view=visualstudio#set-a-dependent-breakpoint).
This feature adds no Concord event consumers or tracepoint callbacks and does
not change the tracepoint component configuration.

Configuration resolves the prerequisite before creating anything, rejects
reused/ambiguous breakpoint targets and dependency cycles, and verifies the
actual prerequisite object identity after setting it. Failures remove only
breakpoints created by the current request. A failed cleanup is reported
explicitly. Source file/line matching is never used as breakpoint identity.

`dependencyEnforced: true` confirms a native relationship. Reads of tagged
dependencies consult the native relationship, so clearing the checkbox or
deleting the prerequisite overrides old metadata. This flag describes
configuration, not whether the prerequisite has already fired.

- `dependencyEnforced: false` with no `dependencyError`: Visual Studio reports no
  relationship (the checkbox was cleared or the prerequisite was deleted), and
  `dependsOnBreakpointName` is null.
- `dependencyEnforced: false` with `dependencyError`: the relationship could not be
  read, and `dependsOnBreakpointName` keeps the tagged name. The error carries the
  reason, including the underlying cause when the internal interface cannot be
  loaded (for example after a Visual Studio update), a native label that no longer
  matches the automation name, or a prerequisite later changed into a tracepoint.
  A failed `breakpoint_set` includes the same reason in its error message.

One read covers a whole request: `breakpoint_list`, `breakpoint_enable` and
`breakpoint_group_enable` connect to the internal interface once and read the
native and automation breakpoint labels once, however many dependents they return.
A connection failure is reported for every dependent without reconnecting. Older extensions
that only store metadata do not return the confirmation flag; the broker retains
a warning for those responses.

## Validation

Adapter tests cover exact/ambiguous selection, cycles, native rejection, and
identity readback. Reader tests cover one connection and one native read per
request, a kept connection failure with its cause, label mismatch, cleared
relationships and tracepoint prerequisites. Creation tests cover reuse, rollback,
cleanup failure, and preservation of caller breakpoints. Broker tests cover
confirmed, unsupported, and older-extension responses and the returned
`dependencyError`.

Live verification in a disposable Debug/experimental instance confirmed
B-before-A is skipped, B-after-A stops, restart resets the relationship, and
prerequisite deletion removes it. Native labels append
the resolved function to DTE's name; the adapter maps the complete label from
both automation fields, then retains and checks native object identity.

The live tracepoint-prerequisite test demonstrated the suppressed-notification
limitation described above. An external COM probe cannot marshal the internal
debugger interface, so these checks must run inside a deployed VSIX. Late module
binding, manual disabling, and colocated breakpoint behavior remain candidates
for broader regression coverage.

The Debug live check on December 13, 2026 used Experimental Visual Studio 18,
the loopback MCP endpoint on port 5051, and a disposable console fixture. It also
confirmed false-condition filtering, prerequisite hit-count filtering, dependent
hit counts excluding visits before activation, missing-prerequisite rejection
without creation, and explicit tracepoint-prerequisite rejection without creation.
The candidate passed 57 focused VSIX tests and 28 broker/API tests.
