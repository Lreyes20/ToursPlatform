using Microsoft.EntityFrameworkCore;
using ToursPlatform.Models;

namespace ToursPlatform.Services;

public sealed record SalidaDisponibilidad(string Hora, string HoraFin, int Cupos, int GuiasLibres, string? Motivo);

/// <summary>
/// Motor de disponibilidad en tiempo real: consulta la base de datos verificando
/// (1) cupos restantes del tour en esa fecha y hora, y
/// (2) guías disponibles en la agencia considerando traslapes de horario según la duración de cada tour.
/// </summary>
public sealed class DisponibilidadService(AppDbContext db)
{
    public static List<TimeOnly> ParsearHorarios(Tour tour)
    {
        var list = new List<TimeOnly>();
        var raw = tour.HorariosSalida?.Trim();
        if (!string.IsNullOrWhiteSpace(raw) && !raw.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (TimeOnly.TryParse(part, out var t)) list.Add(t);
            }
            if (list.Count > 0) return list.Distinct().OrderBy(t => t).ToList();
        }

        // Modo automático: genera bloques desde HoraApertura hasta HoraCierre según DuracionMinutos
        if (!TimeOnly.TryParse(tour.HoraApertura, out var apertura)) apertura = new TimeOnly(7, 0);
        if (!TimeOnly.TryParse(tour.HoraCierre, out var cierre)) cierre = new TimeOnly(17, 0);
        var paso = Math.Max(15, tour.DuracionMinutos);
        var iniMin = apertura.Hour * 60 + apertura.Minute;
        var finMin = cierre.Hour * 60 + cierre.Minute;
        if (finMin <= iniMin) finMin = Math.Min(23 * 60 + 59, iniMin + paso);

