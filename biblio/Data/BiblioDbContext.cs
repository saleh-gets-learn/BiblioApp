using BiblioApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BiblioApp.Data;

public class BiblioDbContext : DbContext
{
    public DbSet<Livre> Livres => Set<Livre>();
    public DbSet<Membre> Membres => Set<Membre>();
    public DbSet<Emprunt> Emprunts => Set<Emprunt>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(DatabaseInitializer.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Livre>(entity =>
        {
            entity.ToTable("Livre", "dbo");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Titre).HasColumnName("titre").HasMaxLength(250).IsRequired();
            entity.Property(x => x.Auteur).HasColumnName("auteur").HasMaxLength(200).IsRequired();
            entity.Property(x => x.Isbn).HasColumnName("isbn").HasMaxLength(32).IsRequired();
            entity.Property(x => x.Annee).HasColumnName("annee");
            entity.Property(x => x.Quantite).HasColumnName("quantite");
            entity.HasIndex(x => x.Isbn).IsUnique();
        });

        modelBuilder.Entity<Membre>(entity =>
        {
            entity.ToTable("Membre", "dbo");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Nom).HasColumnName("nom").HasMaxLength(200).IsRequired();
            entity.Property(x => x.Email).HasColumnName("email").HasMaxLength(320).IsRequired();
            entity.Property(x => x.Telephone).HasColumnName("telephone").HasMaxLength(40).IsRequired();
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Utilisateur>(entity =>
        {
            entity.ToTable("Utilisateur", "dbo");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.Login).HasColumnName("login").HasMaxLength(100).IsRequired();
            entity.Property(x => x.MotDePasseHash).HasColumnName("mot_de_passe_hash").HasMaxLength(256).IsRequired();
            entity.HasIndex(x => x.Login).IsUnique();
        });

        modelBuilder.Entity<Emprunt>(entity =>
        {
            entity.ToTable("Emprunt", "dbo");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id");
            entity.Property(x => x.LivreId).HasColumnName("livre_id");
            entity.Property(x => x.MembreId).HasColumnName("membre_id");
            entity.Property(x => x.DateEmprunt).HasColumnName("date_emprunt").HasColumnType("datetime2(0)");
            entity.Property(x => x.DateRetourPrevue).HasColumnName("date_retour_prevue").HasColumnType("datetime2(0)");
            entity.Property(x => x.DateRetour).HasColumnName("date_retour").HasColumnType("datetime2(0)");
            entity.HasOne<Livre>().WithMany().HasForeignKey(x => x.LivreId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Membre>().WithMany().HasForeignKey(x => x.MembreId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.LivreId, x.DateRetour });
            entity.HasIndex(x => new { x.MembreId, x.DateRetour });
            entity.HasIndex(x => x.DateRetourPrevue);
        });
    }
}
