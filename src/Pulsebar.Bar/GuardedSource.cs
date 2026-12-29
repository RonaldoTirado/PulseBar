using Pulsebar.Core.Measurements;
using Pulsebar.Events;

namespace Pulsebar.Bar;

internal sealed class GuardedSource(
    Func<IMeasurementSource> open,
    EventReporter events,
    SourceTimeouts timeouts,
    TimeProvider clock) : IMeasurementSource, IDisposable
{
    private IMeasurementSource? _source;
    private IReadOnlyList<ComponentMeasurement> _unavailable = [];
    private Task<IReadOnlyList<ComponentMeasurement>>? _pending;
    private bool _isLate;
    private long? _failedToOpenAt;

    public IReadOnlyList<ComponentMeasurement> Read()
    {
        if (_failedToOpenAt is long failedAt && clock.GetElapsedTime(failedAt) < timeouts.Reopen)
        {
            return _unavailable;
        }

        DiscardLateResult();
        var limit = _source is null ? timeouts.Open : timeouts.Read;
        _pending ??= Task.Run(OpenAndRead);

        if (!HasFinished(_pending, _isLate ? TimeSpan.Zero : limit))
        {
            _isLate = true;
            events.ReportBarFailure(new TimeoutException());
            return _unavailable;
        }

        return Collect();
    }

    public void Dispose()
    {
        if (_pending is not null)
        {
            return;
        }

        try
        {
            (_source as IDisposable)?.Dispose();
        }
        catch (Exception exception)
        {
            events.ReportBarFailure(exception);
        }
    }

    private void DiscardLateResult()
    {
        if (_isLate && _pending is { IsCompleted: true })
        {
            Collect();
        }
    }

    private static bool HasFinished(Task task, TimeSpan limit)
    {
        return Task.WaitAny([task], limit) >= 0;
    }

    private IReadOnlyList<ComponentMeasurement> OpenAndRead()
    {
        _source ??= open();

        return _source.Read();
    }

    private IReadOnlyList<ComponentMeasurement> Collect()
    {
        var finished = _pending!;
        _pending = null;
        _isLate = false;
        _failedToOpenAt = _source is null ? clock.GetTimestamp() : null;

        if (finished.Exception is { } failure)
        {
            events.ReportBarFailure(failure.InnerException ?? failure);
            return _unavailable;
        }

        _unavailable = [.. finished.Result.Select(measurement => measurement.WithoutValues())];

        return finished.Result;
    }
}
