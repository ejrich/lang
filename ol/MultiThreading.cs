using System;
using System.Collections.Concurrent;
using System.Threading;

namespace ol;

public static class ThreadPool
{
    public struct QueueItem
    {
        public Action<object> Function;
        public object Data;
    }

    public class WorkQueue
    {
        public int Completed;
        public int Count;
        public int Waiting;
        public ManualResetEventSlim WorkEvent { get; } = new(false);
        public ConcurrentQueue<QueueItem> Entries { get; } = new();
    }

    public static int RunThreadId;

    public static readonly WorkQueue ParseQueue = new();
    public static readonly WorkQueue TypeCheckQueue = new();
    public static readonly WorkQueue IRQueue = new();
    public static readonly WorkQueue CodeGenQueue = new();

    public static int Parallelism { get; private set; } = 1;

    private static readonly Semaphore Semaphore = new(0, int.MaxValue);
    private static readonly Semaphore RunMutex = new(0, 1);
    private static readonly Semaphore RunExecutingMutex = new(0, 1);

    public static void Init(bool noThreads)
    {
        if (!noThreads)
        {
            var threadCount = Math.Max(1, Environment.ProcessorCount - 2);
            Parallelism = threadCount + 1;
            for (var i = 0; i < threadCount; i++)
            {
                var workerThread = new Thread(ThreadWorker);
                workerThread.Start();
            }
        }
        else
        {
            Parallelism = 1;
        }

        var runDirectiveThread = new Thread(RunDirectiveWorker);
        runDirectiveThread.Start();
        RunThreadId = runDirectiveThread.ManagedThreadId;
    }

    private static bool _executingRun;
    private static FunctionIR _executingFunction;
    private static ScopeAst _executingScope;
    private static void RunDirectiveWorker()
    {
        while (true)
        {
            if (_executingFunction != null)
            {
                _executingRun = true;
                ProgramRunner.RunProgram(_executingFunction, _executingScope);
                _executingRun = false;
                _executingFunction = null;
                _executingScope = null;

                if (Messages.Intercepting)
                {
                    Messages.StopIntercepting();
                }
                else
                {
                    ReleaseRunExecuting();
                }
            }

            RunMutex.WaitOne();
        }
    }

    public static void ReleaseRunExecuting()
    {
        RunExecutingMutex.Release();
    }

    public static bool ExecuteRunDirective(FunctionIR function, ScopeAst scope)
    {
        if (_executingRun) return true;

        _executingFunction = function;
        _executingScope = scope;
        RunMutex.Release();
        RunExecutingMutex.WaitOne();

        return false;
    }

    private static readonly WorkQueue[] Queues = { ParseQueue, TypeCheckQueue, IRQueue, CodeGenQueue };
    private static void ThreadWorker()
    {
        while (true)
        {
            var wait = true;
            foreach (var queue in Queues)
            {
                if (!ExecuteQueuedItem(queue))
                {
                    wait = false;
                    break;
                }
            }
            if (wait)
            {
                Semaphore.WaitOne();
            }
        }
    }

    private static bool ExecuteQueuedItem(WorkQueue queue)
    {
        if (!queue.Entries.TryDequeue(out var queueItem))
        {
            return true;
        }

        queueItem.Function(queueItem.Data);
        if (Interlocked.Increment(ref queue.Completed) == Volatile.Read(ref queue.Count) && Volatile.Read(ref queue.Waiting) != 0)
        {
            queue.WorkEvent.Set();
        }
        return false;
    }

    public static void QueueWork(WorkQueue queue, Action<object> function, object data)
    {
        Interlocked.Increment(ref queue.Count);
        queue.Entries.Enqueue(new QueueItem {Function = function, Data = data});
        Semaphore.Release();
        if (Volatile.Read(ref queue.Waiting) != 0)
        {
            queue.WorkEvent.Set();
        }
    }

    public static void CompleteWork(WorkQueue queue)
    {
        lock (queue)
        {
            while (Volatile.Read(ref queue.Completed) < Volatile.Read(ref queue.Count))
            {
                if (!ExecuteQueuedItem(queue))
                {
                    continue;
                }

                queue.WorkEvent.Reset();
                Interlocked.Exchange(ref queue.Waiting, 1);

                if (Volatile.Read(ref queue.Completed) >= Volatile.Read(ref queue.Count) || !queue.Entries.IsEmpty)
                {
                    Interlocked.Exchange(ref queue.Waiting, 0);
                    continue;
                }

                queue.WorkEvent.Wait();
                Interlocked.Exchange(ref queue.Waiting, 0);
            }
        }
    }
}
