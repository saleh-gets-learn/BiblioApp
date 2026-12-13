using System.Collections.Generic;
using System.Linq;
using BiblioApp.Exceptions;
using BiblioApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BiblioApp.Data;

public class LivreRepository : IRepository<Livre>
{
    public Livre? FindById(int id)
    {
        using var db = new BiblioDbContext();
        return db.Livres.AsNoTracking().FirstOrDefault(l => l.Id == id);
    }

    public List<Livre> FindAll()
    {
        using var db = new BiblioDbContext();
        return db.Livres.AsNoTracking().OrderBy(l => l.Titre).ToList();
    }

    public Livre Save(Livre entity)
    {
        using var db = new BiblioDbContext();
        try
        {
            db.Livres.Add(entity);
            db.SaveChanges();
            return entity;
        }
        catch (DbUpdateException)
        {
            throw new BiblioException("Un livre avec cet ISBN existe déjà.");
        }
    }

    public void Update(Livre entity)
    {
        using var db = new BiblioDbContext();
        try
        {
            db.Livres.Update(entity);
            db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            throw new BiblioException("Un autre livre possède déjà cet ISBN.");
        }
    }

    public void Delete(int id)
    {
        using var db = new BiblioDbContext();
        var entity = db.Livres.Find(id);
        if (entity == null) return;
        try
        {
            db.Livres.Remove(entity);
            db.SaveChanges();
        }
        catch (DbUpdateException)
        {
            throw new BiblioException("Impossible de supprimer ce livre car il est référencé par des emprunts.");
        }
    }
}
