using System.Collections.Generic;
using System.Linq;
using BiblioApp.Exceptions;
using BiblioApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BiblioApp.Data;

public class MembreRepository : IRepository<Membre>
{
    public Membre? FindById(int id)
    {
        using var db = new BiblioDbContext();
        return db.Membres.AsNoTracking().FirstOrDefault(m => m.Id == id);
    }

    public List<Membre> FindAll()
    {
        using var db = new BiblioDbContext();
        return db.Membres.AsNoTracking().OrderBy(m => m.Nom).ToList();
    }

    public Membre Save(Membre entity)
    {
        using var db = new BiblioDbContext();
        try
        {
            db.Membres.Add(entity);
            db.SaveChanges();
            return entity;
        }
        catch (DbUpdateException)
        {
            throw new BiblioException("Un membre avec cet email existe déjà.");
        }
    }

    public void Update(Membre entity)
    {
        using var db = new BiblioDbContext();
        try
        {
            db.Membres.Update(entity);
            db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            throw new BiblioException("Un autre membre utilise déjà cet email.");
        }
    }

    public void Delete(int id)
    {
        using var db = new BiblioDbContext();
        var entity = db.Membres.Find(id);
        if (entity == null) return;
        try
        {
            db.Membres.Remove(entity);
            db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            throw new BiblioException("Impossible de supprimer ce membre car il possède des emprunts.");
        }
    }
}
