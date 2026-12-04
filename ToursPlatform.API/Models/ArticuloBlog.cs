using System.ComponentModel.DataAnnotations;

namespace ToursPlatform.Models;

public sealed class ArticuloBlog
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(160)]
    public string? TituloEn { get; set; }

    [Required, StringLength(160), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    public string Slug { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Extracto { get; set; }

    [StringLength(300)]
    public string? ExtractoEn { get; set; }

    [Required]
    public string Contenido { get; set; } = string.Empty;

    public string? ContenidoEn { get; set; }

    [StringLength(100)]
    public string Autor { get; set; } = "Equipo Editorial";

    [StringLength(100)]
    public string? ZonaRelacionada { get; set; }

    public bool Publicado { get; set; } = true;
    public DateTime FechaPublicacion { get; set; } = DateTime.UtcNow;
}
