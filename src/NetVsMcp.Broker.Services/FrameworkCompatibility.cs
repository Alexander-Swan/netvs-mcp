#if NET472
using System.Diagnostics;

namespace System;

internal static class FrameworkCompatibility
{
    public static bool Contains(this string value, string text, StringComparison comparison) => value.IndexOf(text, comparison) >= 0;
    public static bool EndsWith(this string value, char suffix) => value.Length > 0 && value[value.Length - 1] == suffix;
    public static bool StartsWith(this string value, char prefix) => value.Length > 0 && value[0] == prefix;
    public static void Deconstruct<TKey, TValue>(this Collections.Generic.KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
    { key = pair.Key; value = pair.Value; }
    public static TValue? GetValueOrDefault<TKey, TValue>(this Collections.Generic.IReadOnlyDictionary<TKey, TValue> values, TKey key) => values.TryGetValue(key, out var value) ? value : default;
    public static string Replace(this string value, string oldValue, string newValue, StringComparison comparison)
    {
        if (string.IsNullOrEmpty(oldValue)) throw new ArgumentException(nameof(oldValue));
        var result = new Text.StringBuilder();
        var start = 0;
        int index;
        while ((index = value.IndexOf(oldValue, start, comparison)) >= 0)
        { result.Append(value, start, index - start).Append(newValue); start = index + oldValue.Length; }
        return result.Append(value, start, value.Length - start).ToString();
    }
    public static string[] Split(this string value, char separator, StringSplitOptions options) => value.Split(new[] { separator }, options);
    public static bool Remove<TKey, TValue>(this Collections.Generic.Dictionary<TKey, TValue> values, TKey key, out TValue value)
    {
        if (!values.TryGetValue(key, out value)) return false;
        return values.Remove(key);
    }

    public static Threading.Tasks.Task CancelAsync(this Threading.CancellationTokenSource source)
    { source.Cancel(); return Threading.Tasks.Task.CompletedTask; }

    public static async Threading.Tasks.Task WaitAsync(this Threading.Tasks.Task task, Threading.CancellationToken token)
    {
        var canceled = new Threading.Tasks.TaskCompletionSource<bool>(Threading.Tasks.TaskCreationOptions.RunContinuationsAsynchronously);
        using (token.Register(() => canceled.TrySetCanceled(token)))
            await await Threading.Tasks.Task.WhenAny(task, canceled.Task).ConfigureAwait(false);
    }

    public static async Threading.Tasks.Task<T> WaitAsync<T>(this Threading.Tasks.Task<T> task, Threading.CancellationToken token)
    { await ((Threading.Tasks.Task)task).WaitAsync(token).ConfigureAwait(false); return await task.ConfigureAwait(false); }

    public static async Threading.Tasks.Task<T> WaitAsync<T>(this Threading.Tasks.Task<T> task, TimeSpan timeout, Threading.CancellationToken token)
    {
        using var deadline = Threading.CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(timeout);
        try { return await task.WaitAsync(deadline.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new TimeoutException(); }
    }

    public static async Threading.Tasks.Task WaitForExitAsync(this Process process, Threading.CancellationToken token)
    {
        while (!process.HasExited) await Threading.Tasks.Task.Delay(50, token).ConfigureAwait(false);
    }

    public static Threading.Tasks.Task<string> ReadToEndAsync(this IO.StreamReader reader, Threading.CancellationToken token) => reader.ReadToEndAsync().WaitAsync(token);
}
#endif
