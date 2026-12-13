using System.Drawing;
using System.Windows.Forms;
using BiblioApp.Models;
using BiblioApp.Services;

namespace BiblioApp.Forms;

public class MainForm : Form
{
    public bool DeconnexionDemandee { get; private set; }
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Padding = new Padding(28) };
    private readonly Dictionary<string, Control> _pages;
    private Button? _selectedButton;

    public MainForm(BiblioService service, Utilisateur utilisateur)
    {
        Text = "BiblioApp — Gestion de bibliothèque";
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(800, 520);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1320, 850);
        WindowState = FormWindowState.Maximized;
        BackColor = AppTheme.Canvas;
        Font = AppTheme.BodyFont;

        _pages = new Dictionary<string, Control>
        {
            ["Tableau de bord"] = new DashboardControl(service),
            ["Livres"] = new LivresControl(service),
            ["Membres"] = new MembresControl(service),
            ["Emprunts"] = new EmpruntsControl(service)
        };

        var sidebar = BuildSidebar(utilisateur, service);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AppTheme.SidebarWidth));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(sidebar, 0, 0);
        layout.Controls.Add(_content, 1, 0);
        foreach (var page in _pages.Values)
        {
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            _content.Controls.Add(page);
        }
        Controls.Add(layout);
        ShowPage("Tableau de bord");
        AppTheme.ScaleLayoutToCurrentDpi(this);
        WindowState = FormWindowState.Maximized;
    }

    private Control BuildSidebar(Utilisateur utilisateur, BiblioService service)
    {
        var sidebar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            BackColor = AppTheme.Sidebar, Padding = new Padding(16, 18, 16, 18), Margin = Padding.Empty
        };
        sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));

        var brand = new Label { Text = "BiblioApp\nGestion de bibliothèque", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 14, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = AppTheme.Sidebar, Padding = new Padding(0, 8, 0, 0) };
        foreach (var name in _pages.Keys)
        {
            var button = new Button { Text = name, Width = AppTheme.SidebarWidth - 40, Height = 48, TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(220, 226, 236), BackColor = AppTheme.Sidebar, Font = AppTheme.BodyFont, Cursor = Cursors.Hand, Margin = new Padding(0, 2, 0, 6), Padding = new Padding(12, 0, 0, 0) };
            button.FlatAppearance.BorderSize = 0;
            if (name == "Tableau de bord") { button.BackColor = AppTheme.Accent; button.ForeColor = Color.White; }
            button.Click += (_, _) => ShowPage(name, button);
            nav.Controls.Add(button);
            if (name == "Tableau de bord") _selectedButton = button;
        }

        var account = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = AppTheme.Sidebar, Padding = new Padding(0, 8, 0, 0) };
        account.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        account.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        account.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        account.Controls.Add(new Label { Text = $"Connecté : {utilisateur.Login}", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(203, 213, 225), AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        var logout = new Button { Text = "Déconnexion", Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Color.FromArgb(153, 27, 27), Margin = new Padding(0, 8, 0, 0), Cursor = Cursors.Hand };
        logout.FlatAppearance.BorderSize = 0;
        logout.Click += (_, _) => { DeconnexionDemandee = true; Close(); };
        account.Controls.Add(logout, 0, 1);

        sidebar.Controls.Add(brand, 0, 0);
        sidebar.Controls.Add(nav, 0, 1);
        sidebar.Controls.Add(account, 0, 2);
        return sidebar;
    }

    private void ShowPage(string name, Button? button = null)
    {
        if (button is not null)
        {
            if (_selectedButton is not null) { _selectedButton.BackColor = AppTheme.Sidebar; _selectedButton.ForeColor = Color.FromArgb(220, 226, 236); }
            _selectedButton = button;
            button.BackColor = AppTheme.Accent;
            button.ForeColor = Color.White;
        }
        foreach (var entry in _pages) entry.Value.Visible = entry.Key == name;
    }
}
