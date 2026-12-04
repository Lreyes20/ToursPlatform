using Microsoft.EntityFrameworkCore;
using ToursPlatform.Models;

namespace ToursPlatform.Services;

/// <summary>
/// Servicio en segundo plano que envía 1 único recordatorio automático 24 horas antes del tour
/// a las reservas activas (evitando duplicados y respetando el ritmo anti-spam de EmailService).
/// </summary>
public sealed class RecordatorioReservasWorker(IServiceScopeFactory scopeFactory, ILogger<RecordatorioReservasWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcesarRecordatoriosAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error en el ciclo de recordatorios de reservas.");
            }

            await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
        }
    }

    private async Task ProcesarRecordatoriosAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var email = scope.ServiceProvider.GetRequiredService<EmailService>();

        var cfg = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct);
        if (cfg is null || !cfg.SmtpActivo) return;

        var manana = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        var pendientes = await db.Reservas.Include(r => r.Tour)
            .Where(r => r.FechaTour == manana && r.Estado != EstadoReserva.Cancelada && r.RecordatorioEnviadoEn == null)
            .Take(25) // Lotes controlados para no saturar el servidor SMTP
            .ToListAsync(ct);

        foreach (var r in pendientes)
        {
            if (r.Tour is null) continue;
            var enviado = await email.EnviarRecordatorioReservaAsync(r, r.Tour, cfg);
            if (enviado)
            {
                r.RecordatorioEnviadoEn = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);
            }
        }
    }
}
