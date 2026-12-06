using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

/// <summary>Draws all rows as paged PNG files (implemented with WPF in the app).</summary>
public interface IScanImageExporter
{
    public const int RowsPerPage = 25;

    /// <summary>Returns the written file paths, one per page of <see cref="RowsPerPage"/> rows.</summary>
    IReadOnlyList<string> Export(IReadOnlyList<ScanRow> rows, string folder, string title);
}
