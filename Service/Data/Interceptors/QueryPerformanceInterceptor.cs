using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Service.Data.Interceptors;

public class QueryPerformanceInterceptor : DbCommandInterceptor
{
    private static readonly TimeSpan SlowThreshold = TimeSpan.FromMilliseconds(500);
    private static readonly ConcurrentDictionary<Guid, Stopwatch> _timers = new();

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        _timers[eventData.CommandId] = Stopwatch.StartNew();
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        _timers[eventData.CommandId] = Stopwatch.StartNew();
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        LogIfSlow(eventData);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        LogIfSlow(eventData);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    private void LogIfSlow(CommandExecutedEventData eventData)
    {
        if (_timers.TryRemove(eventData.CommandId, out var sw))
        {
            sw.Stop();
            if (sw.Elapsed > SlowThreshold)
                Debug.WriteLine($"[SLOW QUERY] {sw.Elapsed.TotalMilliseconds:F0}ms: {eventData.Command.CommandText}");
        }
    }
}
