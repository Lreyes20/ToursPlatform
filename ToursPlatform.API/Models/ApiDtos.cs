using System.ComponentModel.DataAnnotations;

namespace ToursPlatform.Models;

// ---------------- Envoltorios estándar ----------------

public sealed class ApiResponse<T>
{
    public bool Exito { get; init; }
    public T? Datos { get; init; }
    public string? Mensaje { get; init; }

    public static ApiResponse<T> Ok(T datos, string? mensaje = null) => new() { Exito = true, Datos = datos, Mensaje = mensaje };
    public static ApiResponse<T> Fallo(string mensaje) => new() { Exito = false, Mensaje = mensaje };
}

public sealed class PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public int Pagina { get; init; }
    public int TamanoPagina { get; init; }
    public int TotalRegistros { get; init; }
    public int TotalPaginas => TamanoPagina == 0 ? 0 : (int)Math.Ceiling(TotalRegistros / (double)TamanoPagina);
}

// ---------------- Auth JWT ----------------

public sealed class LoginApiRequest
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, MinLength(8)] public string Password { get; set; } = "";
}

public sealed class TokenApiResponse
{
    public required string AccessToken { get; init; }
    public required DateTime ExpiraEnUtc { get; init; }
    public required string Email { get; init; }
    public required string NombreCompleto { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
}

// ---------------- Tours ----------------

public sealed class TourListApiDto
{
    public int Id { get; init; }
    public required string Titulo { get; init; }
    public required string Slug { get; init; }
    public required string Zona { get; init; }
    public required string Categoria { get; init; }
    public string? Resumen { get; init; }
    public int DuracionMinutos { get; init; }
    public decimal PrecioAdulto { get; init; }
    public string Moneda { get; init; } = "USD";
    public string? ImagenPrincipalUrl { get; init; }
    public bool Destacado { get; init; }
}

public sealed class ParadaApiDto
{
    public int Id { get; init; }
    public required string Nombre { get; init; }
    public required string Tipo { get; init; }
    public string? Descripcion { get; init; }
    public decimal Latitud { get; init; }
    public decimal Longitud { get; init; }
    public required string GoogleMapsUrl { get; init; }
    public required string WazeUrl { get; init; }
}

public sealed class ParadaCreateApiDto
{
    [Required, StringLength(120)] public string Nombre { get; set; } = "";
    [Required, StringLength(40)] public string Tipo { get; set; } = "Mirador";
    [StringLength(500)] public string? Descripcion { get; set; }
    [Range(-90, 90)] public decimal Latitud { get; set; }
    [Range(-180, 180)] public decimal Longitud { get; set; }
    public int Orden { get; set; }
}

public sealed record FaqApiDto(string Pregunta, string Respuesta);
public sealed record TourFotoApiDto(int Id, string Url, string TextoAlt, int Orden);
public sealed record TourFotoUrlCreateApiDto(string Url, string? TextoAlt);

public sealed class TourDetalleApiDto
{
    public int Id { get; init; }
    public required string Idioma { get; init; }
    public required string Titulo { get; init; }
    public required string Slug { get; init; }
    public required string Zona { get; init; }
    public required string Categoria { get; init; }
    public string? Etiquetas { get; init; }
    public string? Resumen { get; init; }
    public string? Descripcion { get; init; }
    public int DuracionMinutos { get; init; }
    public decimal PrecioAdulto { get; init; }
    public decimal? PrecioNino { get; init; }
    public string Moneda { get; init; } = "USD";
    public int Capacidad { get; init; }
    public string? Itinerario { get; init; }
    public string? QueLlevar { get; init; }
    public string? EstadoCaminos { get; init; }
    public string? MejoresHorasSalida { get; init; }
    public string? InfoPeajes { get; init; }
    public bool Recomienda4x4 { get; init; }
    public decimal? Latitud { get; init; }
    public decimal? Longitud { get; init; }
    public string? GoogleMapsUrl { get; init; }
    public string? WazeUrl { get; init; }
    public string? ImagenPrincipalUrl { get; init; }
    public string? YoutubeVideoId { get; init; }
    public IReadOnlyList<ParadaApiDto> Paradas { get; init; } = [];
    public IReadOnlyList<FaqApiDto> Faqs { get; init; } = [];
    public IReadOnlyList<TourFotoApiDto> Fotos { get; init; } = [];
}

// ---------------- Reservas ----------------

public sealed class ReservaCreateApiDto
{
    [Required, Range(1, int.MaxValue)] public int TourId { get; set; }
    [Required] public DateOnly FechaTour { get; set; }
    [Required, StringLength(10)] public string HoraSalida { get; set; } = "08:00";
    [Range(1, 50)] public int Adultos { get; set; } = 1;
    [Range(0, 50)] public int Ninos { get; set; }
    [Required, StringLength(120, MinimumLength = 3)] public string NombreCliente { get; set; } = "";
    [Required, EmailAddress, StringLength(200)] public string Correo { get; set; } = "";
    [Required, StringLength(25)] public string Telefono { get; set; } = "";
    [StringLength(500)] public string? Comentarios { get; set; }
}

public sealed class ReservaConfirmacionApiDto
{
    public required string CodigoReserva { get; init; }
    public required string TourTitulo { get; init; }
    public string? TourZona { get; init; }
    public string? TourImagenUrl { get; init; }
    public string? NombreCliente { get; init; }
    public string? Telefono { get; init; }
    public DateOnly FechaTour { get; init; }
    public required string HoraSalida { get; init; }
    public int Adultos { get; init; }
    public int Ninos { get; init; }
    public decimal Total { get; init; }
    public required string Moneda { get; init; }
    public EstadoReserva Estado { get; init; }
}

public sealed class CambiarEstadoApiDto
{
    [EnumDataType(typeof(EstadoReserva))] public EstadoReserva Estado { get; set; }
}

public sealed class RegistrarPagoApiDto
{
    [Required, StringLength(40)] public string MetodoPago { get; set; } = "SINPE Móvil";
    [StringLength(80)] public string? ReferenciaPago { get; set; }
}

public sealed class ReservaAdminApiDto
{
    public int Id { get; init; }
    public required string CodigoReserva { get; init; }
    public int TourId { get; init; }
    public required string TourTitulo { get; init; }
    public string? TourZona { get; init; }
    public DateOnly FechaTour { get; init; }
    public required string HoraSalida { get; init; }
    public int Adultos { get; init; }
    public int Ninos { get; init; }
    public decimal Total { get; init; }
    public required string Moneda { get; init; }
    public required string NombreCliente { get; init; }
    public required string Correo { get; init; }
    public required string Telefono { get; init; }
    public EstadoReserva Estado { get; init; }
    public EstadoPago EstadoPago { get; init; }
    public string? MetodoPago { get; init; }
    public string? ReferenciaPago { get; init; }
    public string? NumeroFactura { get; init; }
    public DateTime? FechaPago { get; init; }
    public DateTime FechaReserva { get; init; }
}

// ---------------- Rutas ----------------

public sealed class RutaApiRequest
{
    [Range(-90, 90)] public decimal OrigenLat { get; set; }
    [Range(-180, 180)] public decimal OrigenLng { get; set; }
    [Range(1, int.MaxValue)] public int TourId { get; set; }
}

// ---------------- Dashboard y Usuarios (RBAC) ----------------

public static class RolesSistema
{
    public const string Admin = "Admin";
    public const string Editor = "Editor";
    public const string Operador = "Operador";
    public const string SoloLectura = "SoloLectura";

