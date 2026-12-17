using DevMania.Application;
using DevMania.Application.Common;
using DevMania.Infrastructure;
using DevMania.Workers.Jobs;
using Quartz;

// Jobs agendados (seção 7.3), num processo separado da Api. Os agendamentos ficam nas tabelas
// QRTZ_ do mesmo MySQL e sobrevivem a um reinício.
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, isDevelopment: builder.Environment.IsDevelopment());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var gameTimeZone = TimeZoneInfo.FindSystemTimeZoneById(GameCalendar.TimeZoneId);

builder.Services.AddQuartz(quartz =>
{
    quartz.SchedulerName = "DevMania";

    quartz.UsePersistentStore(store =>
    {
        // Só texto no JobDataMap; o provedor "MySql" do Quartz usa o MySql.Data, o mesmo do EF Core.
        store.UseProperties = true;
        store.UseMySql(connectionString);
        store.UseSystemTextJsonSerializer();
    });

    quartz.AddJob<WeeklyLeagueJob>(WeeklyLeagueJob.Key, job => job
        .StoreDurably()
        .WithDescription("Fecha a semana das ligas: promoção, rebaixamento e bits zerados."));

    // Domingo à 0h em São Paulo. Uma virada perdida (Workers fora do ar) é feita pelo gatilho de início.
    quartz.AddTrigger(trigger => trigger
        .ForJob(WeeklyLeagueJob.Key)
        .WithIdentity("weekly-league-close-sunday", "leagues")
        .WithCronSchedule("0 0 0 ? * SUN", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireHandlingInstructionDoNothing()));

    quartz.AddTrigger(trigger => trigger
        .ForJob(WeeklyLeagueJob.Key)
        .WithIdentity("weekly-league-close-startup", "leagues")
        .StartNow());
});

builder.Services.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

builder.Build().Run();
