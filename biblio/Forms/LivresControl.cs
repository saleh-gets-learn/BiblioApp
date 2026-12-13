using System.Drawing;
using System.Windows.Forms;
using BiblioApp.Exceptions;
using BiblioApp.Models;
using BiblioApp.Services;

namespace BiblioApp.Forms;

public class LivresControl : UserControl
{
    private readonly BiblioService _service;
    private readonly TextBox _search = new() { Width = 280, PlaceholderText = "Titre, auteur ou ISBN" };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false };

    public LivresControl(BiblioService service)
    {
        _service = service;
        _service.DataChanged += RefreshBooks;
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(AppTheme.Space);
        AppTheme.StyleGrid(_grid);
        BuildUi();
        RefreshBooks();
    }

    private void BuildUi()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(AppTheme.PageTitle("Catalogue des livres"), 0, 0);
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 4, 0, 4) };
        toolbar.Controls.Add(new Label { Text = "Rechercher", AutoSize = true, Margin = new Padding(0, 8, 8, 0) });
        toolbar.Controls.Add(_search);
        _search.TextChanged += (_, _) => RefreshBooks();
        toolbar.Controls.Add(Action("Ajouter un livre", true, (_, _) => EditBook(null)));
        toolbar.Controls.Add(Action("Modifier", false, (_, _) => EditSelected()));
        toolbar.Controls.Add(Action("Supprimer", false, (_, _) => DeleteSelected()));
        layout.Controls.Add(toolbar, 0, 1);
        AddColumn("Id", "ID", 50); AddColumn("Titre", "Titre", 170); AddColumn("Auteur", "Auteur", 130);
        AddColumn("Isbn", "ISBN", 100); AddColumn("Annee", "Année", 55); AddColumn("Quantite", "Exemplaires", 75); AddColumn("Disponibles", "Disponibles", 75);
        _grid.Columns["Id"]!.Visible = false;
        layout.Controls.Add(_grid, 0, 2);
        Controls.Add(layout);
    }

    private void AddColumn(string name, string title, int weight) => _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = name, HeaderText = title, DataPropertyName = name, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Automatic });

    private static Button Action(string text, bool primary, EventHandler click)
    {
        var button = new Button { Text = text };
        AppTheme.StyleButton(button, primary);
        button.Click += click;
        return button;
    }

    private void RefreshBooks()
    {
        if (IsDisposed) return;
        if (IsHandleCreated && InvokeRequired) { BeginInvoke(RefreshBooks); return; }
        _grid.Rows.Clear();
        foreach (var book in _service.RechercherLivres(_search.Text))
            _grid.Rows.Add(book.Id, book.Titre, book.Auteur, book.Isbn, book.Annee, book.Quantite, _service.GetQuantiteDisponible(book.Id));
    }

    private Livre? SelectedBook()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        var row = _grid.SelectedRows[0];
        return new Livre { Id = Convert.ToInt32(row.Cells["Id"].Value), Titre = Convert.ToString(row.Cells["Titre"].Value) ?? "", Auteur = Convert.ToString(row.Cells["Auteur"].Value) ?? "", Isbn = Convert.ToString(row.Cells["Isbn"].Value) ?? "", Annee = Convert.ToInt32(row.Cells["Annee"].Value), Quantite = Convert.ToInt32(row.Cells["Quantite"].Value) };
    }

    private void EditSelected()
    {
        var book = SelectedBook();
        if (book is null) { MessageBox.Show(this, "Sélectionnez un livre à modifier.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        EditBook(book);
    }

    private void EditBook(Livre? existing)
    {
        using var form = CreateEditor(existing is null ? "Ajouter un livre" : "Modifier un livre");
        var title = TextField(existing?.Titre ?? "");
        var author = TextField(existing?.Auteur ?? "");
        var isbn = TextField(existing?.Isbn ?? "");
        var year = TextField(existing?.Annee.ToString() ?? DateTime.Today.Year.ToString());
        var quantity = TextField(existing?.Quantite.ToString() ?? "1");
        var fields = new (string, Control)[] { ("Titre", title), ("Auteur", author), ("ISBN", isbn), ("Année", year), ("Quantité", quantity) };
        var save = AddFormFields(form, fields);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (!int.TryParse(year.Text, out int parsedYear) || !int.TryParse(quantity.Text, out int parsedQuantity)) throw new BiblioException("L'année et la quantité doivent être des nombres entiers.");
            if (existing is null) _service.AjouterLivre(new Livre { Titre = title.Text, Auteur = author.Text, Isbn = isbn.Text, Annee = parsedYear, Quantite = parsedQuantity });
            else { existing.Titre = title.Text; existing.Auteur = author.Text; existing.Isbn = isbn.Text; existing.Annee = parsedYear; existing.Quantite = parsedQuantity; _service.ModifierLivre(existing); }
            MessageBox.Show(this, "Le livre a été enregistré.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (BiblioException ex) { MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void DeleteSelected()
    {
        var book = SelectedBook();
        if (book is null) { MessageBox.Show(this, "Sélectionnez un livre à supprimer.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show(this, $"Supprimer « {book.Titre} » ?", "Confirmer la suppression", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { _service.SupprimerLivre(book.Id); MessageBox.Show(this, "Le livre a été supprimé.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (BiblioException ex) { MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    internal static Form CreateEditor(string title)
    {
        var form = new Form { Text = title, AutoScaleDimensions = new SizeF(96f, 96f), AutoScaleMode = AutoScaleMode.Dpi, Font = AppTheme.BodyFont, BackColor = AppTheme.Canvas, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(480, 260), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Padding = new Padding(18) };
        return form;
    }

    internal static TextBox TextField(string value) => new() { Text = value, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };

    internal static Button AddFormFields(Form form, (string Label, Control Input)[] fields)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = fields.Length + 1, Padding = new Padding(12) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < fields.Length; i++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            layout.Controls.Add(new Label { Text = fields[i].Label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 8, 0) }, 0, i);
            fields[i].Input.Dock = DockStyle.Fill;
            layout.Controls.Add(fields[i].Input, 1, i);
        }
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
        var save = new Button { Text = "Enregistrer", DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Annuler", DialogResult = DialogResult.Cancel };
        AppTheme.StyleButton(save, true); AppTheme.StyleButton(cancel);
        actions.Controls.Add(cancel); actions.Controls.Add(save);
        layout.Controls.Add(actions, 0, fields.Length); layout.SetColumnSpan(actions, 2);
        form.Controls.Add(layout); form.AcceptButton = save; form.CancelButton = cancel;
        AppTheme.ScaleLayoutToCurrentDpi(form);
        return save;
    }
}
