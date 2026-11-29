using TreeView.Database;
using TreeView.Domain;
using TreeView.UI.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var sqliteConnectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                             throw new InvalidOperationException("Default connection string not found");

builder.Services.AddTransient<IDatabaseService, SqliteDatabaseService>(services =>
    new SqliteDatabaseService(sqliteConnectionString));

var app = builder.Build();

using var scope = app.Services.CreateScope();
var dbService = scope.ServiceProvider.GetRequiredService<IDatabaseService>();
await dbService.EnsureInitializedAsync(CancellationToken.None);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();