using DevMania.Application;
using DevMania.Application.Common;
using DevMania.Infrastructure;
using DevMania.Workers.Jobs;
using Quartz;

// Jobs agendados, num processo separado da Api. Os agendamentos ficam nas tabelas
// QRTZ_ do mesmo MySQL e sobrevivem a um reinício.
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, isDevelopment: builder.Environment.IsDevelopment());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var gameTimeZone = TimeZoneInfo.FindSystemTimeZoneById(GameCalendar.TimeZoneId);

// Quartz 4: hosting, DI e o serializador System.Text.Json (padrão) vêm todos no pacote Quartz.
builder.AddQuartz(quartz =>
{
    quartz.ConfigureScheduler(scheduler => scheduler.InstanceName = "DevMania");

    quartz.UsePersistentStore(store =>
    {
        // O provedor "MySql" do Quartz usa o MySql.Data, o mesmo do EF Core (MySql.EntityFrameworkCore).
        store.UseMySql(connectionString);

        // Só texto no JobDataMap.
        store.ConfigureStore(options => options.StoreJobDataAsStrings = true);

        // O Quartz cria as tabelas QRTZ_ que faltam na primeira subida.
        store.ProvisionSchema();
    });

    quartz.AddJob<WeeklyLeagueJob>(job => job
        .WithIdentity(WeeklyLeagueJob.Key)
        .StoreDurably()
        .WithDescription("Fecha a semana das ligas: promoção, rebaixamento e bits zerados."));

    // Domingo à 0h em São Paulo. Uma virada perdida (Workers fora do ar) é feita pelo gatilho de início.
    quartz.AddTrigger(trigger => trigger
        .ForJob(WeeklyLeagueJob.Key)
        .WithIdentity("weekly-league-close-sunday", "leagues")
        .WithCronSchedule("0 0 0 ? * SUN", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));

    quartz.AddTrigger(trigger => trigger
        .ForJob(WeeklyLeagueJob.Key)
        .WithIdentity("weekly-league-close-startup", "leagues")
        .StartNow());

    // Fix: estoque de variantes prontas, ao iniciar e a cada hora.
    quartz.AddJob<FixVariantJob>(job => job
        .WithIdentity(FixVariantJob.Key)
        .StoreDurably()
        .WithDescription("Gera variantes do Fix até cada projeto ter 3 prontas."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(FixVariantJob.Key)
        .WithIdentity("fix-variant-stock-hourly", "fix")
        .WithCronSchedule("0 0 * ? * *", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));

    quartz.AddTrigger(trigger => trigger
        .ForJob(FixVariantJob.Key)
        .WithIdentity("fix-variant-stock-startup", "fix")
        .StartNow());

    // Style: imagens de referência que faltam, ao iniciar e a cada hora.
    quartz.AddJob<StyleReferenceJob>(job => job
        .WithIdentity(StyleReferenceJob.Key)
        .StoreDurably()
        .WithDescription("Renderiza com o Playwright as telas do Style sem imagem de referência."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(StyleReferenceJob.Key)
        .WithIdentity("style-reference-hourly", "style")
        .WithCronSchedule("0 30 * ? * *", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));

    quartz.AddTrigger(trigger => trigger
        .ForJob(StyleReferenceJob.Key)
        .WithIdentity("style-reference-startup", "style")
        .StartNow());

    // Pets tristes recebem um aviso no inbox, no máximo um por dia.
    quartz.AddJob<PetCareReminderJob>(job => job
        .WithIdentity(PetCareReminderJob.Key)
        .StoreDurably()
        .WithDescription("Avisa no inbox quem tem pet com fome ou triste."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(PetCareReminderJob.Key)
        .WithIdentity("pet-care-reminder-hourly", "pets")
        .WithCronSchedule("0 15 * ? * *", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));

    quartz.AddTrigger(trigger => trigger
        .ForJob(PetCareReminderJob.Key)
        .WithIdentity("pet-care-reminder-startup", "pets")
        .StartNow());
    // Mestre: estatísticas por assunto de hora em hora, conselhos às 4h e lembretes de inatividade às 18h.
    quartz.AddJob<MentorStatsJob>(job => job
        .WithIdentity(MentorStatsJob.Key)
        .StoreDurably()
        .WithDescription("Recalcula as estatísticas por assunto de quem enviou código desde o último cálculo."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(MentorStatsJob.Key)
        .WithIdentity("mentor-stats-hourly", "mentor")
        .WithCronSchedule("0 45 * ? * *", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));

    quartz.AddTrigger(trigger => trigger
        .ForJob(MentorStatsJob.Key)
        .WithIdentity("mentor-stats-startup", "mentor")
        .StartNow());

    quartz.AddJob<MentorAdviceJob>(job => job
        .WithIdentity(MentorAdviceJob.Key)
        .StoreDurably()
        .WithDescription("Aplica as regras do mestre e grava os conselhos do dia de cada jogador."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(MentorAdviceJob.Key)
        .WithIdentity("mentor-advice-daily", "mentor")
        .WithCronSchedule("0 0 4 ? * *", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.FireAndProceed)));

    quartz.AddJob<InactivityReminderJob>(job => job
        .WithIdentity(InactivityReminderJob.Key)
        .StoreDurably()
        .WithDescription("Lembra no inbox quem está 3 dias ou mais sem praticar."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(InactivityReminderJob.Key)
        .WithIdentity("inactivity-reminder-daily", "mentor")
        .WithCronSchedule("0 0 18 ? * *", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));
    // Guildas: paga o chefe e o desafio da semana que acabou e abre o chefe novo, no domingo à 0h05 e ao iniciar.
    quartz.AddJob<WorldEventJob>(job => job
        .WithIdentity(WorldEventJob.Key)
        .StoreDurably()
        .WithDescription("Fecha o evento e o desafio do clã da semana anterior e abre o chefe da semana."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(WorldEventJob.Key)
        .WithIdentity("world-event-sunday", "guilds")
        .WithCronSchedule("0 5 0 ? * SUN", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));

    quartz.AddTrigger(trigger => trigger
        .ForJob(WorldEventJob.Key)
        .WithIdentity("world-event-startup", "guilds")
        .StartNow());

    // Torneio semanal: cria, fecha inscrições, monta a chave, aplica W.O., avança e paga, a cada 5 minutos e ao iniciar.
    quartz.AddJob<TournamentJob>(job => job
        .WithIdentity(TournamentJob.Key)
        .StoreDurably()
        .WithDescription("Avança o torneio semanal: inscrições, chave, W.O., fases e prêmios em joias."));

    quartz.AddTrigger(trigger => trigger
        .ForJob(TournamentJob.Key)
        .WithIdentity("tournament-every-5-minutes", "tournaments")
        .WithCronSchedule("0 0/5 * ? * *", cron => cron
            .InTimeZone(gameTimeZone)
            .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing)));

    quartz.AddTrigger(trigger => trigger
        .ForJob(TournamentJob.Key)
        .WithIdentity("tournament-startup", "tournaments")
        .StartNow());
});

builder.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

builder.Build().Run();
