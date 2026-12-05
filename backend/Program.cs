using ClassPilot.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
builder.Services.AddClassPilotInfrastructure(builder.Configuration);
builder.Services.AddClassPilotServices(builder.Configuration);
builder.Services.AddClassPilotAuthentication(builder.Configuration, builder.Environment);

var app = builder.Build();

if (await app.TryMigrateDatabaseAsync(args))
{
    return;
}

app.UseClassPilotApplication();
await app.RunAsync();

public partial class Program;
