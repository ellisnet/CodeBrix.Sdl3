using System;
using System.Threading.Tasks;
using NgrokRunner.Core;

namespace NgrokRunner.Views;

/// <summary>Runs one piece of work at a time away from the window, and hands the result back when the window is drawn.</summary>
public sealed class BackgroundWork
{
    private Task<Action> _task;

    /// <summary>True while something is being done.</summary>
    public bool IsBusy => _task is not null;

    /// <summary>What is being done, in plain words.</summary>
    public string What { get; private set; } = "";

    /// <summary>What went wrong with the last piece of work, or an empty text.</summary>
    public string Problem { get; set; } = "";

    /// <summary>Begins a piece of work, unless one is still going on.</summary>
    /// <typeparam name="T">The kind of result.</typeparam>
    /// <param name="what">What is being done, in plain words.</param>
    /// <param name="work">The work; it runs on another thread.</param>
    /// <param name="done">Takes the result, on the window's thread.</param>
    public void Begin<T>(string what, Func<Task<T>> work, Action<T> done)
    {
        if (IsBusy) return;
        What = what;
        Problem = "";
        _task = Task.Run<Action>(async () =>
        {
            var result = await work().ConfigureAwait(false);
            return () => done(result);
        });
    }

    /// <summary>Hands back the result when the work has ended.</summary>
    public void Update()
    {
        if (_task is not { IsCompleted: true } task) return;
        _task = null;
        if (task.IsCompletedSuccessfully) task.Result();
        else Problem = task.Exception?.InnerException is NgrokRunnerException e ? e.Message
            : "Something unexpected went wrong: " + task.Exception?.InnerException?.Message;
    }

    /// <summary>Forgets the work; its result is not used.</summary>
    public void Forget()
    {
        _task = null;
        Problem = "";
    }
}
