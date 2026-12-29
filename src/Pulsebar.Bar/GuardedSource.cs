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

        var limit = _source is null ? timeouts.Open : timeouts.Read;
        _pending ??= Task.Run(OpenAndRead);

        if (!HasFinished(_pending, _isLate ? TimeSpan.Zero : limit))
        {
            _isLate = true;
            events.ReportBarFailure(new TimeoutException());
            return _unavailable;
        }

        var finished = _pending;
        _pending = null;
        _isLate = false;

        return Collect(finished);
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

    private static bool HasFinished(Task task, TimeSpan limit)
    {
        return Task.WaitAny([task], limit) >= 0;
    }

    private IReadOnlyList<ComponentMeasurement> OpenAndRead()
    {
        _source ??= open();

        return _source.Read();
    }

    private IReadOnlyList<ComponentMeasurement> Collect(Task<IReadOnlyList<ComponentMeasurement>> finished)
    {
        _failedToOpenAt = _source is null ? clock.GetTimestamp() : null;

        if (finished.Exception is { } failure)
        {
            events.ReportBarFailure(failure.InnerException ?? failure);
            return _unavailable;
        }

        _unavailable = [.. finished.Result.Select(measurement => ComponentMeasurement.Active(
            measurement.Component,
            Reading.Unavailable,
            Reading.Unavailable))];

        return finished.Result;
    }
}
