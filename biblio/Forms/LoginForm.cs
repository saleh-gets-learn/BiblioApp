using System.Drawing;
using System.Windows.Forms;
using BiblioApp.Exceptions;
using BiblioApp.Services;

namespace BiblioApp.Forms;

public class LoginForm : Form
{
    private readonly BiblioService _service;
    private readonly TextBox _login = new() { Dock = DockStyle.Fill, PlaceholderText = "Votre identifiant" };
    private readonly TextBox _password = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true, PlaceholderText = "Votre mot de passe" };
    private readonly Label _error = new() { AutoSize = true, ForeColor = AppTheme.Danger, Visible = false };

    public LoginForm(BiblioService service)
    {
        _service = service;
        Text = "BiblioApp — Connexion";
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = AppTheme.BodyFont;
        BackColor = AppTheme.Canvas;
        ClientSize = new Size(560, 470);
        MinimumSize = new Size(520, 440);
        MaximumSize = new Size(800, 700);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BuildLayout();
    }

    private void BuildLayout()
    {
        var outer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1, Padding = new Padding(28), BackColor = AppTheme.Canvas };
        outer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var card = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(32), BackColor = Color.White };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var title = new Label { Text = "Bienvenue dans BiblioApp", Font = AppTheme.HeadingFont, ForeColor = AppTheme.Ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
        var userField = Field("Identifiant", _login);
        var passwordField = Field("Mot de passe", _password);
        var submit = new Button { Text = "Se connecter", Dock = DockStyle.Fill };
        AppTheme.StyleButton(submit, primary: true);
        submit.Click += (_, _) => Authenticate();
        AcceptButton = submit;
        card.Controls.Add(title, 0, 0);
        card.Controls.Add(userField, 0, 1);
        card.Controls.Add(passwordField, 0, 2);
        card.Controls.Add(_error, 0, 3);
        card.Controls.Add(submit, 0, 4);
        card.Controls.Add(new Label { Text = "Compte initial de démonstration : admin / admin123", Dock = DockStyle.Fill, ForeColor = AppTheme.Muted, TextAlign = ContentAlignment.MiddleCenter }, 0, 5);
        outer.Controls.Add(card, 0, 0);
        Controls.Add(outer);
        AppTheme.ScaleLayoutToCurrentDpi(this);
        _login.KeyDown += SubmitOnEnter;
        _password.KeyDown += SubmitOnEnter;
    }

    private static Control Field(string caption, Control input)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 4, 0, 4) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(new Label { Text = caption, Dock = DockStyle.Fill, ForeColor = AppTheme.Muted }, 0, 0);
        input.Margin = new Padding(0, 3, 0, 3);
        layout.Controls.Add(input, 0, 1);
        return layout;
    }

    private void SubmitOnEnter(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Authenticate(); }
    }

    private void Authenticate()
    {
        try
        {
            var user = _service.Authentifier(_login.Text, _password.Text);
            _error.Visible = false;
            Hide();
            var main = new MainForm(_service, user);
            main.FormClosed += (_, _) =>
            {
                if (main.DeconnexionDemandee) { _password.Clear(); Show(); }
                else Close();
            };
            main.Show();
        }
        catch (BiblioException ex)
        {
            _error.Text = ex.Message;
            _error.Visible = true;
            _password.Focus();
            _password.SelectAll();
        }
    }
}
