using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BiblioApp.Data;
using BiblioApp.Exceptions;
using BiblioApp.Models;

namespace BiblioApp.Services;

/// <summary>
/// Couche service métier C# (LINQ, règles métier identiques à Java, async/await pour l'export CSV).
/// </summary>
public class BiblioService
{
    public const int MaxEmpruntsParMembre = 3;
    public const int DureeEmpruntJours = 14;

    private readonly LivreRepository _livreRepo = new();
    private readonly MembreRepository _membreRepo = new();
    private readonly EmpruntRepository _empruntRepo = new();
    private readonly UtilisateurRepository _userRepo = new();

    // Équivalent C# du pattern Observer : événement déclenché après chaque modification
    public event Action? DataChanged;

    private void NotifierChangement() => DataChanged?.Invoke();

    // =========================================================================
    // Authentification
    // =========================================================================

    public Utilisateur Authentifier(string login, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(motDePasse))
            throw new BiblioException("Veuillez saisir votre identifiant et votre mot de passe.");

        var user = _userRepo.FindByLogin(login.Trim())
            ?? throw new BiblioException("Identifiant ou mot de passe incorrect.");

        if (!HashUtil.VerifyPassword(motDePasse, user.MotDePasseHash, out bool needsUpgrade))
            throw new BiblioException("Identifiant ou mot de passe incorrect.");

        if (needsUpgrade)
        {
            user.MotDePasseHash = HashUtil.HashPassword(motDePasse);
            _userRepo.MettreAJourMotDePasse(user.Id, user.MotDePasseHash);
        }

