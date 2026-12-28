using System;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Capabilities.Build;

internal sealed class BuildExecutionTracker
{
    // VS does not always raise a begin/done pair for a build it accepted: a build canceled while
    // packages restore, or a solution with nothing to build, can end without either event. These
    // graces bound how long an idle VS may disagree with an active ticket before the ticket is
    // completed from VS's own state instead (see Reconcile).
    internal static readonly TimeSpan StartGrace = TimeSpan.FromSeconds(3);
    internal static readonly TimeSpan DoneGrace = TimeSpan.FromSeconds(1);

    internal sealed class Ticket(string configuration, string platform, string? project, string scope, string action, DateTimeOffset started)
    {
        public string Id { get; } = Guid.NewGuid().ToString("N");
        public string Configuration { get; } = configuration;
        public string Platform { get; } = platform;
        public string? Project { get; } = project;
        public string Scope { get; } = scope;
        public string Action { get; } = action;
        public bool Begun;
        public bool CancelRequested;
        public DateTimeOffset Started { get; } = started;
        public DateTimeOffset? IdleSince;
        public DateTimeOffset? Completed;
        public int? Errors;
        public TaskCompletionSource<int> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string Outcome =>
            Completed.HasValue ? CancelRequested ? "canceled" : Errors == 0 ? "completed" : "failed"
            : Begun ? "running" : "accepted";
    }
    private readonly object gate = new();
    private Ticket? active, last;

    public Ticket Begin(string configuration, string platform, string? project, string scope, string action) =>
        Begin(configuration, platform, project, scope, action, DateTimeOffset.UtcNow);

    public Ticket Begin(string configuration, string platform, string? project, string scope, string action, DateTimeOffset now)
    {
        lock (gate)
        {
            if (active is not null) throw new InvalidOperationException("An earlier build is still active. Inspect its buildId and use build_cancel if cancellation is intended.");
            return active = new(configuration, platform, project, scope, action, now);
        }
    }

    public void ObserveBegin(string scope, string action)
    {
        lock (gate)
        {
            last = null; // An external build invalidates an earlier completed identity.
            if (active is null) return;
            if (active.Begun || active.Scope != scope || active.Action != action)
            {
                active.Completion.TrySetException(new InvalidOperationException("Another build interfered with the requested build; reconcile current state before retrying."));
                active = null;
            }
            else
            {
                active.Begun = true;
                active.IdleSince = null;
            }
        }
    }

    public void ObserveDone(string scope, string action, int errors)
    {
        lock (gate)
        {
            if (active is null || !active.Begun || active.Scope != scope || active.Action != action) return;
            CompleteActive(errors, DateTimeOffset.UtcNow);
        }
    }

    // Marks the active build as one the caller asked VS to cancel, so its end reports "canceled".
    public void RequestCancel()
    {
        lock (gate)
        {
            if (active is not null) active.CancelRequested = true;
        }
    }

    // Completes the active ticket from VS's build state when its build-done event never came.
    // A build that began is complete once VS has been idle for DoneGrace; one that never began
    // (no begin event) once VS is idle and StartGrace has passed since it was issued. force
    // completes as soon as VS is idle: a new build or a cancel while idle proves the old one ended.
    // Returns true when it completed the ticket.
    public bool Reconcile(bool buildInProgress, int lastBuildInfo, DateTimeOffset now, bool force = false)
    {
        lock (gate)
        {
            if (active is null) return false;
            if (buildInProgress)
            {
                active.IdleSince = null;
                return false;
            }
            active.IdleSince ??= now;
            if (!force)
            {
                var due = active.Begun ? active.IdleSince.Value + DoneGrace : Max(active.IdleSince.Value, active.Started + StartGrace);
                if (now < due) return false;
            }
            CompleteActive(lastBuildInfo, now);
            return true;
        }
    }

    public Ticket? Current { get { lock (gate) return active ?? last; } }

    public void Abort(Ticket ticket)
    {
        lock (gate)
        {
            if (ReferenceEquals(active, ticket)) active = null;
            ticket.Completion.TrySetCanceled();
        }
    }

    private void CompleteActive(int errors, DateTimeOffset now)
    {
        var ticket = active!;
        ticket.Errors = errors;
        ticket.Completed = now;
        last = ticket;
        active = null;
        ticket.Completion.TrySetResult(errors);
    }

    private static DateTimeOffset Max(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
}
