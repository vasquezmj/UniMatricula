using System.Security.Cryptography;
using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using ProyectoFinal.Models;

namespace ProyectoFinal.Services;

/// <summary>
/// Tecnología investigada (PDFsharp 6 sobre .NET 10 + SHA-256):
/// Genera en memoria el comprobante oficial de matrícula universitaria en formato PDF puro administrado.
/// </summary>
public static class ComprobanteMatriculaPdfService
{
    private static readonly object FontLock = new();
    private static bool _fontsConfigured;

    private static void EnsureFontsConfigured()
    {
        if (_fontsConfigured) return;
        lock (FontLock)
        {
            if (_fontsConfigured) return;
            if (OperatingSystem.IsWindows())
            {
                GlobalFontSettings.UseWindowsFontsUnderWindows = true;
            }
            _fontsConfigured = true;
        }
    }

    public static (byte[] PdfBytes, string CodigoVerificacion) Generar(
        ApplicationUser estudiante,
        string carreraNombre,
        string periodoCodigo,
        IReadOnlyList<Matricula> matriculas)
    {
        EnsureFontsConfigured();

        var fechaEmision = DateTime.Now;
        var totalCreditos = matriculas.Sum(m => m.Curso?.Creditos ?? 0);
        var semillaHash = $"{estudiante.Id}|{estudiante.Cedula}|{periodoCodigo}|{totalCreditos}|{string.Join(",", matriculas.Select(m => m.Curso?.Codigo))}|{fechaEmision:yyyyMMddHHmm}";
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(semillaHash));
        var codigoVerificacion = Convert.ToHexString(hashBytes)[..16];

        using var document = new PdfDocument();
        document.Info.Title = $"Comprobante de Matrícula {periodoCodigo} - {estudiante.NombreCompleto}";
        document.Info.Author = "Sistema UniMatrícula";

        var page = document.AddPage();
        page.Width = XUnit.FromPoint(612);  // Tamaño Carta (8.5 x 11 in)
        page.Height = XUnit.FromPoint(792);

        using var gfx = XGraphics.FromPdfPage(page);

        var navy = XColor.FromArgb(31, 42, 90);
        var amber = XColor.FromArgb(242, 169, 0);
        var soft = XColor.FromArgb(238, 241, 249);
        var border = XColor.FromArgb(213, 218, 234);
        var textDark = XColor.FromArgb(34, 43, 69);
        var textMuted = XColor.FromArgb(90, 100, 132);

        var fontTitle = new XFont("Arial", 16, XFontStyleEx.Bold);
        var fontSub = new XFont("Arial", 10, XFontStyleEx.Regular);
        var fontSection = new XFont("Arial", 12, XFontStyleEx.Bold);
        var fontBold = new XFont("Arial", 9.5, XFontStyleEx.Bold);
        var fontRegular = new XFont("Arial", 9.5, XFontStyleEx.Regular);
        var fontSmall = new XFont("Arial", 8, XFontStyleEx.Regular);

        double margin = 42;
        double contentWidth = page.Width.Point - (margin * 2);
        double y = margin;

        // Encabezado institucional
        gfx.DrawRectangle(new XSolidBrush(navy), margin, y, contentWidth, 58);
        gfx.DrawString("UniMatrícula · Universidad Fidélitas", fontTitle, XBrushes.White, new XRect(margin + 16, y + 10, 360, 22), XStringFormats.TopLeft);
        gfx.DrawString("Comprobante Oficial de Matrícula Universitaria", fontSub, new XSolidBrush(XColor.FromArgb(213, 218, 234)), new XRect(margin + 16, y + 34, 360, 16), XStringFormats.TopLeft);

        gfx.DrawRectangle(new XSolidBrush(amber), margin + contentWidth - 132, y + 16, 116, 24);
        gfx.DrawString($"PERIODO {periodoCodigo}", fontBold, new XSolidBrush(navy), new XRect(margin + contentWidth - 132, y + 16, 116, 24), XStringFormats.Center);

        y += 72;

