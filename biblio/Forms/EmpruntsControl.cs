using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BiblioApp.Exceptions;
using BiblioApp.Models;
using BiblioApp.Services;

namespace BiblioApp.Forms;

public class EmpruntsControl : UserControl
{
    private readonly BiblioService _service;
    private readonly TextBox _search = new() { Width = 240, PlaceholderText = "Livre ou membre" };
    private readonly CheckBox _lateOnly = new() { Text = "Retards uniquement", AutoSize = true, Margin = new Padding(4, 9, 10, 0) };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false };

    public EmpruntsControl(BiblioService service)
    {
        _service = service;
        _service.DataChanged += RefreshLoans;
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(AppTheme.Space);
        AppTheme.StyleGrid(_grid);
        BuildUi();
        RefreshLoans();
    }

    private void BuildUi()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.Controls.Add(AppTheme.PageTitle("Gestion des emprunts"), 0, 0);
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(0, 5, 0, 5) };
        toolbar.Controls.Add(new Label { Text = "Rechercher", AutoSize = true, Margin = new Padding(0, 8, 8, 0) });
        toolbar.Controls.Add(_search);
        _search.TextChanged += (_, _) => RefreshLoans();
        toolbar.Controls.Add(_lateOnly);
        _lateOnly.CheckedChanged += (_, _) => RefreshLoans();
        toolbar.Controls.Add(Action("Nouvel emprunt", true, (_, _) => CreateLoan()));
        toolbar.Controls.Add(Action("Modifier échéance", false, (_, _) => EditSelectedDueDate()));
        toolbar.Controls.Add(Action("Enregistrer le retour", false, (_, _) => ReturnSelected()));
        toolbar.Controls.Add(Action("Supprimer", false, (_, _) => DeleteSelected()));
        toolbar.Controls.Add(Action("Exporter CSV", false, async (_, _) => await ExportCsvAsync()));
        layout.Controls.Add(toolbar, 0, 1);
        AddColumn("Id", "ID", 40); AddColumn("Livre", "Livre", 150); AddColumn("Membre", "Membre", 125);
        AddColumn("DateEmprunt", "Emprunt", 75); AddColumn("DateRetourPrevue", "Échéance", 75); AddColumn("DateRetour", "Retour", 75); AddColumn("Statut", "Statut", 75);
        _grid.Columns["Id"]!.Visible = false;
        layout.Controls.Add(_grid, 0, 2);
        layout.Controls.Add(_progress, 0, 3);
        Controls.Add(layout);
    }

    private void AddColumn(string name, string title, int weight) => _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = name, HeaderText = title, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Automatic });
    private static Button Action(string text, bool primary, EventHandler click) { var button = new Button { Text = text }; AppTheme.StyleButton(button, primary); button.Click += click; return button; }

    private void RefreshLoans()
    {
        if (IsDisposed) return;
        if (IsHandleCreated && InvokeRequired) { BeginInvoke(RefreshLoans); return; }
        _grid.Rows.Clear();
        var books = _service.ListerLivres().ToDictionary(x => x.Id, x => x.Titre);
        var members = _service.ListerMembres().ToDictionary(x => x.Id, x => x.Nom);
        var search = _search.Text.Trim();
        var rows = _lateOnly.Checked ? _service.ListerEmpruntsEnRetard() : _service.ListerEmprunts();
        foreach (var loan in rows)
        {
            var book = books.GetValueOrDefault(loan.LivreId, $"Livre #{loan.LivreId}");
            var member = members.GetValueOrDefault(loan.MembreId, $"Membre #{loan.MembreId}");
            var status = loan.EstRendu() ? "Rendu" : loan.EstEnRetard() ? "En retard" : "En cours";
            if (search.Length > 0 && !book.Contains(search, StringComparison.CurrentCultureIgnoreCase) && !member.Contains(search, StringComparison.CurrentCultureIgnoreCase)) continue;
            int index = _grid.Rows.Add(loan.Id, book, member, loan.DateEmprunt.ToString("yyyy-MM-dd"), loan.DateRetourPrevue.ToString("yyyy-MM-dd"), loan.DateRetour?.ToString("yyyy-MM-dd") ?? "—", status);
            if (loan.EstEnRetard())
            {
                _grid.Rows[index].DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                _grid.Rows[index].DefaultCellStyle.ForeColor = AppTheme.Danger;
            }
        }
    }

    private void CreateLoan()
    {
        var members = _service.ListerMembres();
        var books = _service.ListerLivres();
        if (members.Count == 0 || books.Count == 0)
        {
            MessageBox.Show(this, "Ajoutez au moins un membre et un livre avant d'enregistrer un emprunt.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = LivresControl.CreateEditor("Nouvel emprunt — durée de 14 jours");
        var member = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DataSource = members };
        var book = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DataSource = books };
        LivresControl.AddFormFields(form, new (string, Control)[] { ("Membre", member), ("Livre", book) });
        if (form.ShowDialog(this) != DialogResult.OK || member.SelectedItem is not Membre selectedMember || book.SelectedItem is not Livre selectedBook) return;
        try
        {
            _service.EmprunterLivre(selectedBook.Id, selectedMember.Id);
            MessageBox.Show(this, "L'emprunt a été enregistré.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur lors de l'emprunt", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void ReturnSelected()
    {
        if (_grid.SelectedRows.Count == 0) { MessageBox.Show(this, "Sélectionnez un emprunt à retourner.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        int id = Convert.ToInt32(_grid.SelectedRows[0].Cells["Id"].Value);
        if (MessageBox.Show(this, "Confirmer l'enregistrement du retour ?", "Confirmer le retour", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            _service.RetournerLivre(id);
            MessageBox.Show(this, "Le retour a été enregistré.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur lors du retour", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void EditSelectedDueDate()
    {
        if (_grid.SelectedRows.Count == 0) { MessageBox.Show(this, "Sélectionnez un emprunt à modifier.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        var row = _grid.SelectedRows[0];
        int id = Convert.ToInt32(row.Cells["Id"].Value);
        if (!DateTime.TryParse(Convert.ToString(row.Cells["Échéance"].Value), out var currentDate)) currentDate = DateTime.Today.AddDays(BiblioService.DureeEmpruntJours);
        using var form = LivresControl.CreateEditor("Modifier l'échéance");
        var dueDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = currentDate, Dock = DockStyle.Fill };
        LivresControl.AddFormFields(form, new (string, Control)[] { ("Date d'échéance", dueDate) });
        if (form.ShowDialog(this) != DialogResult.OK) return;
        try { _service.ModifierEcheanceEmprunt(id, dueDate.Value); MessageBox.Show(this, "L'échéance a été modifiée.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void DeleteSelected()
    {
        if (_grid.SelectedRows.Count == 0) { MessageBox.Show(this, "Sélectionnez un emprunt à supprimer.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        int id = Convert.ToInt32(_grid.SelectedRows[0].Cells["Id"].Value);
        if (MessageBox.Show(this, "Supprimer cet emprunt de l'historique ?", "Confirmer la suppression", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { _service.SupprimerEmprunt(id); MessageBox.Show(this, "L'emprunt a été supprimé.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private async Task ExportCsvAsync()
    {
        using var dialog = new SaveFileDialog { Filter = "Fichiers CSV (*.csv)|*.csv", FileName = "emprunts_export.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _progress.Visible = true;
        _progress.Value = 0;
        try
        {
            await _service.ExporterEmpruntsCsvAsync(dialog.FileName, new Progress<int>(value => _progress.Value = Math.Clamp(value, 0, 100)));
            MessageBox.Show(this, $"Export terminé :\n{dialog.FileName}", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(this, $"Échec de l'export : {ex.Message}", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { _progress.Visible = false; }
    }
}
