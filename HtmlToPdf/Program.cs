using HtmlToPdf;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RendererOptions>(builder.Configuration.GetSection(RendererOptions.SectionName));
builder.Services.AddSingleton(serviceProvider =>
    new ResourcePolicy(serviceProvider.GetRequiredService<IOptions<RendererOptions>>().Value.ParseAllowedHosts()));
builder.Services.AddSingleton<IPdfRenderer, PdfRenderer>();

var app = builder.Build();

var options = app.Services.GetRequiredService<IOptions<RendererOptions>>().Value;

// Refuse to start rather than expose an unauthenticated headless browser. A container that will not start is a far
// better failure than one that silently accepts anonymous render requests.
if (string.IsNullOrWhiteSpace(options.ApiKey))
    throw new InvalidOperationException("Renderer__ApiKey is not configured. Refusing to start without a shared secret.");

var apiKeyBytes = Encoding.UTF8.GetBytes(options.ApiKey);

// Unauthenticated so Container Apps probes can reach it. Deliberately reports nothing about configuration.
app.MapGet("/health", () => Results.Ok("ok"));

app.MapPost("/render", async (HttpContext context, RenderRequest request, IPdfRenderer renderer, CancellationToken cancellationToken) =>
{
    if (!IsAuthorised(context))
        return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.Html))
        return Results.BadRequest("Html is required.");

    if (Encoding.UTF8.GetByteCount(request.Html) > options.MaxHtmlBytes)
        return Results.BadRequest($"Html exceeds the {options.MaxHtmlBytes} byte limit.");

    var pdf = await renderer.RenderAsync(request, cancellationToken);

    return Results.File(pdf, "application/pdf");
});

app.Run();
return;

bool IsAuthorised(HttpContext context)
{
    if (!context.Request.Headers.TryGetValue("X-Render-Key", out var supplied))
        return false;

    var suppliedBytes = Encoding.UTF8.GetBytes(supplied.ToString());

    return CryptographicOperations.FixedTimeEquals(suppliedBytes, apiKeyBytes);
}