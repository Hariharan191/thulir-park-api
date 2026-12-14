using ClosedXML.Excel;

namespace ThulirPark.Api.Storage.Excel;

public sealed class ExcelStorageOptions
{
    public const string Section = "Storage:Excel";
    /// <summary>Path to the .xlsx file. Relative paths are resolved from the app's content root.</summary>
    public string FilePath { get; set; } = "data/thulir-park.xlsx";
}

/// <summary>Thrown when the workbook cannot be opened or saved, usually because it is open in Excel.</summary>
public sealed class StorageUnavailableException(string message, Exception inner) : Exception(message, inner);

/// <summary>
/// Owns the .xlsx file. Every read and write goes through one lock so two requests
/// cannot overwrite each other. Writes go to a temp file first and then replace the
/// real file, so a crash never leaves half a workbook behind.
/// </summary>
public sealed class ExcelWorkbook
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly IReadOnlyList<ISheetMap> _sheets;

    public ExcelWorkbook(string filePath, IEnumerable<ISheetMap> sheets)
    {
        FilePath = filePath;
        _sheets = sheets.ToList();
    }

    public string FilePath { get; }

    public async Task<List<T>> ReadAllAsync<T>(SheetMap<T> map, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            using var wb = Open();
            return map.ReadRows(wb.Worksheet(map.Name));
        }
        finally { _gate.Release(); }
    }

    /// <summary>Reads a sheet, lets <paramref name="change"/> edit the rows, then saves.</summary>
    public async Task<TResult> UpdateAsync<T, TResult>(SheetMap<T> map, Func<List<T>, TResult> change, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            using var wb = Open();
            var ws = wb.Worksheet(map.Name);
            var rows = map.ReadRows(ws);
            var result = change(rows);
            map.WriteRows(ws, rows);
            Save(wb);
            return result;
        }
        finally { _gate.Release(); }
    }

    /// <summary>Appends one row without rewriting the sheet (cheap for logs).</summary>
    public async Task AppendAsync<T>(SheetMap<T> map, T item, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            using var wb = Open();
            map.AppendRow(wb.Worksheet(map.Name), item);
            Save(wb);
        }
        finally { _gate.Release(); }
    }

    private XLWorkbook Open()
    {
        try
        {
            XLWorkbook wb;
            if (File.Exists(FilePath))
            {
                wb = new XLWorkbook(FilePath);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
                wb = new XLWorkbook();
            }
            // Add any sheet that is missing, with its header row.
            foreach (var sheet in _sheets)
                if (!wb.TryGetWorksheet(sheet.Name, out _)) sheet.CreateSheet(wb);
            return wb;
        }
        catch (IOException e)
        {
            throw new StorageUnavailableException($"Could not open {Path.GetFileName(FilePath)}. Close it in Excel and try again.", e);
        }
    }

    private void Save(XLWorkbook wb)
    {
        var temp = Path.ChangeExtension(FilePath, ".saving.xlsx");
        try
        {
            wb.SaveAs(temp);
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (IOException e)
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw new StorageUnavailableException($"Could not save {Path.GetFileName(FilePath)}. Close it in Excel and try again.", e);
        }
    }
}
