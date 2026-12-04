using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using System.Text.RegularExpressions;
using ToursPlatform.Models;

namespace ToursPlatform.Services;

/// <summary>
/// Servicio de correos transaccionales SMTP marca blanca con protección anti-bloqueo:
/// - Pacing (1.5s entre envíos) y tope horario (60/hora) para cumplir políticas anti-spam.
/// - Formato multipart/alternative (texto plano + HTML) + Reply-To real.
/// - Rechazo de dominios inválidos (.local / .test) para evitar rebotes que dañen reputación.
/// </summary>
public sealed class EmailService(IConfiguration config, ILogger<EmailService> logger)
{
    private static readonly SemaphoreSlim EnvioLock = new(1, 1);
    private static readonly ConcurrentQueue<DateTime> VentanaHora = new();
    private const int MaxCorreosPorHora = 60;

    private string PublicBaseUrl => (config["PublicWeb:BaseUrl"] ?? "http://localhost:5000").TrimEnd('/');

    public async Task EnviarConfirmacionReservaAsync(Reserva r, Tour t, ConfiguracionAgencia cfg)
    {
        var voucherUrl = $"{PublicBaseUrl}/mi-reserva/comprobante?codigo={Uri.EscapeDataString(r.CodigoReserva)}&correo={Uri.EscapeDataString(r.Correo)}";
        var gestionarUrl = $"{PublicBaseUrl}/mi-reserva?codigo={Uri.EscapeDataString(r.CodigoReserva)}&correo={Uri.EscapeDataString(r.Correo)}";

        var htmlTurista = PlantillaBase(cfg, "¡Reserva registrada!", $"""
            <p style="margin:0 0 14px;color:#334155;">Hola <strong>{Enc(r.NombreCliente)}</strong>, gracias por reservar con <strong>{Enc(cfg.NombreAgencia)}</strong>. Aquí tienes tu comprobante:</p>
            {TarjetaReserva(r, t)}
            <div style="margin:22px 0;text-align:center;">
                <a href="{voucherUrl}" style="display:inline-block;background:{cfg.ColorPrimario};color:#ffffff;text-decoration:none;font-weight:700;padding:12px 22px;border-radius:10px;margin:4px;">Ver / Imprimir Comprobante</a>
                <a href="{gestionarUrl}" style="display:inline-block;background:#f1f5f9;color:#0f172a;text-decoration:none;font-weight:600;padding:12px 18px;border-radius:10px;border:1px solid #cbd5e1;margin:4px;">Consultar o Cancelar</a>
            </div>
            <p style="margin:0;font-size:13px;color:#64748b;">Presenta tu código <strong>{Enc(r.CodigoReserva)}</strong> el día del tour. Contacto: {Enc(cfg.Telefono ?? cfg.WhatsApp ?? cfg.Correo)}.</p>
            """);

        await EnviarSeguroAsync(cfg, r.Correo, $"Comprobante de reserva {r.CodigoReserva} — {t.TituloEs}", htmlTurista);

        if (EsCorreoReal(cfg.Correo))
        {
            var htmlAgencia = PlantillaBase(cfg, "Nueva reserva recibida", $"""
                <p style="margin:0 0 14px;color:#334155;">Se ha registrado una nueva reserva en <strong>{Enc(cfg.NombreAgencia)}</strong>:</p>
                {TarjetaReserva(r, t)}
                <p style="margin:16px 0 0;font-size:14px;color:#334155;">
                    <strong>Cliente:</strong> {Enc(r.NombreCliente)}<br/>
                    <strong>Correo:</strong> {Enc(r.Correo)}<br/>
                    <strong>Teléfono / WhatsApp:</strong> {Enc(r.Telefono)}
                </p>
                <div style="margin:20px 0 0;text-align:center;">
                    <a href="{PublicBaseUrl}/Admin/Reservas?fecha={r.FechaTour:yyyy-MM-dd}" style="display:inline-block;background:#0f172a;color:#ffffff;text-decoration:none;font-weight:700;padding:11px 20px;border-radius:10px;">Abrir en Panel Admin</a>
                </div>
                """);

            await EnviarSeguroAsync(cfg, cfg.Correo, $"[Nueva Reserva] {r.CodigoReserva} · {t.TituloEs} ({r.FechaTour:yyyy-MM-dd} {r.HoraSalida})", htmlAgencia, customReplyTo: r.Correo);
        }
    }

