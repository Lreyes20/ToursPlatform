namespace ToursPlatform.Services;

/// <summary>Carga segura de imágenes: valida extensión, firma binaria (magic bytes), límite 5 MB y renombra con GUID.</summary>
public sealed class ImageService(IWebHostEnvironment env)
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private static readonly string[] Extensiones = [".jpg", ".jpeg", ".png", ".webp"];

    public async Task<string> GuardarWebpAsync(IFormFile archivo, string carpeta, int maxAncho = 1280, CancellationToken ct = default)
    {
        if (archivo.Length == 0 || archivo.Length > MaxBytes)
            throw new InvalidOperationException("La imagen debe pesar menos de 5 MB.");

        var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!Extensiones.Contains(ext))
            throw new InvalidOperationException("Formato no permitido. Use JPG, PNG o WebP.");

        await using var ms = new MemoryStream((int)archivo.Length);
        await archivo.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        if (!ValidarMagicBytes(bytes))
            throw new InvalidOperationException("Firma binaria de imagen inválida.");

        var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath)
            ? Path.Combine(env.ContentRootPath, "wwwroot")
            : env.WebRootPath;

        var dir = Path.Combine(webRoot, "uploads", carpeta);
        Directory.CreateDirectory(dir);
        var nombre = $"{Guid.NewGuid():N}{ext}";
        await File.WriteAllBytesAsync(Path.Combine(dir, nombre), bytes, ct);

        return $"/uploads/{carpeta}/{nombre}";
    }

    private const long MaxVideoBytes = 100 * 1024 * 1024; // 100 MB
    private static readonly string[] ExtensionesVideo = [".mp4", ".webm", ".mov"];

    /// <summary>Guarda videos MP4/WebM/MOV con validación de firma y streaming directo sin saturar RAM.</summary>
    public async Task<string> GuardarVideoAsync(IFormFile archivo, string carpeta, CancellationToken ct = default)
    {
        if (archivo.Length == 0 || archivo.Length > MaxVideoBytes)
            throw new InvalidOperationException("El video debe pesar menos de 100 MB.");

        var ext = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!ExtensionesVideo.Contains(ext))
            throw new InvalidOperationException("Formato de video no permitido. Use MP4, WebM o MOV.");

        // Valida los primeros 12 bytes (magic bytes) sin cargar todo el archivo en RAM
        var header = new byte[12];
        await using (var s = archivo.OpenReadStream())
        {
            var read = await s.ReadAsync(header.AsMemory(0, 12), ct);
            if (read < 8 || !ValidarMagicBytesVideo(header))
                throw new InvalidOperationException("El archivo no corresponde a un video MP4/WebM/MOV válido.");
        }

        var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath)
            ? Path.Combine(env.ContentRootPath, "wwwroot")
            : env.WebRootPath;

        var dir = Path.Combine(webRoot, "uploads", carpeta);
        Directory.CreateDirectory(dir);
        var nombre = $"{Guid.NewGuid():N}{ext}";
        await using var fs = File.Create(Path.Combine(dir, nombre));
        await archivo.CopyToAsync(fs, ct);

        return $"/uploads/{carpeta}/{nombre}";
    }

    private static bool ValidarMagicBytesVideo(ReadOnlySpan<byte> b)
    {
        // MP4 / MOV: bytes 4..7 == "ftyp"
        if (b[4] == 'f' && b[5] == 't' && b[6] == 'y' && b[7] == 'p') return true;
        // WebM / MKV: 1A 45 DF A3
        if (b[0] == 0x1A && b[1] == 0x45 && b[2] == 0xDF && b[3] == 0xA3) return true;
        return false;
    }

    private static bool ValidarMagicBytes(ReadOnlySpan<byte> b)
    {
        if (b.Length < 12) return false;
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return true; // JPEG
        if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return true; // PNG
        if (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return true; // WebP
        return false;
    }
}
