using System.Data;
using System.Linq;
using BiblioApp.Exceptions;
using BiblioApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BiblioApp.Data;

public class EmpruntRepository : IRepository<Emprunt>
{
    public Emprunt? FindById(int id)
    {
        using var db = new BiblioDbContext();
        return db.Emprunts.AsNoTracking().FirstOrDefault(e => e.Id == id);
    }

    public List<Emprunt> FindAll()
    {
        using var db = new BiblioDbContext();
        return db.Emprunts.AsNoTracking().OrderByDescending(e => e.Id).ToList();
    }

    public Emprunt EmprunterAtomiquement(int livreId, int membreId, int dureeJours, int limiteMembre)
    {
        using var db = new BiblioDbContext();
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var livre = db.Livres.SingleOrDefault(l => l.Id == livreId) ?? throw new BiblioException("Livre introuvable.");
        if (!db.Membres.Any(m => m.Id == membreId)) throw new BiblioException("Membre introuvable.");

        int activeMemberLoans = db.Emprunts.Count(e => e.MembreId == membreId && e.DateRetour == null);
        if (activeMemberLoans >= limiteMembre)
            throw new BiblioException($"Ce membre a déjà atteint la limite de {limiteMembre} emprunts non rendus.");

        int activeBookLoans = db.Emprunts.Count(e => e.LivreId == livreId && e.DateRetour == null);
        if (livre.Quantite - activeBookLoans <= 0)
            throw new BiblioException($"Aucun exemplaire disponible pour \"{livre.Titre}\".");

        var today = DateTime.Today;
        var emprunt = new Emprunt { LivreId = livreId, MembreId = membreId, DateEmprunt = today, DateRetourPrevue = today.AddDays(dureeJours) };
        db.Emprunts.Add(emprunt);
        db.SaveChanges();
        transaction.Commit();
        return emprunt;
    }

    public void RetournerAtomiquement(int empruntId)
    {
        using var db = new BiblioDbContext();
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var emprunt = db.Emprunts.SingleOrDefault(e => e.Id == empruntId)
            ?? throw new BiblioException("Emprunt introuvable.");
        if (emprunt.EstRendu()) throw new BiblioException("Cet emprunt a déjà été retourné.");
        emprunt.DateRetour = DateTime.Today;
        db.SaveChanges();
        transaction.Commit();
    }

    public void ModifierEcheanceAtomiquement(int empruntId, DateTime nouvelleEcheance)
    {
        using var db = new BiblioDbContext();
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var emprunt = db.Emprunts.SingleOrDefault(e => e.Id == empruntId)
            ?? throw new BiblioException("Emprunt introuvable.");
        if (emprunt.EstRendu()) throw new BiblioException("L'échéance d'un emprunt rendu ne peut pas être modifiée.");
        if (nouvelleEcheance.Date < emprunt.DateEmprunt.Date)
            throw new BiblioException("La date d'échéance ne peut pas précéder la date d'emprunt.");
        emprunt.DateRetourPrevue = nouvelleEcheance.Date;
        db.SaveChanges();
        transaction.Commit();
    }

    public void SupprimerAtomiquement(int empruntId)
    {
        using var db = new BiblioDbContext();
        using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
        var emprunt = db.Emprunts.SingleOrDefault(e => e.Id == empruntId);
        if (emprunt is not null)
        {
            db.Emprunts.Remove(emprunt);
            db.SaveChanges();
        }
        transaction.Commit();
    }

    public Emprunt Save(Emprunt entity)
    {
        using var db = new BiblioDbContext();
        db.Emprunts.Add(entity);
        db.SaveChanges();
        return entity;
    }

    public void Update(Emprunt entity)
    {
        using var db = new BiblioDbContext();
        db.Emprunts.Update(entity);
        db.SaveChanges();
    }

    public void Delete(int id)
    {
        using var db = new BiblioDbContext();
        var entity = db.Emprunts.Find(id);
        if (entity is null) return;
        db.Emprunts.Remove(entity);
        db.SaveChanges();
    }

    public int CountActiveByMembre(int membreId)
    {
        using var db = new BiblioDbContext();
        return db.Emprunts.Count(e => e.MembreId == membreId && e.DateRetour == null);
    }

    public int CountActiveByLivre(int livreId)
    {
        using var db = new BiblioDbContext();
        return db.Emprunts.Count(e => e.LivreId == livreId && e.DateRetour == null);
    }
}