    public async Task EnviarEstadoConfirmadaAsync(Reserva r, Tour t, ConfiguracionAgencia cfg)
    {
        var voucherUrl = $"{PublicBaseUrl}/mi-reserva/comprobante?codigo={Uri.EscapeDataString(r.CodigoReserva)}&correo={Uri.EscapeDataString(r.Correo)}";
        var html = PlantillaBase(cfg, "¡Tu reserva ha sido confirmada!", $"""
            <p style="margin:0 0 14px;color:#334155;">Hola <strong>{Enc(r.NombreCliente)}</strong>, nuestro equipo ha <strong>confirmado</strong> tu reserva:</p>
            {TarjetaReserva(r, t)}
            <div style="margin:22px 0;text-align:center;">
                <a href="{voucherUrl}" style="display:inline-block;background:{cfg.ColorPrimario};color:#ffffff;text-decoration:none;font-weight:700;padding:12px 22px;border-radius:10px;">Descargar / Imprimir Comprobante</a>
            </div>
            """);

        await EnviarSeguroAsync(cfg, r.Correo, $"Reserva CONFIRMADA {r.CodigoReserva} — {t.TituloEs}", html);
    }

    public async Task<bool> EnviarRecordatorioReservaAsync(Reserva r, Tour t, ConfiguracionAgencia cfg)
    {
        var voucherUrl = $"{PublicBaseUrl}/mi-reserva/comprobante?codigo={Uri.EscapeDataString(r.CodigoReserva)}&correo={Uri.EscapeDataString(r.Correo)}";
        var queLlevarHtml = string.IsNullOrWhiteSpace(t.QueLlevarEs)
            ? ""
            : $"<p style=\"margin:14px 0 0;font-size:13px;color:#334155;\"><strong>Qué llevar:</strong> {Enc(t.QueLlevarEs.Replace("\n", " · "))}</p>";

        var enlacesMapa = "";
        if (t.Latitud.HasValue && t.Longitud.HasValue)
        {
            var (gmaps, waze) = RouteService.EnlacesMapa(t.Latitud.Value, t.Longitud.Value);
            enlacesMapa = $"""
                <div style="margin:14px 0 0;text-align:center;">
                    <a href="{gmaps}" style="display:inline-block;background:#f1f5f9;color:#0f172a;text-decoration:none;font-weight:600;padding:8px 14px;border-radius:8px;border:1px solid #cbd5e1;margin:3px;font-size:13px;">Abrir en Google Maps</a>
                    <a href="{waze}" style="display:inline-block;background:#f1f5f9;color:#0f172a;text-decoration:none;font-weight:600;padding:8px 14px;border-radius:8px;border:1px solid #cbd5e1;margin:3px;font-size:13px;">Abrir en Waze</a>
                </div>
                """;
        }

        var html = PlantillaBase(cfg, "Recordatorio de tu tour", $"""
            <p style="margin:0 0 14px;color:#334155;">Hola <strong>{Enc(r.NombreCliente)}</strong>, te recordamos que pronto disfrutarás tu experiencia con <strong>{Enc(cfg.NombreAgencia)}</strong>. Te recomendamos llegar 15 minutos antes de la hora de salida:</p>
            {TarjetaReserva(r, t)}
            {queLlevarHtml}
            {enlacesMapa}
            <div style="margin:20px 0 0;text-align:center;">
                <a href="{voucherUrl}" style="display:inline-block;background:{cfg.ColorPrimario};color:#ffffff;text-decoration:none;font-weight:700;padding:12px 22px;border-radius:10px;">Ver mi comprobante</a>
            </div>
            """);

        return await EnviarSeguroAsync(cfg, r.Correo, $"Recordatorio: {t.TituloEs} ({r.FechaTour:yyyy-MM-dd} · {r.HoraSalida})", html);
    }