        // Ficha del estudiante
        gfx.DrawRectangle(new XPen(border, 1), new XSolidBrush(soft), margin, y, contentWidth, 68);
        gfx.DrawString($"Estudiante: {estudiante.NombreCompleto}", fontBold, new XSolidBrush(textDark), new XRect(margin + 14, y + 10, 250, 16), XStringFormats.TopLeft);
        gfx.DrawString($"Cédula: {estudiante.Cedula}", fontRegular, new XSolidBrush(textDark), new XRect(margin + 14, y + 28, 250, 16), XStringFormats.TopLeft);
        gfx.DrawString($"Correo: {estudiante.Email}", fontRegular, new XSolidBrush(textDark), new XRect(margin + 14, y + 46, 250, 16), XStringFormats.TopLeft);

        gfx.DrawString($"Carrera: {carreraNombre}", fontBold, new XSolidBrush(textDark), new XRect(margin + 275, y + 10, 245, 16), XStringFormats.TopLeft);
        gfx.DrawString($"Emisión: {fechaEmision:dd/MM/yyyy HH:mm}", fontRegular, new XSolidBrush(textDark), new XRect(margin + 275, y + 28, 245, 16), XStringFormats.TopLeft);
        gfx.DrawString($"Sello SHA-256: {codigoVerificacion}", fontRegular, new XSolidBrush(navy), new XRect(margin + 275, y + 46, 245, 16), XStringFormats.TopLeft);

        y += 88;

        // Título de tabla
        gfx.DrawString("Detalle de cursos inscritos", fontSection, new XSolidBrush(navy), new XRect(margin, y, contentWidth, 18), XStringFormats.TopLeft);
        y += 24;

        // Encabezado de tabla
        double[] colWidths = [68, 200, 118, 82, 60];
        string[] headers = ["Código", "Curso", "Docente", "Tipo", "Créditos"];
        gfx.DrawRectangle(new XSolidBrush(navy), margin, y, contentWidth, 24);

        double x = margin;
        for (int i = 0; i < headers.Length; i++)
        {
            var fmt = i == headers.Length - 1 ? XStringFormats.Center : XStringFormats.CenterLeft;
            gfx.DrawString(headers[i], fontBold, XBrushes.White, new XRect(x + 8, y, colWidths[i] - 12, 24), fmt);
            x += colWidths[i];
        }
        y += 24;

        // Filas de cursos
        foreach (var m in matriculas)
        {
            var c = m.Curso!;
            gfx.DrawRectangle(new XPen(border, 0.75), XBrushes.White, margin, y, contentWidth, 24);
            x = margin;

            string[] cells =
            [
                c.Codigo,
                c.Nombre,
                c.Docente?.Nombre ?? "Por asignar",
                c.Tipo,
                c.Creditos.ToString()
            ];

            for (int i = 0; i < cells.Length; i++)
            {
                var fmt = i == cells.Length - 1 ? XStringFormats.Center : XStringFormats.CenterLeft;
                var fontCell = i == 0 ? fontBold : fontRegular;
                gfx.DrawString(cells[i], fontCell, new XSolidBrush(textDark), new XRect(x + 8, y, colWidths[i] - 12, 24), fmt);
                x += colWidths[i];
            }
            y += 24;
        }

        y += 14;
        gfx.DrawRectangle(new XPen(border, 1), new XSolidBrush(soft), margin, y, contentWidth, 30);
        var resumenTexto = $"Total inscrito: {matriculas.Count} {(matriculas.Count == 1 ? "curso" : "cursos")}   |   Total de créditos: {totalCreditos}";
        gfx.DrawString(resumenTexto, fontBold, new XSolidBrush(navy), new XRect(margin, y, contentWidth - 14, 30), XStringFormats.CenterRight);

        // Pie de página con verificación
        gfx.DrawLine(new XPen(border, 0.75), margin, page.Height.Point - 52, margin + contentWidth, page.Height.Point - 52);
        gfx.DrawString(
            $"Documento oficial emitido electrónicamente por UniMatrícula · Código de verificación SHA-256: {codigoVerificacion}",
            fontSmall,
            new XSolidBrush(textMuted),
            new XRect(margin, page.Height.Point - 44, contentWidth, 16),
            XStringFormats.TopCenter);

        using var stream = new MemoryStream();
        document.Save(stream, closeStream: false);
        return (stream.ToArray(), codigoVerificacion);
    }
}
