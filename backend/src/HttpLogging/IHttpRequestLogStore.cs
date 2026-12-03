namespace Backend.HttpLogging;

public interface IHttpRequestLogStore
{
    Task WriteAsync(RequestLogEntry entry, CancellationToken cancellationToken);
}
