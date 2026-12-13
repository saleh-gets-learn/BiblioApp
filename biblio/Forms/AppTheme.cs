using System.Drawing;
using System.Windows.Forms;

namespace BiblioApp.Forms;

internal static class AppTheme
{
    public static readonly Color Ink = Color.FromArgb(31, 41, 55);
    public static readonly Color Muted = Color.FromArgb(107, 114, 128);
    public static readonly Color Surface = Color.White;
    public static readonly Color Canvas = Color.FromArgb(245, 247, 250);
    public static readonly Color Sidebar = Color.FromArgb(24, 35, 55);
    public static readonly Color Accent = Color.FromArgb(37, 99, 235);
    public static readonly Color Border = Color.FromArgb(226, 232, 240);
    public static readonly Color Danger = Color.FromArgb(185, 28, 28);
    public static readonly Font BodyFont = new("Segoe UI", 10f, FontStyle.Regular);
    public static readonly Font HeadingFont = new("Segoe UI", 18f, FontStyle.Bold);
    public static readonly Font SmallHeadingFont = new("Segoe UI", 12f, FontStyle.Bold);
    public const int Space = 12;
    public const int SidebarWidth = 224;

    public static void ApplyWindow(Form form)
    {
        form.Font = BodyFont;
        form.BackColor = Canvas;
        form.ForeColor = Ink;
        form.AutoScaleMode = AutoScaleMode.Dpi;
    }

    public static void ScaleLayoutToCurrentDpi(ContainerControl container)
    {
        // Let WinForms scale the complete dynamically-built control tree from
        // its 96 DPI baseline. Manually calling Scale here clips nested grids.
        container.AutoScaleDimensions = new SizeF(96f, 96f);
    }

    public static void StyleButton(Button button, bool primary = false)
    {
        button.AutoSize = true;
        button.MinimumSize = new Size(92, 38);
        button.Padding = new Padding(12, 4, 12, 4);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = primary ? Accent : Color.FromArgb(235, 239, 245);
        button.ForeColor = primary ? Color.White : Ink;
        button.Cursor = Cursors.Hand;
        button.Margin = new Padding(0, 0, 8, 0);
    }

    public static void StyleGrid(DataGridView grid)
    {
        grid.BackgroundColor = Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 247);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
        grid.ColumnHeadersDefaultCellStyle.Font = SmallHeadingFont;
        grid.ColumnHeadersHeight = 42;
        grid.DefaultCellStyle.BackColor = Surface;
        grid.DefaultCellStyle.ForeColor = Ink;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.DefaultCellStyle.Padding = new Padding(6, 3, 6, 3);
        grid.RowTemplate.Height = 36;
        grid.HandleCreated += (_, _) => ApplyGridDpiMetrics(grid);
        grid.ParentChanged += (_, _) => ApplyGridDpiMetrics(grid);
        grid.VisibleChanged += (_, _) => ApplyGridDpiMetrics(grid);
        grid.DpiChangedAfterParent += (_, _) => ApplyGridDpiMetrics(grid);
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.AllowUserToOrderColumns = true;
    }

    private static void ApplyGridDpiMetrics(DataGridView grid)
    {
        var dpi = grid.TopLevelControl?.DeviceDpi ?? grid.DeviceDpi;
        var scale = dpi / 96f;
        grid.ColumnHeadersHeight = Math.Max(42, (int)Math.Round(42 * scale));
        grid.RowTemplate.Height = Math.Max(36, (int)Math.Round(36 * scale));
        grid.DefaultCellStyle.Padding = new Padding(
            Math.Max(6, (int)Math.Round(6 * scale)),
            Math.Max(3, (int)Math.Round(3 * scale)),
            Math.Max(6, (int)Math.Round(6 * scale)),
            Math.Max(3, (int)Math.Round(3 * scale)));
        foreach (DataGridViewRow row in grid.Rows)
            row.Height = Math.Max(36, (int)Math.Round(36 * scale));
    }

    public static Label PageTitle(string text) => new()
    {
        Text = text,
        Font = HeadingFont,
        ForeColor = Ink,
        AutoSize = true,
        Margin = new Padding(0, 0, 0, Space)
    };
}
