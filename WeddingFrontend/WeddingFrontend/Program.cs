using Microsoft.EntityFrameworkCore;
using WeddingFrontend.Components;
using WeddingFrontend.Context;
using WeddingFrontend.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents();

var dbPath = builder.Environment.IsDevelopment()
    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "wedding.db")
    : "/mounts/wedding-data/wedding.db";

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddScoped<GlimboService>();

var app = builder.Build();

// Send the bare domain to the www site (301 keeps the path and query string).
// Needs twoidiotsinlove.com added as a custom domain in Azure, see notes.
app.Use(async (context, next) =>
{
    if (string.Equals(context.Request.Host.Host, "twoidiotsinlove.com", StringComparison.OrdinalIgnoreCase))
    {
        var target = $"https://www.twoidiotsinlove.com{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}";
        context.Response.Redirect(target, permanent: true);
        return;
    }
    await next();
});

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// MapStaticAssets serves wwwroot using the build-time manifest, including the
// pre-compressed (gzip/brotli) css and js. UseStaticFiles was running first and
// answering those requests uncompressed, so it has been removed.
app.UseAntiforgery();
app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(WeddingFrontend.Client._Imports).Assembly);

app.Run();
