using System.Globalization;
using System.Net;
using System.Text;
using ToursPlatform.Web.Models;

namespace ToursPlatform.Web.Services;

/// <summary>
/// Genera reportes ejecutivos de reservas en Excel (.xls) y Word (.doc)
/// respetando 100% los colores de marca blanca (ColorPrimario, ColorSecundario, ColorAcento)
/// y los datos de identidad de la agencia configurados en el panel.
/// </summary>
public static class ReporteReservasBuilder
{
    public static byte[] GenerarExcel(ConfiguracionVm cfg, IReadOnlyList<ReservaAdminVm> reservas, string? subtitulo = null)
    {
        var prim = ColorSeguro(cfg.ColorPrimario, "#0E7C66");
        var sec = ColorSeguro(cfg.ColorSecundario, "#14453D");
        var acento = ColorSeguro(cfg.ColorAcento, "#F2A541");

        var totalReservas = reservas.Count;
        var confirmadas = reservas.Count(r => r.Estado == 1);
        var pendientes = reservas.Count(r => r.Estado == 0);
        var canceladas = reservas.Count(r => r.Estado == 2);
        var personasActivas = reservas.Where(r => r.Estado != 2).Sum(r => r.Adultos + r.Ninos);
        var totalIngresos = reservas.Where(r => r.Estado != 2).Sum(r => r.Total);
        var fechaGen = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        var sb = new StringBuilder();
        sb.AppendLine("<html xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:x=\"urn:schemas-microsoft-com:office:excel\" xmlns=\"http://www.w3.org/TR/REC-html40\">");
        sb.AppendLine("<head><meta charset=\"utf-8\" />");
        sb.AppendLine("<style>");
        sb.AppendLine("body { font-family: Calibri, Arial, sans-serif; color: #0f172a; }");
        sb.AppendLine("table { border-collapse: collapse; width: 100%; }");
        sb.AppendLine($"th.hdr {{ background-color: {sec}; color: #ffffff; font-weight: bold; padding: 8px; border: 1px solid #cbd5e1; text-align: left; font-size: 11pt; }}");
        sb.AppendLine("td.cell { padding: 7px 8px; border: 1px solid #e2e8f0; font-size: 10pt; vertical-align: middle; }");
        sb.AppendLine("tr.alt td.cell { background-color: #f8fafc; }");
        sb.AppendLine($"td.banner {{ background-color: {prim}; color: #ffffff; padding: 14px; font-size: 16pt; font-weight: bold; }}");
        sb.AppendLine($"td.subbanner {{ background-color: {sec}; color: #e2e8f0; padding: 7px 14px; font-size: 10pt; }}");
        sb.AppendLine($"td.kpi {{ background-color: #f8fafc; border: 1px solid #cbd5e1; border-top: 3px solid {acento}; padding: 8px; text-align: center; font-size: 10pt; }}");
        sb.AppendLine($"td.tot {{ background-color: {prim}; color: #ffffff; font-weight: bold; padding: 9px 8px; border: 1px solid {sec}; font-size: 11pt; }}");
        sb.AppendLine(".st-ok { background-color: #dcfce7; color: #166534; font-weight: bold; text-align: center; }");
        sb.AppendLine(".st-pen { background-color: #fef9c3; color: #854d0e; font-weight: bold; text-align: center; }");
        sb.AppendLine(".st-can { background-color: #fee2e2; color: #991b1b; font-weight: bold; text-align: center; }");
        sb.AppendLine("</style></head><body>");

        sb.AppendLine("<table>");
        sb.AppendLine($"<tr><td colspan=\"12\" class=\"banner\">{Enc(cfg.NombreAgencia)} — Reporte Oficial de Reservas</td></tr>");
        sb.AppendLine($"<tr><td colspan=\"12\" class=\"subbanner\">{Enc(subtitulo ?? "Todas las reservas")} · Generado: {fechaGen} · {Enc(cfg.Direccion)} · {Enc(cfg.Correo)}</td></tr>");
        sb.AppendLine("<tr><td colspan=\"12\" style=\"height:8px;\"></td></tr>");

        // Fila resumen KPI
        sb.AppendLine("<tr>");
        sb.AppendLine($"<td colspan=\"2\" class=\"kpi\"><b>Total Reservas</b><br/>{totalReservas}</td>");
        sb.AppendLine($"<td colspan=\"2\" class=\"kpi\"><b>Confirmadas</b><br/>{confirmadas}</td>");
        sb.AppendLine($"<td colspan=\"2\" class=\"kpi\"><b>Pendientes</b><br/>{pendientes}</td>");
        sb.AppendLine($"<td colspan=\"2\" class=\"kpi\"><b>Canceladas</b><br/>{canceladas}</td>");
        sb.AppendLine($"<td colspan=\"2\" class=\"kpi\"><b>Personas Activas</b><br/>{personasActivas}</td>");
        sb.AppendLine($"<td colspan=\"2\" class=\"kpi\"><b>Ingresos Activos</b><br/>${totalIngresos.ToString("N2", CultureInfo.InvariantCulture)} {Enc(cfg.Moneda)}</td>");
        sb.AppendLine("</tr>");
        sb.AppendLine("<tr><td colspan=\"12\" style=\"height:8px;\"></td></tr>");

        // Encabezados
        sb.AppendLine("<tr>");
        foreach (var h in new[] { "Código", "Tour", "Fecha", "Hora", "Cliente", "Correo", "Teléfono", "Adultos", "Niños", "Total", "Estado", "Pago / Factura" })
            sb.AppendLine($"<th class=\"hdr\">{h}</th>");
        sb.AppendLine("</tr>");

        int idx = 0;
        foreach (var r in reservas)
        {
            var cls = (idx++ % 2 == 1) ? " class=\"alt\"" : "";
            var (estTxt, estCls) = r.Estado == 1 ? ("Confirmada", "st-ok") : r.Estado == 2 ? ("Cancelada", "st-can") : ("Pendiente", "st-pen");
            var pagoTxt = r.EstadoPago == 1 ? $"Pagado ({r.NumeroFactura ?? "FAC"})" : "Pendiente";
            var pagoCls = r.EstadoPago == 1 ? "st-ok" : "";

            sb.AppendLine($"<tr{cls}>");
            sb.AppendLine($"<td class=\"cell\"><b>{Enc(r.CodigoReserva)}</b></td>");
            sb.AppendLine($"<td class=\"cell\">{Enc(r.TourTitulo)}</td>");
            sb.AppendLine($"<td class=\"cell\" style=\"mso-number-format:'yyyy-mm-dd';\">{r.FechaTour:yyyy-MM-dd}</td>");
            sb.AppendLine($"<td class=\"cell\" style=\"mso-number-format:'\\@';\">{Enc(r.HoraSalida)}</td>");
            sb.AppendLine($"<td class=\"cell\">{Enc(r.NombreCliente)}</td>");
            sb.AppendLine($"<td class=\"cell\">{Enc(r.Correo)}</td>");
            sb.AppendLine($"<td class=\"cell\" style=\"mso-number-format:'\\@';\">{Enc(r.Telefono)}</td>");
            sb.AppendLine($"<td class=\"cell\" style=\"text-align:center;\">{r.Adultos}</td>");
            sb.AppendLine($"<td class=\"cell\" style=\"text-align:center;\">{r.Ninos}</td>");
            sb.AppendLine($"<td class=\"cell\" style=\"text-align:right;font-weight:bold;\">${r.Total.ToString("N2", CultureInfo.InvariantCulture)} {Enc(r.Moneda)}</td>");
            sb.AppendLine($"<td class=\"cell {estCls}\">{estTxt}</td>");
            sb.AppendLine($"<td class=\"cell {pagoCls}\">{Enc(pagoTxt)}</td>");
            sb.AppendLine("</tr>");
        }

        // Fila total
        sb.AppendLine("<tr>");
        sb.AppendLine($"<td colspan=\"7\" class=\"tot\">TOTAL GENERAL (Reservas activas, excluye canceladas)</td>");
        sb.AppendLine($"<td class=\"tot\" style=\"text-align:center;\">{reservas.Where(r => r.Estado != 2).Sum(r => r.Adultos)}</td>");
        sb.AppendLine($"<td class=\"tot\" style=\"text-align:center;\">{reservas.Where(r => r.Estado != 2).Sum(r => r.Ninos)}</td>");
        sb.AppendLine($"<td class=\"tot\" style=\"text-align:right;\">${totalIngresos.ToString("N2", CultureInfo.InvariantCulture)} {Enc(cfg.Moneda)}</td>");
        sb.AppendLine($"<td colspan=\"2\" class=\"tot\">{totalReservas} registro(s)</td>");
        sb.AppendLine("</tr>");
        sb.AppendLine("</table></body></html>");

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public static byte[] GenerarWord(ConfiguracionVm cfg, IReadOnlyList<ReservaAdminVm> reservas, string? subtitulo = null)
    {
        var prim = ColorSeguro(cfg.ColorPrimario, "#0E7C66");
        var sec = ColorSeguro(cfg.ColorSecundario, "#14453D");
        var acento = ColorSeguro(cfg.ColorAcento, "#F2A541");

        var totalReservas = reservas.Count;
        var confirmadas = reservas.Count(r => r.Estado == 1);
        var pendientes = reservas.Count(r => r.Estado == 0);
        var canceladas = reservas.Count(r => r.Estado == 2);
        var totalIngresos = reservas.Where(r => r.Estado != 2).Sum(r => r.Total);
        var fechaGen = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        var sb = new StringBuilder();
        sb.AppendLine("<html xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:w=\"urn:schemas-microsoft-com:office:word\" xmlns=\"http://www.w3.org/TR/REC-html40\">");
        sb.AppendLine("<head><meta charset=\"utf-8\" />");
        sb.AppendLine("<!--[if gte mso 9]><xml><w:WordDocument><w:View>Print</w:View><w:Zoom>100</w:Zoom></w:WordDocument></xml><![endif]-->");
        sb.AppendLine("<style>");
        sb.AppendLine("@page Section1 { size: 11in 8.5in; mso-page-orientation: landscape; margin: 0.6in; }");
        sb.AppendLine("div.Section1 { page: Section1; }");
        sb.AppendLine("body { font-family: 'Segoe UI', Calibri, Arial, sans-serif; color: #0f172a; font-size: 10pt; }");
        sb.AppendLine($"table.header {{ width: 100%; border-collapse: collapse; background-color: {prim}; color: #ffffff; margin-bottom: 14px; }}");
        sb.AppendLine("table.kpi { width: 100%; border-collapse: collapse; margin-bottom: 16px; }");
        sb.AppendLine($"table.kpi td {{ border: 1px solid #cbd5e1; border-top: 4px solid {acento}; padding: 8px 10px; text-align: center; background: #f8fafc; }}");
        sb.AppendLine("table.data { width: 100%; border-collapse: collapse; }");
        sb.AppendLine($"table.data th {{ background-color: {sec}; color: #ffffff; padding: 7px 6px; border: 1px solid {sec}; font-size: 9pt; text-align: left; }}");
        sb.AppendLine("table.data td { padding: 6px; border: 1px solid #e2e8f0; font-size: 9pt; }");
        sb.AppendLine("table.data tr.alt td { background-color: #f8fafc; }");
        sb.AppendLine("</style></head><body><div class=\"Section1\">");

        // Encabezado ejecutivo
        sb.AppendLine("<table class=\"header\"><tr>");
        sb.AppendLine($"<td style=\"padding:16px 20px;\"><div style=\"font-size:18pt;font-weight:bold;\">{Enc(cfg.NombreAgencia)}</div><div style=\"font-size:10pt;color:#e2e8f0;\">Reporte de Reservas · {Enc(subtitulo ?? "Listado completo")}</div></td>");
        sb.AppendLine($"<td style=\"padding:16px 20px;text-align:right;font-size:9pt;color:#e2e8f0;\">Generado: {fechaGen}<br/>{Enc(cfg.Correo)}<br/>{Enc(cfg.Telefono)}</td>");
        sb.AppendLine("</tr></table>");

        // KPIs
        sb.AppendLine("<table class=\"kpi\"><tr>");
        sb.AppendLine($"<td><div style=\"font-size:8pt;color:#64748b;text-transform:uppercase;\">Total Reservas</div><div style=\"font-size:15pt;font-weight:bold;color:{prim};\">{totalReservas}</div></td>");
        sb.AppendLine($"<td><div style=\"font-size:8pt;color:#64748b;text-transform:uppercase;\">Confirmadas</div><div style=\"font-size:15pt;font-weight:bold;color:#166534;\">{confirmadas}</div></td>");
        sb.AppendLine($"<td><div style=\"font-size:8pt;color:#64748b;text-transform:uppercase;\">Pendientes</div><div style=\"font-size:15pt;font-weight:bold;color:#b45309;\">{pendientes}</div></td>");
        sb.AppendLine($"<td><div style=\"font-size:8pt;color:#64748b;text-transform:uppercase;\">Canceladas</div><div style=\"font-size:15pt;font-weight:bold;color:#991b1b;\">{canceladas}</div></td>");
        sb.AppendLine($"<td><div style=\"font-size:8pt;color:#64748b;text-transform:uppercase;\">Ingresos Activos</div><div style=\"font-size:15pt;font-weight:bold;color:{prim};\">${totalIngresos.ToString("N2", CultureInfo.InvariantCulture)} {Enc(cfg.Moneda)}</div></td>");
        sb.AppendLine("</tr></table>");

        // Tabla de reservas
        sb.AppendLine("<table class=\"data\"><thead><tr>");
        foreach (var h in new[] { "Código", "Tour", "Fecha y Hora", "Cliente", "Contacto", "Pax", "Total", "Estado", "Pago / Factura" })
            sb.AppendLine($"<th>{h}</th>");
        sb.AppendLine("</tr></thead><tbody>");

        int idx = 0;
        foreach (var r in reservas)
        {
            var cls = (idx++ % 2 == 1) ? " class=\"alt\"" : "";
            var (estTxt, estColor) = r.Estado == 1 ? ("Confirmada", "#166534") : r.Estado == 2 ? ("Cancelada", "#991b1b") : ("Pendiente", "#b45309");
            var pagoTxt = r.EstadoPago == 1 ? $"Pagado · {r.NumeroFactura}" : "Pendiente";
            sb.AppendLine($"<tr{cls}>");
            sb.AppendLine($"<td><b>{Enc(r.CodigoReserva)}</b></td>");
            sb.AppendLine($"<td>{Enc(r.TourTitulo)}</td>");
            sb.AppendLine($"<td>{r.FechaTour:yyyy-MM-dd}<br/>{Enc(r.HoraSalida)}</td>");
            sb.AppendLine($"<td><b>{Enc(r.NombreCliente)}</b></td>");
            sb.AppendLine($"<td>{Enc(r.Correo)}<br/>{Enc(r.Telefono)}</td>");
            sb.AppendLine($"<td style=\"text-align:center;\">{r.Adultos} A / {r.Ninos} N</td>");
            sb.AppendLine($"<td style=\"text-align:right;font-weight:bold;\">${r.Total.ToString("N2", CultureInfo.InvariantCulture)} {Enc(r.Moneda)}</td>");
            sb.AppendLine($"<td style=\"font-weight:bold;color:{estColor};\">{estTxt}</td>");
            sb.AppendLine($"<td>{Enc(pagoTxt)}</td>");
            sb.AppendLine("</tr>");
        }

        sb.AppendLine("</tbody></table>");
        sb.AppendLine($"<p style=\"margin-top:16px;font-size:8.5pt;color:#64748b;text-align:center;border-top:1px solid #e2e8f0;padding-top:8px;\">{Enc(cfg.NombreAgencia)} · {Enc(cfg.Direccion)} · Documento generado automáticamente</p>");
        sb.AppendLine("</div></body></html>");

        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    private static string ColorSeguro(string? hex, string fallback) =>
        !string.IsNullOrWhiteSpace(hex) && hex.StartsWith('#') && hex.Length == 7 ? hex : fallback;

    private static string Enc(string? v) => WebUtility.HtmlEncode(v ?? "");
}
