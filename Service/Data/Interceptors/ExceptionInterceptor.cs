using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Service.Data.Interceptors;

public class ExceptionInterceptor : SaveChangesInterceptor
{
    private List<string> _pendingChanges = [];

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CaptureChanges(eventData);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureChanges(eventData);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        LogFailure(eventData);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        LogFailure(eventData);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void CaptureChanges(DbContextEventData eventData)
    {
        var context = eventData.Context;
        if (context == null) return;

        _pendingChanges = context.ChangeTracker.Entries()
            .Where(e => e.State is Microsoft.EntityFrameworkCore.EntityState.Added
                            or Microsoft.EntityFrameworkCore.EntityState.Modified
                            or Microsoft.EntityFrameworkCore.EntityState.Deleted)
            .Select(e => $"[{e.State}] {e.Entity.GetType().Name}#{e.Property("Id")?.CurrentValue}")
            .ToList();
    }

    private void LogFailure(DbContextErrorEventData eventData)
    {
        var ex = eventData.Exception;
        var entries = string.Join(", ", _pendingChanges);

        Debug.WriteLine($"[DB ERROR] {ex.GetType().Name}: {ex.Message}");
        if (!string.IsNullOrEmpty(entries))
            Debug.WriteLine($"[DB ERROR] Entities: {entries}");
    }
}
