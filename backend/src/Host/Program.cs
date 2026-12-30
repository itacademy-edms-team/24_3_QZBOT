using Backend.Data;
using Backend.Application.Analysis;
using Backend.Storage.Analysis;
using Backend.Services;
using Backend.HttpLogging;
using Backend.Storage.Logging;
using Backend.Models;
using Backend.Application.Cases;
using Backend.Storage.Cases;
using Backend.Storage;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Documents;
using Backend.Application.Statuses;
using Backend.Storage.Documents;
using Backend.Storage.Statuses;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Set ConnectionStrings__DefaultConnection before starting the API.");

// The MVC antiforgery filter requires the ViewFeatures services registered here.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddOpenApi();
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<ICourtCaseRepository, EfCourtCaseRepository>();
builder.Services.AddScoped<ICourtCaseStatusStore, EfCourtCaseStatusStore>();
builder.Services.AddScoped<CourtCaseStatusService>();
builder.Services.AddHttpRequestLogging<EfHttpRequestLogStore>();
builder.Services.AddSingleton<IFileStorageService, LocalFileStorageService>();
builder.Services.AddSingleton<DocumentFormatValidator>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<ArchiveUploadService>();
builder.Services.AddScoped<IDocumentStore, EfDocumentStore>();
builder.Services.AddScoped<DocumentQueryService>();
builder.Services.AddScoped<IAnalysisHistoryStore, EfAnalysisHistoryStore>();
builder.Services.AddScoped<AnalysisHistoryService>();
builder.Services.AddSingleton<CaseAnalysisProgressStore>();
builder.Services.AddHttpClient<IAiAnalysisService, AiAnalysisService>(client =>
{
    var address = new Uri(builder.Configuration["AiAnalysis:BaseUrl"] ?? "http://127.0.0.1:8001/");
    if (!address.IsLoopback || address.Scheme != "http")
        throw new InvalidOperationException("AI service must use local HTTP.");
    client.BaseAddress = address;
    client.Timeout = TimeSpan.FromMinutes(6);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false,
    UseProxy = false
});
var checkCertificateRevocation = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetValue("Smtp:CheckCertificateRevocation", true)
    : true;

builder.Services.AddScoped<PasswordResetEmailService>(services =>
    new PasswordResetEmailService(
        services.GetRequiredService<IConfiguration>(),
        checkCertificateRevocation));
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Justice.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "Justice.XSRF";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseRouting();
app.UseHttpRequestLogging();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