    public async Task EnviarFacturaPagoAsync(Reserva r, Tour t, ConfiguracionAgencia cfg)
    {
        var voucherUrl = $"{PublicBaseUrl}/mi-reserva/comprobante?codigo={Uri.EscapeDataString(r.CodigoReserva)}&correo={Uri.EscapeDataString(r.Correo)}";
        var numFac = r.NumeroFactura ?? $"FAC-{r.Id:D6}";
        var fechaEmision = (r.FechaPago ?? DateTime.UtcNow).ToString("yyyy-MM-dd HH:mm");
        var precioNino = t.PrecioNino ?? t.PrecioAdulto;
        var subAdultos = r.Adultos * t.PrecioAdulto;
        var subNinos = r.Ninos * precioNino;

        var detalleFactura = $"""
            <div style="background:#ecfdf5;border:1px solid #6ee7b7;border-radius:10px;padding:12px 16px;margin-bottom:16px;font-size:14px;color:#065f46;">
                <strong>FACTURA #{Enc(numFac)}</strong> · Estado: <strong>PAGADO</strong><br/>
                <span style="font-size:12px;">Emitida: {fechaEmision} UTC · Método: {Enc(r.MetodoPago ?? "Pago registrado")}{(string.IsNullOrWhiteSpace(r.ReferenciaPago) ? "" : $" · Ref: {Enc(r.ReferenciaPago)}")}</span>
            </div>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;padding:16px;font-size:14px;color:#0f172a;">
                <tr><td style="padding:4px 0;color:#64748b;">Cliente</td><td style="padding:4px 0;text-align:right;font-weight:700;">{Enc(r.NombreCliente)}</td></tr>
                <tr><td style="padding:4px 0;color:#64748b;">Código de Reserva</td><td style="padding:4px 0;text-align:right;font-weight:700;">{Enc(r.CodigoReserva)}</td></tr>
                <tr><td style="padding:4px 0;color:#64748b;">Experiencia</td><td style="padding:4px 0;text-align:right;font-weight:700;">{Enc(t.TituloEs)} ({Enc(t.Zona)})</td></tr>
                <tr><td style="padding:4px 0;color:#64748b;">Fecha y Hora</td><td style="padding:4px 0;text-align:right;">{r.FechaTour:yyyy-MM-dd} · {Enc(r.HoraSalida)}</td></tr>
                <tr><td style="padding:6px 0;border-top:1px dashed #cbd5e1;color:#334155;">Adultos ({r.Adultos} × ${t.PrecioAdulto:N2})</td><td style="padding:6px 0;border-top:1px dashed #cbd5e1;text-align:right;">${subAdultos:N2}</td></tr>
                {(r.Ninos > 0 ? $"<tr><td style=\"padding:4px 0;color:#334155;\">Niños ({r.Ninos} × ${precioNino:N2})</td><td style=\"padding:4px 0;text-align:right;\">${subNinos:N2}</td></tr>" : "")}
                <tr><td style="padding:10px 0 0;border-top:2px solid #cbd5e1;font-weight:800;font-size:16px;">TOTAL PAGADO</td><td style="padding:10px 0 0;border-top:2px solid #cbd5e1;text-align:right;font-weight:800;font-size:18px;color:{cfg.ColorPrimario};">${r.Total:N2} {Enc(r.Moneda)}</td></tr>
            </table>
            """;

        var htmlTurista = PlantillaBase(cfg, $"Factura #{numFac}", $"""
            <p style="margin:0 0 14px;color:#334155;">Hola <strong>{Enc(r.NombreCliente)}</strong>, hemos recibido tu pago correctamente. Aquí tienes el detalle de tu factura oficial:</p>
            {detalleFactura}
            <div style="margin:22px 0;text-align:center;">
                <a href="{voucherUrl}" style="display:inline-block;background:{cfg.ColorPrimario};color:#ffffff;text-decoration:none;font-weight:700;padding:12px 22px;border-radius:10px;">Ver / Imprimir Comprobante</a>
            </div>
            """);

        await EnviarSeguroAsync(cfg, r.Correo, $"Factura #{numFac} — Pago confirmado ({r.CodigoReserva})", htmlTurista);

        if (EsCorreoReal(cfg.Correo))
        {
            var htmlAgencia = PlantillaBase(cfg, $"Pago recibido — {numFac}", $"""
                <p style="margin:0 0 14px;color:#334155;">Se registró el pago de la reserva <strong>{Enc(r.CodigoReserva)}</strong> y se envió la factura al cliente.</p>
                {detalleFactura}
                """);
            await EnviarSeguroAsync(cfg, cfg.Correo, $"[Factura {numFac}] Pago recibido · {r.CodigoReserva} (${r.Total:N2} {r.Moneda})", htmlAgencia, customReplyTo: r.Correo);
        }
    }

