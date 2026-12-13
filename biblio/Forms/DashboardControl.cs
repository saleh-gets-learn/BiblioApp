using System.Drawing;
using System.Windows.Forms;
using BiblioApp.Models;
using BiblioApp.Services;

namespace BiblioApp.Forms;

public class DashboardControl : UserControl
{
    private readonly BiblioService _service;
    private readonly Label _books = MetricValue();
    private readonly Label _members = MetricValue();
    private readonly Label _active = MetricValue();
    private readonly Label _late = MetricValue();
    private readonly DataGridView _lateGrid = CreateGrid();
    private readonly DataGridView _recentGrid = CreateGrid();

    public DashboardControl(BiblioService service)
    {
        _service = service;
        _service.DataChanged += RefreshData;
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(AppTheme.Space);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(AppTheme.PageTitle("Tableau de bord"), 0, 0);
        layout.Controls.Add(CreateMetrics(), 0, 1);
        layout.Controls.Add(CreateLoanTables(), 0, 2);
        Controls.Add(layout);
        RefreshData();
    }

    private Control CreateMetrics()
    {
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, AppTheme.Space) };
        for (int i = 0; i < 4; i++) row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        row.Controls.Add(MetricCard("Livres", _books, AppTheme.Accent), 0, 0);
        row.Controls.Add(MetricCard("Membres", _members, Color.FromArgb(5, 150, 105)), 1, 0);
        row.Controls.Add(MetricCard("Emprunts actifs", _active, Color.FromArgb(217, 119, 6)), 2, 0);
        row.Controls.Add(MetricCard("Emprunts en retard", _late, AppTheme.Danger), 3, 0);
        return row;
    }

    private Control CreateLoanTables()
    {
        ConfigureColumns(_lateGrid, showMember: true);
        ConfigureColumns(_recentGrid, showMember: true);
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(TableSection("Emprunts en retard", _lateGrid), 0, 0);
        panel.Controls.Add(TableSection("Emprunts récents", _recentGrid), 1, 0);
        return panel;
    }

    private static Control TableSection(string title, DataGridView grid)
    {
        var section = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(0, 0, AppTheme.Space, 0) };
        section.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        section.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        section.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        section.Controls.Add(new Label { Text = title, Font = AppTheme.SmallHeadingFont, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        section.Controls.Add(grid, 0, 1);
        return section;
    }

    private void RefreshData()
    {
        if (IsDisposed) return;
        if (IsHandleCreated && InvokeRequired) { BeginInvoke(RefreshData); return; }
        _books.Text = _service.GetNombreLivres().ToString();
        _members.Text = _service.GetNombreMembres().ToString();
        _active.Text = _service.GetNombreEmpruntsEnCours().ToString();
        _late.Text = _service.GetNombreEmpruntsEnRetard().ToString();
        _lateGrid.DataSource = _service.ListerEmpruntsResume(enRetard: true, limite: 8);
        _recentGrid.DataSource = _service.ListerEmpruntsResume(enRetard: false, limite: 8);
        if (_lateGrid.Columns[nameof(EmpruntResume.DateEmprunt)] is not null) _lateGrid.Columns[nameof(EmpruntResume.DateEmprunt)]!.DefaultCellStyle.Format = "yyyy-MM-dd";
        if (_recentGrid.Columns[nameof(EmpruntResume.DateEmprunt)] is not null) _recentGrid.Columns[nameof(EmpruntResume.DateEmprunt)]!.DefaultCellStyle.Format = "yyyy-MM-dd";
        if (_lateGrid.Columns[nameof(EmpruntResume.DateRetourPrevue)] is not null) _lateGrid.Columns[nameof(EmpruntResume.DateRetourPrevue)]!.DefaultCellStyle.Format = "yyyy-MM-dd";
        if (_recentGrid.Columns[nameof(EmpruntResume.DateRetourPrevue)] is not null) _recentGrid.Columns[nameof(EmpruntResume.DateRetourPrevue)]!.DefaultCellStyle.Format = "yyyy-MM-dd";
        _lateGrid.Columns[nameof(EmpruntResume.Id)]!.Visible = false;
        _recentGrid.Columns[nameof(EmpruntResume.Id)]!.Visible = false;
        _lateGrid.Columns[nameof(EmpruntResume.DateRetour)]!.Visible = false;
        _recentGrid.Columns[nameof(EmpruntResume.DateRetour)]!.Visible = false;
        foreach (DataGridViewRow row in _lateGrid.Rows)
        {
            row.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
            row.DefaultCellStyle.ForeColor = AppTheme.Danger;
        }
    }

    private static DataGridView CreateGrid()
    {
        var grid = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = true };
        AppTheme.StyleGrid(grid);
        return grid;
    }

    private static void ConfigureColumns(DataGridView grid, bool showMember) { }

    private static Label MetricValue() => new() { Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = AppTheme.Ink, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill };

    private static Control MetricCard(string title, Label value, Color accent)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(0, 0, AppTheme.Space, 0), Padding = new Padding(16), BorderStyle = BorderStyle.FixedSingle };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        layout.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = accent, Font = AppTheme.SmallHeadingFont, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 0, 0);
        layout.Controls.Add(value, 0, 1);
        card.Controls.Add(layout);
        return card;
    }
}