        return user;
    }

    // =========================================================================
    // Statistiques Tableau de bord (LINQ)
    // =========================================================================

    public int GetNombreLivres() => _livreRepo.FindAll().Count;

    public int GetNombreMembres() => _membreRepo.FindAll().Count;

    public int GetNombreEmpruntsEnCours() =>
        _empruntRepo.FindAll().Count(e => !e.EstRendu());

    public int GetNombreEmpruntsEnRetard() =>
        _empruntRepo.FindAll().Count(e => e.EstEnRetard());

    // =========================================================================
    // Gestion des Livres
    // =========================================================================

    public List<Livre> ListerLivres() => _livreRepo.FindAll();

    public List<Livre> RechercherLivres(string requete)
    {
        var tous = ListerLivres();
        if (string.IsNullOrWhiteSpace(requete)) return tous;

        string q = requete.Trim().ToLowerInvariant();
        return tous
            .Where(l => l.Titre.ToLowerInvariant().Contains(q)
                     || l.Auteur.ToLowerInvariant().Contains(q)
                     || l.Isbn.ToLowerInvariant().Contains(q))
            .ToList();
    }

    public int GetQuantiteDisponible(int livreId)
    {
        var livre = _livreRepo.FindById(livreId)
            ?? throw new BiblioException("Livre introuvable.");
        int actifs = _empruntRepo.CountActiveByLivre(livreId);
        return Math.Max(0, livre.Quantite - actifs);
    }

    public Livre AjouterLivre(Livre livre)
    {
        ValidationUtil.ValiderLivre(livre);
        livre.Titre = livre.Titre.Trim();
        livre.Auteur = livre.Auteur.Trim();
        livre.Isbn = livre.Isbn.Trim();
        var saved = _livreRepo.Save(livre);
        NotifierChangement();
        return saved;
    }

    public void ModifierLivre(Livre livre)
    {
        ValidationUtil.ValiderLivre(livre);
        int actifs = _empruntRepo.CountActiveByLivre(livre.Id);
        if (livre.Quantite < actifs)
            throw new BiblioException($"La quantité ne peut pas être inférieure aux emprunts en cours ({actifs}).");

        livre.Titre = livre.Titre.Trim();
        livre.Auteur = livre.Auteur.Trim();
        livre.Isbn = livre.Isbn.Trim();
        _livreRepo.Update(livre);
        NotifierChangement();
    }

    public void SupprimerLivre(int id)
    {
        if (_empruntRepo.CountActiveByLivre(id) > 0)
            throw new BiblioException("Impossible de supprimer un livre ayant des emprunts en cours.");

        _livreRepo.Delete(id);
        NotifierChangement();
    }

    // =========================================================================
    // Gestion des Membres
    // =========================================================================

    public List<Membre> ListerMembres() => _membreRepo.FindAll();

    public List<Membre> RechercherMembres(string requete)
    {
        var tous = ListerMembres();
        if (string.IsNullOrWhiteSpace(requete)) return tous;

        string q = requete.Trim().ToLowerInvariant();
        return tous
            .Where(m => m.Nom.ToLowerInvariant().Contains(q)
                     || m.Email.ToLowerInvariant().Contains(q))
            .ToList();
    }

    public Membre AjouterMembre(Membre membre)
    {
        ValidationUtil.ValiderMembre(membre);
        membre.Nom = membre.Nom.Trim();
        membre.Email = membre.Email.Trim();
        membre.Telephone = (membre.Telephone ?? string.Empty).Trim();
        var saved = _membreRepo.Save(membre);
        NotifierChangement();
        return saved;
    }

    public void ModifierMembre(Membre membre)
    {
        ValidationUtil.ValiderMembre(membre);
        membre.Nom = membre.Nom.Trim();
        membre.Email = membre.Email.Trim();
        membre.Telephone = (membre.Telephone ?? string.Empty).Trim();
        _membreRepo.Update(membre);
        NotifierChangement();
    }

    public void SupprimerMembre(int id)
    {
        if (_empruntRepo.CountActiveByMembre(id) > 0)
            throw new BiblioException("Impossible de supprimer un membre ayant des emprunts en cours.");

        _membreRepo.Delete(id);
        NotifierChangement();
    }

    // =========================================================================
    // Gestion des Emprunts
    // =========================================================================

    public List<Emprunt> ListerEmprunts() => _empruntRepo.FindAll();

    public List<Emprunt> ListerEmpruntsEnRetard() =>
        _empruntRepo.FindAll().Where(e => e.EstEnRetard()).ToList();

    public List<EmpruntResume> ListerEmpruntsResume(bool enRetard, int limite)
    {
        var livres = _livreRepo.FindAll().ToDictionary(l => l.Id, l => l.Titre);
        var membres = _membreRepo.FindAll().ToDictionary(m => m.Id, m => m.Nom);
        var emprunts = _empruntRepo.FindAll()
            .Where(e => !enRetard || e.EstEnRetard())
            .OrderByDescending(e => e.DateEmprunt)
            .Take(limite);
        return emprunts.Select(e => new EmpruntResume
        {
            Id = e.Id,
            Livre = livres.GetValueOrDefault(e.LivreId, $"Livre #{e.LivreId}"),
            Membre = membres.GetValueOrDefault(e.MembreId, $"Membre #{e.MembreId}"),
            DateEmprunt = e.DateEmprunt,
            DateRetourPrevue = e.DateRetourPrevue,
            DateRetour = e.DateRetour,
            Statut = e.EstRendu() ? "Rendu" : e.EstEnRetard() ? "En retard" : "En cours"
        }).ToList();
    }

    public Emprunt EmprunterLivre(int livreId, int membreId)
    {
        var saved = _empruntRepo.EmprunterAtomiquement(livreId, membreId, DureeEmpruntJours, MaxEmpruntsParMembre);
        NotifierChangement();
        return saved;
    }

    public void RetournerLivre(int empruntId)
    {
        _empruntRepo.RetournerAtomiquement(empruntId);
        NotifierChangement();
    }

    public void ModifierEcheanceEmprunt(int empruntId, DateTime echeance)
    {
        _empruntRepo.ModifierEcheanceAtomiquement(empruntId, echeance);
        NotifierChangement();
    }

    public void SupprimerEmprunt(int empruntId)
    {
        _empruntRepo.SupprimerAtomiquement(empruntId);
        NotifierChangement();
    }

    // =========================================================================
    // Export CSV asynchrone (async / await)
    // =========================================================================

    public async Task ExporterEmpruntsCsvAsync(string filePath, IProgress<int>? progress = null)
    {
        var emprunts = await Task.Run(() => _empruntRepo.FindAll());
        var titres = await Task.Run(() => _livreRepo.FindAll().ToDictionary(l => l.Id, l => l.Titre));
        var noms = await Task.Run(() => _membreRepo.FindAll().ToDictionary(m => m.Id, m => m.Nom));

        using var writer = new StreamWriter(filePath, false, Encoding.UTF8);
        await writer.WriteLineAsync("ID;Livre;Membre;DateEmprunt;DateRetourPrevue;DateRetour;Statut");

        int total = Math.Max(1, emprunts.Count);
        for (int i = 0; i < emprunts.Count; i++)
        {
            var e = emprunts[i];
            string titre = titres.GetValueOrDefault(e.LivreId, $"Livre #{e.LivreId}");
            string nom = noms.GetValueOrDefault(e.MembreId, $"Membre #{e.MembreId}");
            string statut = e.EstRendu() ? "Rendu" : (e.EstEnRetard() ? "En retard" : "En cours");

            string line = $"{e.Id};{EscapeCsv(titre)};{EscapeCsv(nom)};{e.DateEmprunt:yyyy-MM-dd};{e.DateRetourPrevue:yyyy-MM-dd};{e.DateRetour?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? ""};{statut}";
            await writer.WriteLineAsync(line);

            progress?.Report((int)(((i + 1) * 100.0) / total));
            await Task.Delay(30);
        }

        if (emprunts.Count == 0)
            progress?.Report(100);
    }

    private static string EscapeCsv(string val) => $"\"{val.Replace("\"", "\"\"")}\"";
}
