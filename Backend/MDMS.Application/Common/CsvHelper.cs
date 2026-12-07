using System.Text;

namespace MDMS.Application.Common;

public static class CsvHelper
{
    public static List<Dictionary<string, string>> Parse(Stream stream, out List<string> headers)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var content = reader.ReadToEnd();

        var rows = ParseRows(content);
        headers = new List<string>();
        var result = new List<Dictionary<string, string>>();

        if (rows.Count == 0)
            return result;

        headers = rows[0].Select(h => h.Trim()).ToList();

        for (int i = 1; i < rows.Count; i++)
        {
            var values = rows[i];
            if (values.All(string.IsNullOrWhiteSpace))
                continue;

            var rowDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int col = 0; col < headers.Count; col++)
            {
                var header = headers[col];
                if (string.IsNullOrWhiteSpace(header))
                    continue;

                rowDict[header] = col < values.Count ? values[col].Trim() : string.Empty;
            }

            result.Add(rowDict);
        }

        return result;
    }

    public static byte[] Write<T>(
        IEnumerable<string> headers,
        IEnumerable<T> items,
        Func<T, IEnumerable<string?>> rowSelector)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(EscapeField)));

        foreach (var item in items)
        {
            var fields = rowSelector(item).Select(EscapeField);
            sb.AppendLine(string.Join(",", fields));
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        var output = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, output, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, output, preamble.Length, body.Length);
        return output;
    }

    public static string EscapeField(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        // Neutralize spreadsheet formula injection characters.
        var safe = value;
        if (safe[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            safe = "'" + safe;
        }

        var mustQuote = safe.Contains(',') || safe.Contains('"') || safe.Contains('\n') || safe.Contains('\r');
        if (!mustQuote)
            return safe;

        return $"\"{safe.Replace("\"", "\"\"")}\"";
    }

    private static List<List<string>> ParseRows(string content)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var currentField = new StringBuilder();
        var inQuotes = false;

        for (int i = 0; i < content.Length; i++)
        {
            var c = content[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        currentField.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentField.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < content.Length && content[i + 1] == '\n')
                        i++;

                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                    rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else
                {
                    currentField.Append(c);
                }
            }
        }

        if (currentField.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentField.ToString());
            rows.Add(currentRow);
        }

        return rows;
    }
}
