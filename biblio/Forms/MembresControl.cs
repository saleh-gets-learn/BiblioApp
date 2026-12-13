using System.Windows.Forms;
using BiblioApp.Exceptions;
using BiblioApp.Models;
using BiblioApp.Services;

namespace BiblioApp.Forms;

public class MembresControl : UserControl
{
    private readonly BiblioService _service;
    private readonly TextBox _search = new() { Width = 280, PlaceholderText = "Nom ou adresse e-mail" };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, AutoGenerateColumns = false };

    public MembresControl(BiblioService service)
    {
        _service = service;
        _service.DataChanged += RefreshMembers;
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(AppTheme.Space);
        AppTheme.StyleGrid(_grid);
        BuildUi();
        RefreshMembers();
    }

    private void BuildUi()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(AppTheme.PageTitle("Gestion des membres"), 0, 0);
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(0, 4, 0, 4) };
        toolbar.Controls.Add(new Label { Text = "Rechercher", AutoSize = true, Margin = new Padding(0, 8, 8, 0) });
        toolbar.Controls.Add(_search);
        _search.TextChanged += (_, _) => RefreshMembers();
        toolbar.Controls.Add(Action("Ajouter un membre", true, (_, _) => EditMember(null)));
        toolbar.Controls.Add(Action("Modifier", false, (_, _) => EditSelected()));
        toolbar.Controls.Add(Action("Supprimer", false, (_, _) => DeleteSelected()));
        layout.Controls.Add(toolbar, 0, 1);
        AddColumn("Id", "ID", 50); AddColumn("Nom", "Nom", 120); AddColumn("Email", "Adresse e-mail", 180); AddColumn("Telephone", "Téléphone", 100);
        _grid.Columns["Id"]!.Visible = false;
        layout.Controls.Add(_grid, 0, 2);
        Controls.Add(layout);
    }

    private void AddColumn(string name, string title, int weight) => _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = name, HeaderText = title, DataPropertyName = name, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Automatic });
    private static Button Action(string text, bool primary, EventHandler click) { var button = new Button { Text = text }; AppTheme.StyleButton(button, primary); button.Click += click; return button; }

    private void RefreshMembers()
    {
        if (IsDisposed) return;
        if (IsHandleCreated && InvokeRequired) { BeginInvoke(RefreshMembers); return; }
        _grid.Rows.Clear();
        foreach (var member in _service.RechercherMembres(_search.Text)) _grid.Rows.Add(member.Id, member.Nom, member.Email, member.Telephone);
    }

    private Membre? SelectedMember()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        var row = _grid.SelectedRows[0];
        return new Membre { Id = Convert.ToInt32(row.Cells["Id"].Value), Nom = Convert.ToString(row.Cells["Nom"].Value) ?? "", Email = Convert.ToString(row.Cells["Email"].Value) ?? "", Telephone = Convert.ToString(row.Cells["Telephone"].Value) ?? "" };
    }

    private void EditSelected()
    {
        var member = SelectedMember();
        if (member is null) { MessageBox.Show(this, "Sélectionnez un membre à modifier.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        EditMember(member);
    }

    private void EditMember(Membre? existing)
    {
        using var form = LivresControl.CreateEditor(existing is null ? "Ajouter un membre" : "Modifier un membre");
        var name = LivresControl.TextField(existing?.Nom ?? "");
        var email = LivresControl.TextField(existing?.Email ?? "");
        var phone = LivresControl.TextField(existing?.Telephone ?? "");
        LivresControl.AddFormFields(form, new (string, Control)[] { ("Nom", name), ("Adresse e-mail", email), ("Téléphone", phone) });
        if (form.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (existing is null) _service.AjouterMembre(new Membre { Nom = name.Text, Email = email.Text, Telephone = phone.Text });
            else { existing.Nom = name.Text; existing.Email = email.Text; existing.Telephone = phone.Text; _service.ModifierMembre(existing); }
            MessageBox.Show(this, "Le membre a été enregistré.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (BiblioException ex) { MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void DeleteSelected()
    {
        var member = SelectedMember();
        if (member is null) { MessageBox.Show(this, "Sélectionnez un membre à supprimer.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
        if (MessageBox.Show(this, $"Supprimer « {member.Nom} » ?", "Confirmer la suppression", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { _service.SupprimerMembre(member.Id); MessageBox.Show(this, "Le membre a été supprimé.", "Opération réussie", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (BiblioException ex) { MessageBox.Show(this, ex.Message, "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
