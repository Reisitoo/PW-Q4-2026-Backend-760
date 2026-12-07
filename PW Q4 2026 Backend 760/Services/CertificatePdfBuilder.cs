using System.Globalization;
using System.Text;

namespace PW_Q4_2026_Backend_760.Services;

/// <summary>Datos que aparecen impresos en la constancia de finalización.</summary>
public sealed record CertificateData(
    string CertificateNumber,
    string StudentName,
    string? AccountNumber,
    string? Career,
    string CompanyName,
    string PositionTitle,
    double ValidatedHours,
    double RequiredHours,
    DateTime StartedAt,
    DateTime FinishedAt,
    double? FinalScore);

/// <summary>
/// Genera la constancia como un PDF de una página (A4) sin librerías externas: escribe directamente
/// la estructura del formato (catálogo, página, fuentes Helvetica y flujo de contenido).
/// </summary>
public static class CertificatePdfBuilder
{
    // Tamaño de página A4 en puntos (1 pt = 1/72 de pulgada).
    private const double PageWidth = 595;
    private const double PageHeight = 842;

    // Anchos de los caracteres ASCII 32..126 de Helvetica (milésimas de em); sirven para centrar y partir líneas.
    private static readonly int[] RegularWidths = { 278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556, 1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556, 333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556, 556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584 };
    private static readonly int[] BoldWidths = { 278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611, 975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556, 333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611, 611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584 };

    private static readonly string[] Months =
    {
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    };

    public static byte[] Build(CertificateData d)
    {
        // Instrucciones de dibujo de la página (bordes y líneas de texto).
        var ops = new List<string>();

        // Escribe una línea de texto centrada horizontalmente en la altura y indicada.
        void Line(string text, double size, bool bold, double y)
        {
            var font = bold ? "F2" : "F1";
            var x = (PageWidth - TextWidth(text, size, bold)) / 2;
            ops.Add(string.Create(CultureInfo.InvariantCulture,
                $"BT /{font} {size} Tf {x:F2} {y:F2} Td ({Escape(text)}) Tj ET"));
        }

        // Marco doble alrededor de la página.
        ops.Add("1.5 w 40 40 515 762 re S");
        ops.Add("0.5 w 48 48 499 746 re S");

        // Encabezado institucional.
        double yPos = 760;
        Line("SISTEMA DE GESTIÓN DE PRÁCTICAS PROFESIONALES UNIVERSITARIAS (SIGEPP)", 9, true, yPos);
        yPos -= 14;
        Line("Coordinación de Prácticas Profesionales", 10, false, yPos);
        yPos -= 60;

        // Título (se parte en varias líneas si no cabe).
        foreach (var t in Wrap("CONSTANCIA DE FINALIZACIÓN DE PRÁCTICA PROFESIONAL", 22, true, 430))
        {
            Line(t, 22, true, yPos);
            yPos -= 28;
        }
        yPos -= 30;

        // Datos del estudiante.
        Line("La Coordinación de Prácticas Profesionales hace constar que", 12, false, yPos);
        yPos -= 40;
        Line(d.StudentName, 20, true, yPos);
        yPos -= 22;

        var details = new List<string>();
        if (!string.IsNullOrWhiteSpace(d.AccountNumber)) details.Add($"Número de cuenta: {d.AccountNumber}");
        if (!string.IsNullOrWhiteSpace(d.Career)) details.Add($"Carrera: {d.Career}");
        if (details.Count > 0)
        {
            Line(string.Join("  |  ", details), 11, false, yPos);
            yPos -= 34;
        }
        else
        {
            yPos -= 12;
        }

        // Párrafo principal con empresa, puesto, periodo y horas.
        var body =
            $"completó satisfactoriamente su práctica profesional en la empresa {d.CompanyName}, " +
            $"en el puesto de {d.PositionTitle}, del {FormatDate(d.StartedAt)} al {FormatDate(d.FinishedAt)}, " +
            $"acumulando {FormatNumber(d.ValidatedHours)} horas validadas de las {FormatNumber(d.RequiredHours)} horas requeridas por su carrera.";
        foreach (var t in Wrap(body, 13, false, 430))
        {
            Line(t, 13, false, yPos);
            yPos -= 20;
        }

        // Calificación final (solo si la empresa la registró).
        if (d.FinalScore.HasValue)
        {
            yPos -= 14;
            Line($"Calificación final otorgada por la empresa: {FormatNumber(d.FinalScore.Value)} / 100", 12, true, yPos);
            yPos -= 20;
        }

        // Pie: fecha de emisión, número de constancia y línea de firma.
        yPos -= 50;
        Line($"Emitida el {FormatDate(d.FinishedAt)}", 11, false, yPos);
        yPos -= 16;
        Line($"Constancia No. {d.CertificateNumber}", 10, false, yPos);
        ops.Add("0.8 w 200 130 m 395 130 l S");
        Line("Coordinación de Prácticas Profesionales", 10, false, 116);

        return Assemble(string.Join("\n", ops));
    }

    /// <summary>Arma el archivo PDF: objetos numerados, tabla de referencias cruzadas (xref) y trailer.</summary>
    private static byte[] Assemble(string pageContent)
    {
        var content = Encoding.Latin1.GetBytes(pageContent);

        // Objetos 1 a 5 (el 6 es el flujo de contenido, que lleva su longitud en bytes).
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"
        };

        using var ms = new MemoryStream();
        void Write(string s)
        {
            var bytes = Encoding.Latin1.GetBytes(s);
            ms.Write(bytes, 0, bytes.Length);
        }

        Write("%PDF-1.4\n");

        // Se guarda en qué posición del archivo empieza cada objeto (lo exige el xref).
        var offsets = new List<long>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(ms.Position);
            Write($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        offsets.Add(ms.Position);
        Write($"6 0 obj\n<< /Length {content.Length} >>\nstream\n");
        ms.Write(content, 0, content.Length);
        Write("\nendstream\nendobj\n");

        var xrefPosition = ms.Position;
        Write($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) Write($"{offset:D10} 00000 n \n");
        Write($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPosition}\n%%EOF\n");

        return ms.ToArray();
    }

    /// <summary>Ancho aproximado del texto en puntos; las letras con tilde miden igual que su letra base.</summary>
    private static double TextWidth(string text, double size, bool bold)
    {
        var table = bold ? BoldWidths : RegularWidths;
        double total = 0;
        foreach (var ch in text)
        {
            var baseChar = ch.ToString().Normalize(NormalizationForm.FormD)[0];
            total += baseChar >= ' ' && baseChar <= '~' ? table[baseChar - ' '] : 556;
        }
        return total * size / 1000.0;
    }

    /// <summary>Parte el texto en líneas que no excedan el ancho máximo.</summary>
    private static List<string> Wrap(string text, double size, bool bold, double maxWidth)
    {
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length == 0 || TextWidth(candidate, size, bold) <= maxWidth)
            {
                current = candidate;
            }
            else
            {
                lines.Add(current);
                current = word;
            }
        }
        if (current.Length > 0) lines.Add(current);
        return lines;
    }

    /// <summary>Escapa los caracteres especiales de PDF y reemplaza lo que no cabe en Latin-1.</summary>
    private static string Escape(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch is '\\' or '(' or ')') sb.Append('\\').Append(ch);
            else if (char.IsControl(ch)) sb.Append(' ');
            else if (ch < 256) sb.Append(ch);
            else sb.Append('?');
        }
        return sb.ToString();
    }

    private static string FormatDate(DateTime date) => $"{date.Day} de {Months[date.Month - 1]} de {date.Year}";

    private static string FormatNumber(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