    public async Task EnviarCancelacionReservaAsync(Reserva r, Tour t, ConfiguracionAgencia cfg, string canceladoPor)
    {
        var htmlTurista = PlantillaBase(cfg, "Reserva cancelada", $"""
            <p style="margin:0 0 14px;color:#334155;">Hola <strong>{Enc(r.NombreCliente)}</strong>, confirmamos que tu reserva <strong>{Enc(r.CodigoReserva)}</strong> fue <strong>cancelada</strong> y los cupos fueron liberados.</p>
            {TarjetaReserva(r, t)}
            <p style="margin:14px 0 0;font-size:13px;color:#64748b;">Si deseas programar una nueva fecha, puedes reservar nuevamente en nuestro sitio web.</p>
            """);

        await EnviarSeguroAsync(cfg, r.Correo, $"Cancelación de reserva {r.CodigoReserva} — {t.TituloEs}", htmlTurista);

        if (EsCorreoReal(cfg.Correo))
        {
            var htmlAgencia = PlantillaBase(cfg, "Alerta: Reserva cancelada", $"""
                <p style="margin:0 0 14px;color:#334155;">La reserva <strong>{Enc(r.CodigoReserva)}</strong> fue cancelada ({Enc(canceladoPor)}). Los <strong>{r.Adultos + r.Ninos} cupo(s)</strong> quedaron liberados automáticamente en SQL Server.</p>
                {TarjetaReserva(r, t)}
                <p style="margin:14px 0 0;font-size:14px;color:#334155;"><strong>Cliente:</strong> {Enc(r.NombreCliente)} · {Enc(r.Correo)} · {Enc(r.Telefono)}</p>
                """);

            await EnviarSeguroAsync(cfg, cfg.Correo, $"[Cancelada] {r.CodigoReserva} · {t.TituloEs} ({r.FechaTour:yyyy-MM-dd} {r.HoraSalida})", htmlAgencia, customReplyTo: r.Correo);
        }
    }

