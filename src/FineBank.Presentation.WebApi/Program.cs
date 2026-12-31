using System.Text.Json.Serialization;

using FineBank.Application.Configurations;
using FineBank.Infrastructure.DAL.PostgreSql.Configurations;
using FineBank.Infrastructure.Notifications.Email.Configurations;
using FineBank.Infrastructure.OpenBanking.Plaid.Configurations;
using FineBank.Presentation.WebApi.Authentication;
using FineBank.Presentation.WebApi.BackgroundJobs;
using FineBank.Presentation.WebApi.Configurations;
using FineBank.Presentation.WebApi.Development;
using FineBank.Presentation.WebApi.Middlewares;
using FineBank.Presentation.WebApi.OpenApi;

using JasperFx;
using JasperFx.CodeGeneration.Model;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

using Wolverine;
using Wolverine.FluentValidation;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseWolverine(options =>
{
    options.Discovery.IncludeAssembly(typeof(ApplicationModule).Assembly);
    options.UseFluentValidation();

    options.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;
});

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddPostgreSqlDal(builder.Configuration);
builder.Services.AddEmail(builder.Configuration);
builder.Services.AddPlaid(builder.Configuration);
builder.Services.AddHostedService<BankUpdateScheduler>();

var dataProtection = builder.Services.AddDataProtection().SetApplicationName("FineBank");
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
    dataProtection.PersistKeysToFileSystem(
        new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, keysPath)));

builder.Services.AddSessionAuthentication();
builder.Services.AddRequestLimits();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(
    options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSwagger();

var app = builder.Build();

if (args is ["codegen", ..])
    return await app.RunJasperFxCommands(args);

var forwardedHeadersOptions = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor };
forwardedHeadersOptions.KnownIPNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeadersOptions);

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

var isSwaggerEnabled = app.Configuration.GetValue<bool>("Swagger:Enabled");
if (isSwaggerEnabled)
    app.UseSwaggerWithLogin();

app.Use((context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return next(context);
});

app.UseMiddleware<CrossSiteRequestMiddleware>();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (isSwaggerEnabled)
{
    app.MapSwaggerLogin();
    app.MapSandboxBank();
}

await app.Services.MigrateDatabaseAsync();
await app.RunAsync();
return 0;