        for (var m = iniMin; m + paso <= finMin && list.Count < 24; m += paso)
        {
            list.Add(TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(m)));
        }

        return list.Count > 0 ? list : [apertura];
    }

    public async Task<SalidaDisponibilidad> VerificarSalidaAsync(Tour tour, DateOnly fecha, string horaStr, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        if (!TimeOnly.TryParse(horaStr, out var horaInicio))
            return new SalidaDisponibilidad(horaStr, horaStr, 0, 0, "Horario inválido");

        var horaNorm = horaInicio.ToString("HH:mm");
        var horariosValidos = ParsearHorarios(tour);
        if (!horariosValidos.Contains(horaInicio))
            return new SalidaDisponibilidad(horaNorm, horaNorm, 0, 0, "Ese horario no está habilitado para este tour.");

        var inicioMin = horaInicio.Hour * 60 + horaInicio.Minute;
        var finMin = inicioMin + Math.Max(15, tour.DuracionMinutos);
        var horaFin = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(finMin % (24 * 60))).ToString("HH:mm");

        if (fecha < hoy)
            return new SalidaDisponibilidad(horaNorm, horaFin, 0, 0, "Fecha pasada");

        var cfg = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        var guiasTotales = Math.Max(1, cfg.GuiasDisponibles);

        // Trae TODAS las reservas activas de ESE día en TODOS los tours para calcular traslapes de guías
        var reservasDia = await db.Reservas.AsNoTracking()
            .Where(r => r.FechaTour == fecha && r.Estado != EstadoReserva.Cancelada)
            .Select(r => new
            {
                r.TourId,
                r.HoraSalida,
                Personas = r.Adultos + r.Ninos,
                Duracion = r.Tour!.DuracionMinutos,
                GuiasReq = r.Tour.GuiasRequeridos
            })
            .ToListAsync(ct);

        return CalcularSlot(tour, horaNorm, inicioMin, finMin, horaFin, guiasTotales,
            reservasDia.Select(r => (r.TourId, r.HoraSalida, r.Personas, r.Duracion, r.GuiasReq)).ToList());
    }

    public async Task<List<object>> ObtenerCalendarioMesAsync(Tour tour, int anio, int mes, CancellationToken ct = default)
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var inicio = new DateOnly(anio, mes, 1);
        var fin = inicio.AddMonths(1).AddDays(-1);
        var cfg = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();
        var guiasTotales = Math.Max(1, cfg.GuiasDisponibles);
        var horarios = ParsearHorarios(tour);

        var reservasMes = await db.Reservas.AsNoTracking()
            .Where(r => r.FechaTour >= inicio && r.FechaTour <= fin && r.Estado != EstadoReserva.Cancelada)
            .Select(r => new
            {
                r.FechaTour,
                r.TourId,
                r.HoraSalida,
                Personas = r.Adultos + r.Ninos,
                Duracion = r.Tour!.DuracionMinutos,
                GuiasReq = r.Tour.GuiasRequeridos
            })
            .ToListAsync(ct);

        var porDia = reservasMes.GroupBy(r => r.FechaTour)
            .ToDictionary(g => g.Key, g => g.Select(x => (x.TourId, x.HoraSalida, x.Personas, x.Duracion, x.GuiasReq)).ToList());

        var dias = new List<object>();
        for (var d = inicio; d <= fin; d = d.AddDays(1))
        {
            var esPasado = d < hoy;
            var resDia = porDia.GetValueOrDefault(d, []);
            var salidas = horarios.Select(h =>
            {
                var hStr = h.ToString("HH:mm");
                var iniMin = h.Hour * 60 + h.Minute;
                var finMin = iniMin + Math.Max(15, tour.DuracionMinutos);
                var hFin = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(finMin % (24 * 60))).ToString("HH:mm");
                if (esPasado) return new SalidaDisponibilidad(hStr, hFin, 0, 0, "Fecha pasada");
                return CalcularSlot(tour, hStr, iniMin, finMin, hFin, guiasTotales, resDia);
            }).ToList();

            dias.Add(new
            {
                fecha = d.ToString("yyyy-MM-dd"),
                dia = d.Day,
                disponible = !esPasado && salidas.Any(s => s.Cupos > 0),
                cuposTotales = salidas.Sum(s => s.Cupos),
                salidas = salidas.Select(s => new { hora = s.Hora, horaFin = s.HoraFin, cupos = s.Cupos, guiasLibres = s.GuiasLibres, motivo = s.Motivo })
            });
        }
        return dias;
    }

    private static SalidaDisponibilidad CalcularSlot(
        Tour tour, string horaStr, int inicioMin, int finMin, string horaFin, int guiasTotales,
        List<(int TourId, string HoraSalida, int Personas, int Duracion, int GuiasReq)> reservasDia)
    {
        // 1. Cupos ya ocupados en ESTE mismo tour y horario
        var personasMismoTour = reservasDia
            .Where(r => r.TourId == tour.Id && r.HoraSalida == horaStr)
            .Sum(r => r.Personas);

        var cuposRestantes = Math.Max(0, tour.Capacidad - personasMismoTour);
        if (cuposRestantes == 0)
            return new SalidaDisponibilidad(horaStr, horaFin, 0, 0, "Sin cupos disponibles");

        // 2. Guías ocupados en CUALQUIER tour cuya ventana [rInicio, rFin] se traslape con [inicioMin, finMin]
        var salidasActivasTraslapadas = reservasDia
            .GroupBy(r => (r.TourId, r.HoraSalida, r.Duracion, r.GuiasReq))
            .Where(g =>
            {
                if (!TimeOnly.TryParse(g.Key.HoraSalida, out var rh)) return false;
                var rIni = rh.Hour * 60 + rh.Minute;
                var rFin = rIni + Math.Max(15, g.Key.Duracion);
                return rIni < finMin && inicioMin < rFin; // Hay traslape de horario
            })
            .ToList();

        var guiasOcupados = salidasActivasTraslapadas.Sum(g => Math.Max(1, g.Key.GuiasReq));
        var estaSalidaYaTieneGuia = salidasActivasTraslapadas.Any(g => g.Key.TourId == tour.Id && g.Key.HoraSalida == horaStr);
        var guiasLibres = Math.Max(0, guiasTotales - guiasOcupados);

        // Si esta salida aún no tenía guía asignado, requiere guías libres suficientes
        if (!estaSalidaYaTieneGuia && guiasLibres < Math.Max(1, tour.GuiasRequeridos))
            return new SalidaDisponibilidad(horaStr, horaFin, 0, 0, "Sin guías disponibles en este horario");

        return new SalidaDisponibilidad(horaStr, horaFin, cuposRestantes, guiasLibres, null);
    }
}
