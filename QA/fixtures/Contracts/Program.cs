using System;
using System.Runtime.CompilerServices;
using System.Threading;

internal static class Program
{
    private static volatile int workerValue = 73;
    private static readonly ManualResetEventSlim workerReady = new(false);
    private static readonly ManualResetEventSlim blockedReady = new(false);
    private static volatile bool releaseRequested = false;
    private static int HotReloadValue() => 42;

    private static void Main()
    {
        // Load a controlled assembly with no PDB to verify missing-symbol reporting.
        System.Reflection.Assembly.Load("NoSymbolsFixture");
        var worker = new Thread(Worker) { IsBackground = true, Name = "RegressionWorker" };
        worker.Start();
        workerReady.Wait();
        var blocked = new Thread(BlockedWorker) { IsBackground = true, Name = "RegressionBlockedWorker" };
        blocked.Start();
        blockedReady.Wait();
        while ((blocked.ThreadState & ThreadState.WaitSleepJoin) == 0) Thread.Yield();
        Caller();
        // Keep the owned process alive for the running-state wait timeout regression.
        while (!releaseRequested) Thread.Sleep(25);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void Caller()
    {
        int callerLocal = 42;
        int[] expansionItems = [11, 22, 33];
        Recurse(2);
        GC.KeepAlive(expansionItems);
        GC.KeepAlive(callerLocal);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void Recurse(int depth)
    {
        if (depth == 0) Leaf();
        else Recurse(depth - 1);
        GC.KeepAlive(depth);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void Leaf()
    {
        int leafLocal = 7;
        Console.WriteLine(leafLocal); // REGRESSION_BREAKPOINT
        GC.KeepAlive(leafLocal);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void Worker()
    {
        int workerLocal = 73;
        workerReady.Set();
        while (true)
        {
            workerValue = workerLocal;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static void BlockedWorker()
    {
        int blockedLocal = 41;
        blockedReady.Set();
        Thread.Sleep(Timeout.Infinite);
        GC.KeepAlive(blockedLocal);
    }
}
