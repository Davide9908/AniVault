using AniVault.Api.Extensions;
using AniVault.Database.Context;
using AniVault.Services;
using AniVault.Services.Extensions;
using AniVault.Services.ScheduledTasks;
using Coravel;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .SetupServices(builder.Configuration, builder.Environment)
    .SetupApiServices(builder.Configuration);

var app = builder.Build();
app.SetupApiConfiguration();

using (var scope = app.Services.CreateScope())
{
    if (args.Contains("--startSession"))
    {
        await using var tgClient = scope.ServiceProvider.GetRequiredService<TelegramClientService>();
        await tgClient.Connect();
        return;
    }
    using (var dbContext = scope.ServiceProvider.GetRequiredService<AniVaultDbContext>())
    {
        dbContext.Migrate();
    }

    scope.ServiceProvider.UseScheduler(scheduler =>
    {
        scheduler.Schedule<StartupTask>()
            .EverySecond()
            .Once()
            .PreventOverlapping(nameof(StartupTask));
    })
    .LogScheduledTaskProgress();
}

app.Run();

