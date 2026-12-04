using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ToursPlatform.Models;

public enum EstadoReserva
{
    Pendiente = 0,
    Confirmada = 1,
    Cancelada = 2
}

public enum EstadoPago
{
    Pendiente = 0,
    Pagado = 1,
    Reembolsado = 2
}

public sealed class Reserva
{
    public int Id { get; set; }

    [Required, StringLength(12)]
    public string CodigoReserva { get; set; } = string.Empty;

    public int TourId { get; set; }
    public Tour? Tour { get; set; }

    [Required, DataType(DataType.Date)]
    [Display(Name = "Fecha del Tour")]
    public DateOnly FechaTour { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required, StringLength(10)]
    [Display(Name = "Hora de Salida")]
    public string HoraSalida { get; set; } = "08:00";

    [Range(1, 50)]
    public int Adultos { get; set; } = 1;

    [Range(0, 50)]
    [Display(Name = "Niños")]
    public int Ninos { get; set; }

    [Column(TypeName = "decimal(12,2)")]
    public decimal Total { get; set; }

    [StringLength(3)]
    public string Moneda { get; set; } = "USD";

    [Required, StringLength(120, MinimumLength = 3)]
    [Display(Name = "Nombre completo")]
    public string NombreCliente { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    [Display(Name = "Correo electrónico")]
    public string Correo { get; set; } = string.Empty;

    [Required, StringLength(25)]
    [Display(Name = "Teléfono / WhatsApp")]
    public string Telefono { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Comentarios { get; set; }

    public EstadoReserva Estado { get; set; } = EstadoReserva.Pendiente;
    public DateTime FechaReserva { get; set; } = DateTime.UtcNow;

    // Control de pagos y facturación automática
    public EstadoPago EstadoPago { get; set; } = EstadoPago.Pendiente;

    [StringLength(40)]
    public string? MetodoPago { get; set; }

    [StringLength(80)]
    public string? ReferenciaPago { get; set; }

    [StringLength(30)]
    public string? NumeroFactura { get; set; }

    public DateTime? FechaPago { get; set; }
    public DateTime? RecordatorioEnviadoEn { get; set; }
}