    public const string TodosStaff = "Admin,Editor,Operador,SoloLectura";
    public const string EditoresTours = "Admin,Editor";
    public const string GestoresReservas = "Admin,Operador";

    public static readonly string[] Lista = [Admin, Editor, Operador, SoloLectura];
}

public sealed class DashboardApiDto
{
    public int TotalReservas { get; init; }
    public int Pendientes { get; init; }
    public int Confirmadas { get; init; }
    public int Canceladas { get; init; }
    public int ToursActivos { get; init; }
    public int TotalUsuarios { get; init; }
    public decimal IngresosConfirmados { get; init; }
    public string Moneda { get; init; } = "USD";
}

public sealed class MesHistorialApiDto
{
    public int Mes { get; init; }
    public required string NombreMes { get; init; }
    public int Total { get; init; }
    public int Confirmadas { get; init; }
    public int Pendientes { get; init; }
    public int Canceladas { get; init; }
    public int Personas { get; init; }
    public decimal Ingresos { get; init; }
}

public sealed class HistorialAnualApiDto
{
    public int Anio { get; init; }
    public int TotalAnio { get; init; }
    public int ConfirmadasAnio { get; init; }
    public int CanceladasAnio { get; init; }
    public decimal IngresosAnio { get; init; }
    public string Moneda { get; init; } = "USD";
    public double PromedioMensual { get; init; }
    public string MesPico { get; init; } = "—";
    public int MaxMesCantidad { get; init; }
    public IReadOnlyList<MesHistorialApiDto> Meses { get; init; } = [];
    public IReadOnlyList<ReservaAdminApiDto> Reservas { get; init; } = [];
}

public sealed class UsuarioApiDto
{
    public required string Id { get; init; }
    public required string Email { get; init; }
    public required string NombreCompleto { get; init; }
    public required string Rol { get; init; }
    public bool Activo { get; init; }
    public bool Bloqueado { get; init; }
    public DateTime CreadoEn { get; init; }
}

public sealed class UsuarioCreateApiDto
{
    [Required, EmailAddress, StringLength(200)] public string Email { get; set; } = "";
    [Required, StringLength(120, MinimumLength = 3)] public string NombreCompleto { get; set; } = "";
    [Required] public string Rol { get; set; } = RolesSistema.Operador;
    [Required, StringLength(100, MinimumLength = 10)] public string Password { get; set; } = "";
}

public sealed class UsuarioUpdateApiDto
{
    [Required, StringLength(120, MinimumLength = 3)] public string NombreCompleto { get; set; } = "";
    [Required] public string Rol { get; set; } = RolesSistema.Operador;
    public bool Activo { get; set; } = true;
}
