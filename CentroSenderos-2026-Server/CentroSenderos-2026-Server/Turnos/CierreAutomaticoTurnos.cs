using CentroSenderos_2026_BD;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CentroSenderos_2026_Server.Turnos;

internal sealed class CierreAutomaticoTurnos(
    IServiceScopeFactory scopes,
    IConfiguration configuracion,
    ILogger<CierreAutomaticoTurnos> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var configurado = configuracion["CierreAutomaticoTurnos:Desde"];
        if (string.IsNullOrWhiteSpace(configurado))
            return;

        if (!DateOnly.TryParseExact(configurado, "yyyy-MM-dd", out var fecha))
        {
            logger.LogWarning("CierreAutomaticoTurnos:Desde debe tener formato yyyy-MM-dd.");
            return;
        }

        var desde = fecha.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var horaAgenda = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "America/Argentina/Cordoba");
                var limite = DateTime.SpecifyKind(horaAgenda.AddHours(-24), DateTimeKind.Utc);
                if (db.Database.IsNpgsql() && limite >= desde)
                {
                    var cantidad = await db.Database.SqlQuery<int>(
                        $"""SELECT senderos_cerrar_turnos({desde}, {limite}) AS "Value" """).SingleAsync(cancellationToken);
                    if (cantidad > 0)
                        logger.LogInformation("Se completaron automáticamente {Cantidad} turnos.", cantidad);
                }
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedFunction)
            {
                logger.LogWarning("Aplicá la migración CierreAutomaticoAislado para habilitar el cierre.");
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(ex, "No se pudo ejecutar el cierre automático de turnos.");
            }
        }
        while (await timer.WaitForNextTickAsync(cancellationToken));
    }
}
