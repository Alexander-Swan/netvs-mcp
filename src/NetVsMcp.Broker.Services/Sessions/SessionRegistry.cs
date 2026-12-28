using System.IO;
using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Services;

public sealed class SessionRegistry
{
    private static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(30);
    private readonly Func<DateTimeOffset> _utcNow;
    private readonly object _gate = new();
    private readonly Dictionary<string, VsSessionInfo> _sessions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _activeDispatches = new(StringComparer.OrdinalIgnoreCase);

    public SessionRegistry(Func<DateTimeOffset>? utcNow = null)
    {
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
    }

    public event EventHandler? SessionsChanged;
    internal SessionEventStore Events { get; } = new();
    internal object RegistrationGate { get; } = new();
    public event EventHandler<SessionConnectedEventArgs>? SessionConnected;

    public IReadOnlyCollection<VsSessionInfo> ListSessions()
    {
        lock (_gate)
        {
            return _sessions.Values
                .OrderByDescending(session => session.IsActiveWindow)
                .ThenBy(session => session.SolutionName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }

    public IReadOnlyCollection<VsSessionStatus> ListSessionStatuses(DateTimeOffset? now = null)
    {
        var snapshotTime = now ?? _utcNow();

        lock (_gate)
        {
            return _sessions.Values
                .Select(session =>
                {
                    var age = snapshotTime - session.LastSeenUtc;
                    var health = IsConnected(session, snapshotTime) ? SessionHealth.Connected : SessionHealth.Stale;
                    return new VsSessionStatus(session, health, age);
                })
                .OrderByDescending(status => status.Session.IsActiveWindow)
                .ThenBy(status => status.Session.SolutionName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }

    public ToolResponse Register(VsSessionRegistration registration)
    {
        if (registration is null) throw new ArgumentNullException(nameof(registration));

        var session = new VsSessionInfo(
            registration.SessionId,
            registration.ProcessId,
            registration.VisualStudioVersion,
            registration.Edition,
            registration.SolutionName,
            SolutionPathNormalizer.Normalize(registration.SolutionPath),
            registration.ActiveDocument,
            registration.DebuggerMode,
            registration.IsActiveWindow,
            _utcNow(),
            registration.Capabilities,
            registration.VsixVersion);

        var isNewSession = false;
        lock (_gate)
        {
            isNewSession = !_sessions.ContainsKey(session.SessionId);
            _sessions[session.SessionId] = session;
        }

        OnSessionsChanged();
        if (isNewSession)
        {
            OnSessionConnected(session);
        }

        return ToolResponse.Ok($"Registered Visual Studio session '{session.SessionId}'.");
    }

    public ToolResponse Update(VsSessionUpdate update)
    {
        if (update is null) throw new ArgumentNullException(nameof(update));

        lock (_gate)
        {
            if (!_sessions.TryGetValue(update.SessionId, out var existing))
            {
                return ToolResponse.Fail($"Visual Studio session '{update.SessionId}' is not registered.");
            }

            _sessions[update.SessionId] = existing with
            {
                SolutionName = update.SolutionName,
                SolutionPath = SolutionPathNormalizer.Normalize(update.SolutionPath),
                ActiveDocument = update.ActiveDocument,
                DebuggerMode = update.DebuggerMode,
                IsActiveWindow = update.IsActiveWindow,
                LastSeenUtc = _utcNow(),
                Capabilities = update.Capabilities ?? existing.Capabilities
            };
        }

        OnSessionsChanged();
        return ToolResponse.Ok($"Updated Visual Studio session '{update.SessionId}'.");
    }

    /// <summary>
    /// Records the solution a session reported when a solution_open or solution_close call returned, so routing by
    /// solution name or path matches it at once instead of after the session's next heartbeat.
    /// </summary>
    public bool UpdateSolution(string sessionId, string? solutionName, string? solutionPath)
    {
        lock (_gate)
        {
            if (!_sessions.TryGetValue(sessionId, out var existing)) return false;
            _sessions[sessionId] = existing with
            {
                SolutionName = solutionName,
                SolutionPath = SolutionPathNormalizer.Normalize(solutionPath)
            };
        }

        OnSessionsChanged();
        return true;
    }

    public ToolResponse Heartbeat(string sessionId)
    {
        lock (_gate)
        {
            if (!_sessions.TryGetValue(sessionId, out var existing))
            {
                return ToolResponse.Fail($"Visual Studio session '{sessionId}' is not registered.");
            }

            _sessions[sessionId] = existing with { LastSeenUtc = _utcNow() };
        }

        OnSessionsChanged();
        return ToolResponse.Ok();
    }

    public ToolResponse Unregister(string sessionId)
    {
        var removed = false;

        lock (_gate)
        {
            removed = _sessions.Remove(sessionId);
            if (removed)
            {
                _activeDispatches.Remove(sessionId);
                Events.Remove(sessionId);
            }
        }

        if (removed)
        {
            OnSessionsChanged();
            return ToolResponse.Ok($"Unregistered Visual Studio session '{sessionId}'.");
        }

        return ToolResponse.Fail($"Visual Studio session '{sessionId}' is not registered.");
    }

    /// <summary>Matches one selector across IDs, exact solution names and normalized full paths.</summary>
    public RouteResult ResolveSelector(string? selector)
    {
        if (selector is null) return Resolve(null);
        var value = selector.Trim();
        var sessions = ListSessions();
        var path = value.IndexOfAny(new[] { '/', '\\' }) >= 0
            ? SolutionPathNormalizer.Normalize(value) : null;
        var matches = sessions.Where(session => value.Length > 0 &&
            (string.Equals(session.SessionId, value, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(session.SolutionName, value, StringComparison.OrdinalIgnoreCase) ||
             path is not null && string.Equals(session.SolutionPath, path, StringComparison.OrdinalIgnoreCase))).ToArray();
        return ResolveMatches(matches, RouteFailureReason.SessionNotFound,
            "No Visual Studio session matches the session selector.", sessions);
    }

    public RouteResult Resolve(RoutingTarget? target)
    {
        var sessions = ListSessions();

        if (sessions.Count == 0)
        {
            return RouteResult.Failed(
                RouteFailureReason.NoRegisteredSessions,
                "No Visual Studio sessions are currently registered.");
        }

        if (!StringGuard.IsNullOrWhiteSpace(target?.SessionId))
        {
            var bySession = sessions.SingleOrDefault(
                session => string.Equals(session.SessionId, target.SessionId, StringComparison.OrdinalIgnoreCase));

            return bySession is null
                ? RouteResult.Failed(RouteFailureReason.SessionNotFound, $"No session matched '{target.SessionId}'.", sessions)
                : RouteResult.Found(bySession);
        }

        if (target?.ProcessId is > 0)
        {
            var matches = sessions
                .Where(session => session.ProcessId == target.ProcessId)
                .ToArray();

            return ResolveMatches(
                matches,
                RouteFailureReason.ProcessIdNotFound,
                $"No session has process id '{target.ProcessId}'.",
                sessions);
        }

        if (!StringGuard.IsNullOrWhiteSpace(target?.SolutionPath))
        {
            var normalizedTargetPath = SolutionPathNormalizer.Normalize(target.SolutionPath);
            var matches = sessions
                .Where(session => string.Equals(session.SolutionPath, normalizedTargetPath, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return ResolveMatches(
                matches,
                RouteFailureReason.SolutionPathNotFound,
                $"No session has solution path '{normalizedTargetPath}'.",
                sessions);
        }

        var workspacePath = target?.WorkspacePath ?? target?.RootPath;
        if (!StringGuard.IsNullOrWhiteSpace(workspacePath))
        {
            var solutionPath = FindNearestSolutionPath(workspacePath);
            if (solutionPath is null)
            {
                return RouteResult.Failed(
                    RouteFailureReason.WorkspacePathNotFound,
                    $"No .sln or .slnx file was found at or above workspace path '{workspacePath}'.",
                    sessions);
            }

            var normalizedSolutionPath = SolutionPathNormalizer.Normalize(solutionPath);
            var matches = sessions
                .Where(session => string.Equals(session.SolutionPath, normalizedSolutionPath, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return ResolveMatches(
                matches,
                RouteFailureReason.WorkspacePathNotFound,
                $"No session matched workspace path '{workspacePath}'.",
                sessions);
        }

        if (!StringGuard.IsNullOrWhiteSpace(target?.SolutionName))
        {
            var matches = sessions
                .Where(session => string.Equals(session.SolutionName, target.SolutionName, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            return ResolveMatches(
                matches,
                RouteFailureReason.SolutionNameNotFound,
                $"No session has solution name '{target.SolutionName}'.",
                sessions);
        }

        // No routing fields were given, so we're about to auto-select. Restrict the
        // candidate pool to sessions that are actually connected (heartbeats still arriving)
        // before applying the "only active window" / "only registered session" heuristics -
        // otherwise a frozen VS instance (pipe open, heartbeats stopped, process not dead)
        // still counts toward those fallbacks and can turn a genuinely single *live* session
        // into a confusing Ambiguous error.
        var now = _utcNow();
        var healthySessions = sessions.Where(session => IsConnected(session, now)).ToArray();

        var activeSessions = healthySessions.Where(session => session.IsActiveWindow).ToArray();
        if (activeSessions.Length == 1)
        {
            return RouteResult.Found(activeSessions[0]);
        }

        if (healthySessions.Length == 1)
        {
            return RouteResult.Found(healthySessions[0]);
        }

        if (healthySessions.Length == 0)
        {
            return RouteResult.Failed(
                RouteFailureReason.NoRegisteredSessions,
                "No connected Visual Studio sessions are available (all registered sessions appear stale). Specify sessionId, solutionPath, or solutionName, or check that Visual Studio is still running.",
                sessions);
        }

        return RouteResult.Failed(
            RouteFailureReason.Ambiguous,
            "Multiple Visual Studio sessions are available. Specify sessionId, solutionPath, or solutionName.",
            sessions);
    }

    public int RemoveStaleSessions(DateTimeOffset? now = null)
    {
        var snapshotTime = now ?? _utcNow();
        var removed = 0;

        lock (_gate)
        {
            foreach (var sessionId in _sessions
                .Where(pair => snapshotTime - pair.Value.LastSeenUtc > StaleAfter)
                .Where(pair => !_activeDispatches.ContainsKey(pair.Key))
                .Select(pair => pair.Key)
                .ToArray())
            {
                if (_sessions.Remove(sessionId))
                {
                    removed++;
                }
            }
        }

        if (removed > 0)
        {
            OnSessionsChanged();
        }

        return removed;
    }

    public IDisposable BeginDispatch(string sessionId)
    {
        if (StringGuard.IsNullOrWhiteSpace(sessionId)) throw new ArgumentException("Value cannot be blank.", nameof(sessionId));

        lock (_gate)
        {
            if (_sessions.ContainsKey(sessionId))
            {
                _activeDispatches.TryGetValue(sessionId, out var count);
                _activeDispatches[sessionId] = count + 1;
            }
        }

        return new DispatchLease(this, sessionId);
    }

    private void EndDispatch(string sessionId)
    {
        lock (_gate)
        {
            if (_activeDispatches.TryGetValue(sessionId, out var count))
            {
                if (count <= 1)
                {
                    _activeDispatches.Remove(sessionId);
                }
                else
                {
                    _activeDispatches[sessionId] = count - 1;
                }
            }
        }
    }

    private bool IsConnected(VsSessionInfo session, DateTimeOffset now)
    {
        lock (_gate)
        {
            return now - session.LastSeenUtc <= StaleAfter || _activeDispatches.ContainsKey(session.SessionId);
        }
    }

    private static RouteResult ResolveMatches(
        IReadOnlyCollection<VsSessionInfo> matches,
        RouteFailureReason notFoundReason,
        string notFoundMessage,
        IReadOnlyCollection<VsSessionInfo> allSessions)
    {
        return matches.Count switch
        {
            0 => RouteResult.Failed(notFoundReason, notFoundMessage, allSessions),
            1 => RouteResult.Found(matches.Single()),
            _ => RouteResult.Failed(
                RouteFailureReason.Ambiguous,
                "Multiple Visual Studio sessions matched the target. Specify sessionId.",
                matches)
        };
    }

    private static string? FindNearestSolutionPath(string workspacePath)
    {
        var normalizedPath = SolutionPathNormalizer.Normalize(workspacePath);
        if (StringGuard.IsNullOrWhiteSpace(normalizedPath))
        {
            return null;
        }

        if (File.Exists(normalizedPath) &&
            (normalizedPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) ||
             normalizedPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase)))
        {
            return normalizedPath;
        }

        var directory = File.Exists(normalizedPath)
            ? Path.GetDirectoryName(normalizedPath)
            : normalizedPath;

        while (!StringGuard.IsNullOrWhiteSpace(directory) && Directory.Exists(directory))
        {
            var solutions = Directory
                .EnumerateFiles(directory, "*.sln*")
                .Where(path => path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) ||
                               path.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (solutions.Length == 1)
            {
                return solutions[0];
            }

            if (solutions.Length > 1)
            {
                return solutions.FirstOrDefault(path => Path.GetExtension(path).Equals(".slnx", StringComparison.OrdinalIgnoreCase))
                    ?? solutions[0];
            }

            directory = Directory.GetParent(directory)?.FullName;
        }

        return null;
    }

    private void OnSessionsChanged() => SessionsChanged?.Invoke(this, EventArgs.Empty);

    private void OnSessionConnected(VsSessionInfo session) => SessionConnected?.Invoke(this, new SessionConnectedEventArgs(session));

    private sealed class DispatchLease : IDisposable
    {
        private readonly SessionRegistry _registry;
        private readonly string _sessionId;
        private int _disposed;

        public DispatchLease(SessionRegistry registry, string sessionId)
        {
            _registry = registry;
            _sessionId = sessionId;
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                _registry.EndDispatch(_sessionId);
            }
        }
    }
}

public sealed class SessionConnectedEventArgs : EventArgs
{
    public SessionConnectedEventArgs(VsSessionInfo session)
    {
        Session = session;
    }

    public VsSessionInfo Session { get; }
}