    public async Task<(bool Ok, string Mensaje)> EnviarPruebaAsync(ConfiguracionAgencia cfg, string destino)
    {
        if (!EsCorreoReal(destino))
            return (false, $"El correo de destino '{destino}' no es un dominio real (cambia .local por un correo real como tu Gmail o correo corporativo).");

        var (_, host, puerto, fromEmail, usuario, password, ssl, remitente) = ResolverSmtp(cfg, ignorarInterruptor: true);
        if (string.IsNullOrWhiteSpace(host)) return (false, "El correo de la plataforma aún no está configurado en el servidor (PlatformSmtp).");
        var esLocalSinAuth = EsHostLocal(host) && !ssl;
        if (!esLocalSinAuth && string.IsNullOrWhiteSpace(usuario)) return (false, "Falta el Usuario / Correo SMTP.");
        if (!esLocalSinAuth && string.IsNullOrWhiteSpace(password)) return (false, "Falta la Contraseña SMTP.");

        try
        {
            var html = PlantillaBase(cfg, "Prueba de correo exitosa", $"""
                <p style="margin:0 0 12px;color:#334155;">¡Excelente! Los correos automáticos de <strong>{Enc(cfg.NombreAgencia)}</strong> están funcionando correctamente.</p>
                <p style="margin:0;font-size:13px;color:#64748b;">Las respuestas de tus clientes llegarán directamente a <strong>{Enc(cfg.Correo)}</strong>. Protección anti-spam activa (máx. {MaxCorreosPorHora}/hora).</p>
                """);

            var replyTo = EsCorreoReal(cfg.Correo) ? cfg.Correo : fromEmail;
            await EnviarInternoAsync(host, puerto, fromEmail, usuario, password, ssl, remitente, replyTo, destino, $"Prueba de correo — {cfg.NombreAgencia}", html);
            var nota = cfg.SmtpActivo ? "" : " Recuerda activar 'Enviar correos automáticos' y guardar.";
            return (true, $"Correo de prueba enviado correctamente a {destino}.{nota}");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error al enviar correo de prueba SMTP");
            var ayuda = host.Contains("office365", StringComparison.OrdinalIgnoreCase)
                ? " Nota: Microsoft 365 suele bloquear 'SMTP AUTH' en cuentas universitarias/corporativas; usa Brevo, Resend o Gmail con Contraseña de aplicación."
                : host.Contains("gmail", StringComparison.OrdinalIgnoreCase)
                    ? " Nota: Gmail requiere una 'Contraseña de aplicación' de 16 caracteres (no tu contraseña normal)."
                    : "";
            return (false, $"Error SMTP: {ex.Message}.{ayuda}");
        }
    }

    private async Task<bool> EnviarSeguroAsync(ConfiguracionAgencia cfg, string destino, string asunto, string html, string? customReplyTo = null)
    {
        if (!EsCorreoReal(destino))
        {
            logger.LogWarning("Correo omitido por dominio inválido/local: {Destino}", destino);
            return false;
        }

        var (activo, host, puerto, fromEmail, usuario, password, ssl, remitente) = ResolverSmtp(cfg, ignorarInterruptor: false);
        var esLocalSinAuth = !string.IsNullOrWhiteSpace(host) && EsHostLocal(host) && !ssl;
        if (!activo || string.IsNullOrWhiteSpace(host) || (!esLocalSinAuth && (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))))
        {
            logger.LogInformation("SMTP inactivo o sin configurar. Correo omitido para {Destino}: {Asunto}", destino, asunto);
            return false;
        }

