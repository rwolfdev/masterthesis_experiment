using DutyRoster.Application;
using DutyRoster.Infrastructure;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Web;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DutyRoster");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("The connection string 'ConnectionStrings:DutyRoster' is not configured.");
}

builder.Services.AddSingleton(SchedulingConfiguration.ReadRuleParameters(builder.Configuration));
builder.Services.AddRazorPages();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    SqliteConnectionStrings.ResolveDatabaseFile(connectionString, builder.Environment.ContentRootPath));

var app = builder.Build();

await app.Services.ApplyMigrationsAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

await app.RunAsync();
