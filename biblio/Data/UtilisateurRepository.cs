using System.Linq;
using BiblioApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BiblioApp.Data;

public class UtilisateurRepository
{
    public Utilisateur? FindByLogin(string login)
    {
        using var db = new BiblioDbContext();
        return db.Utilisateurs.AsNoTracking().FirstOrDefault(u => u.Login == login);
    }

    public void MettreAJourMotDePasse(int id, string hash)
    {
        using var db = new BiblioDbContext();
        var utilisateur = db.Utilisateurs.Find(id);
        if (utilisateur is null) return;
        utilisateur.MotDePasseHash = hash;
        db.SaveChanges();
    }
}
