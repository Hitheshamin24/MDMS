using System.Globalization;
using System.Text;
using MDMS.Domain.Entities;

namespace MDMS.Application.Common;

/// <summary>
/// Generates a standards-compliant PDF 1.4 bill statement without external dependencies.
/// </summary>
public static class BillPdfGenerator
{
    public static byte[] Generate(Bill bill, string currency = "INR")
    {
        var lines = BuildBillLines(bill, currency);
        var contentStream = BuildContentStream(lines);

        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(contentStream)} >>\nstream\n{contentStream}endstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>"
        };

        using var ms = new MemoryStream();
        WriteAscii(ms, "%PDF-1.4\n");

        var offsets = new List<long> { 0 };
        for (int i = 0; i < objects.Count; i++)
        {
            offsets.Add(ms.Position);
            WriteAscii(ms, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xrefPosition = ms.Position;
        WriteAscii(ms, $"xref\n0 {objects.Count + 1}\n");
        WriteAscii(ms, "0000000000 65535 f \n");
        for (int i = 1; i < offsets.Count; i++)
        {
            WriteAscii(ms, $"{offsets[i]:0000000000} 00000 n \n");
        }

        WriteAscii(ms, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPosition}\n%%EOF\n");
        return ms.ToArray();
    }

    private static List<(string Text, bool BoldSize)> BuildBillLines(Bill bill, string currency)
    {
        var lines = new List<(string, bool)>
        {
            ("MDMS - METER DATA MANAGEMENT SYSTEM", true),
            ("UTILITY BILL STATEMENT", false),
            (new string('-', 76), false),
            ($"Bill ID       : {bill.Id}", false),
            ($"Billing Month : {bill.BillingMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture)}", false),
            ($"Due Date      : {bill.DueDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}", false),
            ($"Status        : {bill.Status}", false),
            ($"Customer      : {bill.Customer?.FullName ?? "-"} ({bill.Customer?.Email ?? "-"})", false),
            ($"Meter Number  : {bill.Meter?.MeterNumber ?? "-"}", false),
            ($"Zone          : {bill.Meter?.Zone?.Name ?? "-"}", false),
            ($"Tariff        : {bill.Meter?.TariffCategory ?? "-"}", false),
            ($"Total Amount  : {currency} {bill.Amount.ToString("N2", CultureInfo.InvariantCulture)}", true),
            (new string('-', 76), false),
            ("DAILY CONSUMPTION BREAKDOWN", true),
            ("Date         | Reading      | Consumption (kWh) | Cost", false),
            (new string('-', 76), false)
        };

        var days = bill.BillDays.OrderBy(d => d.ReadingDate).ToList();
        if (days.Count == 0)
        {
            lines.Add(("No daily breakdown entries recorded.", false));
        }
        else
        {
            foreach (var day in days.Take(31))
            {
                var line = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0,-12} | {1,12:N2} | {2,17:N2} | {3,10:N2}",
                    day.ReadingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    day.ReadingValue,
                    day.Consumption,
                    day.Cost);
                lines.Add((line, false));
            }
        }

        lines.Add((new string('-', 76), false));
        lines.Add(($"Generated UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z", false));
        return lines;
    }

    private static string BuildContentStream(List<(string Text, bool BoldSize)> lines)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BT");
        var y = 800;

        foreach (var (text, isHeader) in lines)
        {
            if (y < 40)
                break;

            var fontSize = isHeader ? 11 : 9;
            sb.AppendLine($"/F1 {fontSize} Tf");
            sb.AppendLine($"1 0 0 1 40 {y} Tm");
            sb.AppendLine($"({EscapePdfString(text)}) Tj");
            y -= isHeader ? 18 : 14;
        }

        sb.AppendLine("ET");
        return sb.ToString();
    }

    private static string EscapePdfString(string input)
    {
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            var safeChar = ch is >= ' ' and <= '~' ? ch : '?';
            if (safeChar is '\\' or '(' or ')')
                sb.Append('\\');
            sb.Append(safeChar);
        }

        return sb.ToString();
    }

    private static void WriteAscii(Stream stream, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
    }
}
