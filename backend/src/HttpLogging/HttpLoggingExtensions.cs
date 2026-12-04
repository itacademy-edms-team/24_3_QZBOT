using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.HttpLogging;

public static class HttpLoggingExtensions
{
    public static IServiceCollection AddHttpRequestLogging<TStore>(this IServiceCollection services)
        where TStore : class, IHttpRequestLogStore
    {
        services.AddScoped<IHttpRequestLogStore, TStore>();
        services.AddSingleton<RequestLogQueue>();
        services.AddHostedService<RequestLogWriter>();
        return services;
    }

    public static IApplicationBuilder UseHttpRequestLogging(this IApplicationBuilder app) =>
        app.UseMiddleware<RequestLoggingMiddleware>();
}
