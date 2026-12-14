using System.Globalization;
using ClosedXML.Excel;

namespace ThulirPark.Api.Storage.Excel;

public interface ISheetMap
{
    string Name { get; }
    void CreateSheet(XLWorkbook wb);
}

/// <summary>
/// Maps a record type to a worksheet. Columns are matched by header name, so someone
/// can reorder columns or add their own notes columns in Excel without breaking the API.
/// </summary>
public sealed class SheetMap<T>(string name, IReadOnlyList<SheetColumn<T>> columns, Func<SheetRow, T> read) : ISheetMap
{
    public string Name { get; } = name;

    public void CreateSheet(XLWorkbook wb)
    {
        var ws = wb.AddWorksheet(Name);
        for (var i = 0; i < columns.Count; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = columns[i].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightBlue;
        }
        ws.SheetView.FreezeRows(1);
    }

    public List<T> ReadRows(IXLWorksheet ws)
    {
        var headers = HeaderIndex(ws);
        var last = ws.LastRowUsed()?.RowNumber() ?? 1;
        var result = new List<T>();
        for (var r = 2; r <= last; r++)
        {
            var row = new SheetRow(ws.Row(r), headers);
            if (row.IsEmpty) continue;
            result.Add(read(row));
        }
        return result;
    }

    public void WriteRows(IXLWorksheet ws, IReadOnlyList<T> items)
    {
        var headers = EnsureHeaders(ws);
        var last = ws.LastRowUsed()?.RowNumber() ?? 1;
        if (last > 1) ws.Rows(2, last).Delete();
        for (var i = 0; i < items.Count; i++) Write(ws.Row(i + 2), headers, items[i]);
    }

    public void AppendRow(IXLWorksheet ws, T item)
    {
        var headers = EnsureHeaders(ws);
        var next = (ws.LastRowUsed()?.RowNumber() ?? 1) + 1;
        Write(ws.Row(next), headers, item);
    }

    private void Write(IXLRow row, Dictionary<string, int> headers, T item)
    {
        foreach (var col in columns)
        {
            var cell = row.Cell(headers[col.Header]);
            switch (col.Get(item))
            {
                case null: cell.Clear(XLClearOptions.Contents); break;
                case int n: cell.Value = n; break;
                case bool b: cell.Value = b; break;
                case DateTimeOffset d: cell.Value = d.UtcDateTime.ToString("o", CultureInfo.InvariantCulture); break;
                case var v: cell.Value = v.ToString(); break;
            }
        }
    }

    private Dictionary<string, int> EnsureHeaders(IXLWorksheet ws)
    {
        var headers = HeaderIndex(ws);
        var next = (ws.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0) + 1;
        foreach (var col in columns.Where(c => !headers.ContainsKey(c.Header)))
        {
            ws.Cell(1, next).Value = col.Header;
            ws.Cell(1, next).Style.Font.Bold = true;
            headers[col.Header] = next++;
        }
        return headers;
    }

    private static Dictionary<string, int> HeaderIndex(IXLWorksheet ws) =>
        ws.Row(1).CellsUsed()
            .Where(c => !string.IsNullOrWhiteSpace(c.GetString()))
            .GroupBy(c => c.GetString().Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
}

public sealed record SheetColumn<T>(string Header, Func<T, object?> Get);

/// <summary>Read helper for one worksheet row, by header name.</summary>
public sealed class SheetRow(IXLRow row, IReadOnlyDictionary<string, int> headers)
{
    public bool IsEmpty => row.IsEmpty();

    public string Text(string header) =>
        headers.TryGetValue(header, out var col) ? row.Cell(col).GetFormattedString().Trim() : "";

    public string? TextOrNull(string header) => Text(header) is { Length: > 0 } s ? s : null;

    public int Int(string header)
    {
        if (!headers.TryGetValue(header, out var col)) return 0;
        var cell = row.Cell(col);
        if (cell.Value.IsNumber) return (int)cell.Value.GetNumber();
        return int.TryParse(cell.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }

    public bool Bool(string header)
    {
        if (!headers.TryGetValue(header, out var col)) return false;
        var cell = row.Cell(col);
        if (cell.Value.IsBoolean) return cell.Value.GetBoolean();
        return bool.TryParse(cell.GetString(), out var b) && b;
    }

    public DateTimeOffset Date(string header)
    {
        if (!headers.TryGetValue(header, out var col)) return default;
        var cell = row.Cell(col);
        if (cell.Value.IsDateTime) return new DateTimeOffset(DateTime.SpecifyKind(cell.Value.GetDateTime(), DateTimeKind.Utc));
        return DateTimeOffset.TryParse(cell.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d) ? d : default;
    }
}
