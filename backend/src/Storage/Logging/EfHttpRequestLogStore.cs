using Backend.Data;
using Backend.HttpLogging;
using Backend.Models;

namespace Backend.Storage.Logging;

public sealed class EfHttpRequestLogStore(ApplicationDbContext db) : IHttpRequestLogStore
{
    public async Task WriteAsync(RequestLogEntry entry, CancellationToken cancellationToken)
    {
        db.HttpRequestLogs.Add(new HttpRequestLog
        {
            StartedAtUtc = entry.StartedAtUtc,
            Method = entry.Method,
            RouteTemplate = entry.RouteTemplate,
            StatusCode = entry.StatusCode,
            DurationMilliseconds = entry.DurationMilliseconds,
            TraceId = entry.TraceId,
            UserId = entry.UserId,
            RequestHeaders = entry.RequestHeaders,
            RequestBody = entry.RequestBody
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
