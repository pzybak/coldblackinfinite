namespace ColdBlack.Sim;

/// <summary>Plans routes in the background for whoever asks (the star chart), one at a time: a new ask supersedes the one in hand, which is cancelled; <see cref="Cancel"/> stops it. Nothing is planned unless asked.
/// Call <see cref="Poll"/> once a frame on the thread that reads it: a finished plan becomes <see cref="Done"/> there, so readers never see one half made. The plan itself is <see cref="RoutePlan.Plan"/>, the same however many threads it was split over.</summary>
public sealed class RoutePlanner
{
    /// <summary>The last plan finished (kept until another finishes); null before any.</summary>
    public Course? Done { get; private set; }
    /// <summary>The ask being planned now; null when idle.</summary>
    public RouteAsk? Asked { get; private set; }
    /// <summary>Stretches done and stretches in all of the plan in hand (0 of 0 while its waypoints are laid).</summary>
    public int Step => Volatile.Read(ref _step); public int Steps => Volatile.Read(ref _steps);
    /// <summary>Goes up whenever a plan is asked, finished or cancelled: a cheap way to tell that something changed.</summary>
    public int Version { get; private set; }
    /// <summary>Threads a plan is split over.</summary>
    public int Threads = RoutePlan.Threads;
    public bool Busy => Asked != null;
    CancellationTokenSource? _cts; Task<Course>? _job; int _step, _steps;

    /// <summary>Starts planning, cancelling any plan in hand; nothing happens if this very ask is already in hand or done.</summary>
    public void Ask(Galaxy g, RouteAsk a)
    {
        if (Asked?.Key == a.Key || Asked == null && Done?.Ask.Key == a.Key) return; Cancel(); Asked = a; _step = _steps = 0; var cts = _cts = new CancellationTokenSource(); int threads = Threads;
        _job = Task.Run(() => RoutePlan.Plan(g, a, cts.Token, (d, n) => { if (!cts.IsCancellationRequested) { Volatile.Write(ref _steps, n); Volatile.Write(ref _step, d); } }, threads), cts.Token); Version++;
    }
    /// <summary>Stops the plan in hand, if any. What was done stays done.</summary>
    public void Cancel() { if (_cts == null) return; _cts.Cancel(); _cts = null; _job = null; Asked = null; Version++; }
    /// <summary>Takes a finished plan, if there is one: true when <see cref="Done"/> has just changed.</summary>
    public bool Poll()
    {
        if (_job is not { IsCompleted: true } j) return false; _job = null; _cts = null; Asked = null; Version++; if (!j.IsCompletedSuccessfully) return false; Done = j.Result; return true;
    }
    /// <summary>Waits for the plan in hand and takes it (for tests): the course, or null if it was cancelled or failed, or nothing was asked.</summary>
    public Course? Wait(TimeSpan most)
    {
        var j = _job; if (j == null) return null; try { j.Wait(most); } catch (AggregateException) { } return Poll() ? Done : null;
    }
}