        // Protección anti-ráfaga y límite horario para evitar bloqueos por spam
        await EnvioLock.WaitAsync();
        try
        {
            var haceUnaHora = DateTime.UtcNow.AddHours(-1);
            while (VentanaHora.TryPeek(out var ts) && ts < haceUnaHora) VentanaHora.TryDequeue(out _);

            if (VentanaHora.Count >= MaxCorreosPorHora)
            {
                logger.LogWarning("Límite anti-bloqueo alcanzado ({Max}/hora). Correo pospuesto para {Destino}.", MaxCorreosPorHora, destino);
                return false;
            }

            var replyTo = EsCorreoReal(customReplyTo) ? customReplyTo : (EsCorreoReal(cfg.Correo) ? cfg.Correo : fromEmail);
            await EnviarInternoAsync(host, puerto, fromEmail, usuario, password, ssl, remitente, replyTo, destino, asunto, html);
            VentanaHora.Enqueue(DateTime.UtcNow);
            logger.LogInformation("Correo transaccional enviado a {Destino}: {Asunto}", destino, asunto);
            await Task.Delay(1500); // Pacing suave de 1.5s entre envíos
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar correo SMTP a {Destino}: {Asunto}", destino, asunto);
            return false;
        }
        finally
        {
            EnvioLock.Release();
        }
    }

    private static async Task EnviarInternoAsync(
        string host, int puerto, string fromEmail, string? usuario, string? password, bool ssl, string remitenteNombre,
        string? replyTo, string destino, string asunto, string html)
    {
        using var msg = new MailMessage
        {
            From = new MailAddress(fromEmail, remitenteNombre, Encoding.UTF8),
            Subject = asunto,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true
        };
        msg.To.Add(destino);
        if (!string.IsNullOrWhiteSpace(replyTo)) msg.ReplyToList.Add(new MailAddress(replyTo, remitenteNombre));

        // Cabeceras estándar de correo transaccional (no masivo)
        msg.Headers.Add("Auto-Submitted", "auto-generated");
        msg.Headers.Add("X-Auto-Response-Suppress", "All");

        // Multipart/alternative: texto plano + HTML (mejora reputación anti-spam en Gmail/Outlook)
        var textoPlano = Regex.Replace(html, "<[^>]+>", " ");
        textoPlano = WebUtility.HtmlDecode(Regex.Replace(textoPlano, @"\s+", " ").Trim());
        msg.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(textoPlano, Encoding.UTF8, MediaTypeNames.Text.Plain));
        msg.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html, Encoding.UTF8, MediaTypeNames.Text.Html));

        using var client = new SmtpClient(host, puerto)
        {
            EnableSsl = ssl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Timeout = 15000
        };
        if (!string.IsNullOrWhiteSpace(usuario) && !string.IsNullOrWhiteSpace(password))
            client.Credentials = new NetworkCredential(usuario, password);

        await client.SendMailAsync(msg);
    }

    private static bool EsHostLocal(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
        || host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
        || host.Equals("mailpit", StringComparison.OrdinalIgnoreCase);

    private (bool Activo, string? Host, int Puerto, string FromEmail, string? Usuario, string? Password, bool Ssl, string Remitente) ResolverSmtp(ConfiguracionAgencia cfg, bool ignorarInterruptor)
    {
        var remitente = string.IsNullOrWhiteSpace(cfg.SmtpRemitenteNombre) ? cfg.NombreAgencia : cfg.SmtpRemitenteNombre.Trim();

        // 1. Si la agencia configuró un servidor SMTP propio (avanzado)
        if ((ignorarInterruptor || cfg.SmtpActivo) && !string.IsNullOrWhiteSpace(cfg.SmtpHost))
        {
            var fromAgencia = EsCorreoReal(cfg.SmtpUsuario) ? cfg.SmtpUsuario!.Trim()
                : (EsCorreoReal(cfg.Correo) ? cfg.Correo.Trim() : "reservas@toursplatform.com");
            return (cfg.SmtpActivo, cfg.SmtpHost.Trim(), cfg.SmtpPuerto > 0 ? cfg.SmtpPuerto : 587,
                fromAgencia, cfg.SmtpUsuario?.Trim(), cfg.SmtpPassword, cfg.SmtpUsarSsl, remitente);
        }

        // 2. Modo SaaS por defecto (cero tecnicismos): usa el servidor maestro de la plataforma (PlatformSmtp)
        // El cliente solo pone su Correo de contacto en la sección 1 y recibe todas las respuestas vía Reply-To.
        var host = config["PlatformSmtp:Host"];
        var user = config["PlatformSmtp:Usuario"];
        var pass = config["PlatformSmtp:Password"];
        var port = int.TryParse(config["PlatformSmtp:Puerto"], out var p) ? p : 587;
        var ssl = !bool.TryParse(config["PlatformSmtp:UsarSsl"], out var s) || s;
        var fromMaster = config["PlatformSmtp:FromEmail"];
        if (string.IsNullOrWhiteSpace(fromMaster))
            fromMaster = EsCorreoReal(user) ? user! : "reservas@toursplatform.com";

        return (cfg.SmtpActivo && !string.IsNullOrWhiteSpace(host),
            host, port, fromMaster, user, pass, ssl, remitente);
    }

    public static bool EsCorreoReal(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo)) return false;
        var c = correo.Trim();
        var at = c.IndexOf('@');
        if (at <= 0 || at == c.Length - 1) return false;
        var dom = c[(at + 1)..];
        return dom.Contains('.') && !dom.EndsWith(".local", StringComparison.OrdinalIgnoreCase) && !dom.EndsWith(".test", StringComparison.OrdinalIgnoreCase);
    }

    private static string TarjetaReserva(Reserva r, Tour t) => $"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;padding:16px;font-size:14px;color:#0f172a;">
            <tr><td style="padding:4px 0;color:#64748b;">Código</td><td style="padding:4px 0;text-align:right;font-weight:800;font-size:16px;">{Enc(r.CodigoReserva)}</td></tr>
            <tr><td style="padding:4px 0;color:#64748b;">Tour</td><td style="padding:4px 0;text-align:right;font-weight:700;">{Enc(t.TituloEs)}</td></tr>
            <tr><td style="padding:4px 0;color:#64748b;">Destino</td><td style="padding:4px 0;text-align:right;">{Enc(t.Zona)}</td></tr>
            <tr><td style="padding:4px 0;color:#64748b;">Fecha y Hora</td><td style="padding:4px 0;text-align:right;font-weight:700;">{r.FechaTour:yyyy-MM-dd} · {Enc(r.HoraSalida)}</td></tr>
            <tr><td style="padding:4px 0;color:#64748b;">Personas</td><td style="padding:4px 0;text-align:right;">{r.Adultos} adulto(s), {r.Ninos} niño(s)</td></tr>
            <tr><td style="padding:8px 0 0;border-top:1px solid #e2e8f0;color:#64748b;font-weight:700;">Total</td><td style="padding:8px 0 0;border-top:1px solid #e2e8f0;text-align:right;font-weight:800;font-size:16px;">${r.Total:N2} {Enc(r.Moneda)}</td></tr>
        </table>
        """;

    private static string PlantillaBase(ConfiguracionAgencia cfg, string titulo, string cuerpo) => $"""
        <!DOCTYPE html>
        <html lang="es"><body style="margin:0;padding:24px;background:#f1f5f9;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:580px;margin:0 auto;background:#ffffff;border-radius:16px;overflow:hidden;box-shadow:0 10px 30px rgba(15,23,42,0.08);">
                <tr>
                    <td style="background:linear-gradient(135deg,{cfg.ColorPrimario},{cfg.ColorSecundario});padding:24px;color:#ffffff;">
                        <div style="font-size:13px;opacity:.85;text-transform:uppercase;letter-spacing:.08em;">{Enc(cfg.NombreAgencia)}</div>
                        <h1 style="margin:6px 0 0;font-size:22px;font-weight:800;">{Enc(titulo)}</h1>
                    </td>
                </tr>
                <tr><td style="padding:24px;">{cuerpo}</td></tr>
                <tr>
                    <td style="padding:14px 24px;background:#f8fafc;border-top:1px solid #e2e8f0;font-size:12px;color:#64748b;text-align:center;">
                        {Enc(cfg.NombreAgencia)} · {Enc(cfg.Direccion ?? "")} · {Enc(cfg.Correo)}
                    </td>
                </tr>
            </table>
        </body></html>
        """;

    private static string Enc(string? v) => WebUtility.HtmlEncode(v ?? "");
}
