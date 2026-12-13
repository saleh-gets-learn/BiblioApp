using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using BiblioApp.Models;
using BiblioApp.Services;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace BiblioApp.Data;

public static class DatabaseInitializer
{
    private static readonly IConfigurationRoot Configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
        .Build();

    public static string ConnectionString => Configuration.GetConnectionString("BiblioDatabase")
        ?? throw new InvalidOperationException("La chaîne de connexion BiblioDatabase est absente d'appsettings.json.");

    public static void Initialiser()
    {
        EnsureDatabaseExists();
        EnsureSchema();

        if (!string.Equals(Configuration["Database:ImportLegacySqlite"], "false", StringComparison.OrdinalIgnoreCase))
            ImporterBaseSqliteSiPresente();

        using var db = new BiblioDbContext();
        if (!db.Utilisateurs.Any())
        {
            db.Utilisateurs.Add(new Utilisateur { Login = "admin", MotDePasseHash = HashUtil.HashPassword("admin123") });
            db.SaveChanges();
        }

        if (db.Livres.Any() || db.Membres.Any()) return;

        var livres = new List<Livre>
        {
            new() { Titre = "Clean Code", Auteur = "Robert C. Martin", Isbn = "978-0132350884", Annee = 2008, Quantite = 3 },
            new() { Titre = "Effective Java", Auteur = "Joshua Bloch", Isbn = "978-0134685991", Annee = 2018, Quantite = 2 },
            new() { Titre = "Design Patterns", Auteur = "Erich Gamma", Isbn = "978-0201633610", Annee = 1994, Quantite = 2 },
            new() { Titre = "Le Petit Prince", Auteur = "Antoine de Saint-Exupéry", Isbn = "978-2070612758", Annee = 1943, Quantite = 4 },
            new() { Titre = "1984", Auteur = "George Orwell", Isbn = "978-0451524935", Annee = 1949, Quantite = 3 },
            new() { Titre = "L'Étranger", Auteur = "Albert Camus", Isbn = "978-2070360024", Annee = 1942, Quantite = 2 },
            new() { Titre = "Introduction to Algorithms", Auteur = "Thomas H. Cormen", Isbn = "978-0262046305", Annee = 2022, Quantite = 2 },
            new() { Titre = "Les Misérables", Auteur = "Victor Hugo", Isbn = "978-2253096344", Annee = 1862, Quantite = 3 },
            new() { Titre = "Head First Java", Auteur = "Kathy Sierra", Isbn = "978-1491910771", Annee = 2022, Quantite = 2 },
            new() { Titre = "Dune", Auteur = "Frank Herbert", Isbn = "978-0441172719", Annee = 1965, Quantite = 2 }
        };
        var membres = new List<Membre>
        {
            new() { Nom = "Salma El Amrani", Email = "salma.elamrani@emsi.ma", Telephone = "0612345678" },
            new() { Nom = "Youssef Bennani", Email = "youssef.bennani@emsi.ma", Telephone = "0623456789" },
            new() { Nom = "Kenza Tazi", Email = "kenza.tazi@emsi.ma", Telephone = "0634567890" },
            new() { Nom = "Omar Chraibi", Email = "omar.chraibi@emsi.ma", Telephone = "0645678901" },
            new() { Nom = "Amina Idrissi", Email = "amina.idrissi@emsi.ma", Telephone = "0656789012" }
        };
        db.Livres.AddRange(livres);
        db.Membres.AddRange(membres);
        db.SaveChanges();

        var today = DateTime.Today;
        db.Emprunts.AddRange(
            new Emprunt { LivreId = livres[0].Id, MembreId = membres[0].Id, DateEmprunt = today.AddDays(-20), DateRetourPrevue = today.AddDays(-6) },
            new Emprunt { LivreId = livres[1].Id, MembreId = membres[1].Id, DateEmprunt = today.AddDays(-5), DateRetourPrevue = today.AddDays(9) },
            new Emprunt { LivreId = livres[3].Id, MembreId = membres[2].Id, DateEmprunt = today.AddDays(-2), DateRetourPrevue = today.AddDays(12) },
            new Emprunt { LivreId = livres[4].Id, MembreId = membres[0].Id, DateEmprunt = today.AddDays(-18), DateRetourPrevue = today.AddDays(-4), DateRetour = today.AddDays(-5) });
        db.SaveChanges();
    }

    private static void EnsureDatabaseExists()
    {
        var target = new SqlConnectionStringBuilder(ConnectionString);
        if (string.IsNullOrWhiteSpace(target.InitialCatalog))
            throw new InvalidOperationException("La chaîne BiblioDatabase doit définir Database/Initial Catalog.");
        var master = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = "master" };
        using var connection = new SqlConnection(master.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "IF DB_ID(@databaseName) IS NULL BEGIN DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE ' + QUOTENAME(@databaseName); EXEC sys.sp_executesql @sql; END";
        command.Parameters.Add("@databaseName", SqlDbType.NVarChar, 128).Value = target.InitialCatalog;
        command.ExecuteNonQuery();
    }

    private static void EnsureSchema()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql");
        if (!File.Exists(path)) throw new FileNotFoundException("Le script SQL de création est introuvable.", path);
        var script = File.ReadAllText(path);
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();
        foreach (var batch in System.Text.RegularExpressions.Regex.Split(script, @"(?im)^\s*GO\s*$"))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            using var command = new SqlCommand(batch, connection);
            command.ExecuteNonQuery();
        }
    }

    private static void ImporterBaseSqliteSiPresente()
    {
        var localPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BiblioApp", "biblio.db");
        var candidates = new[] { localPath, Path.Combine(Environment.CurrentDirectory, "biblio.db"), Path.Combine(AppContext.BaseDirectory, "biblio.db") };
        var sourcePath = candidates.FirstOrDefault(File.Exists);
        if (sourcePath is null) return;

        var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(sourcePath)));
        using var destination = new SqlConnection(ConnectionString);
        destination.Open();
        using var transaction = destination.BeginTransaction(IsolationLevel.Serializable);
        using (var check = new SqlCommand("SELECT COUNT(1) FROM dbo.LegacyImport WHERE source_sha256 = @hash", destination, transaction))
        {
            check.Parameters.Add("@hash", SqlDbType.Char, 64).Value = hash;
            if (Convert.ToInt32(check.ExecuteScalar(), CultureInfo.InvariantCulture) != 0) { transaction.Commit(); return; }
        }

        var sourceBuilder = new SqliteConnectionStringBuilder { DataSource = sourcePath, Mode = SqliteOpenMode.ReadOnly };
        using var source = new SqliteConnection(sourceBuilder.ConnectionString);
        source.Open();
        ImportTable(source, destination, transaction, "SELECT id, titre, auteur, isbn, annee, quantite FROM Livre ORDER BY id",
            "dbo.Livre", "id,titre,auteur,isbn,annee,quantite", "@id,@titre,@auteur,@isbn,@annee,@quantite", (r, c) =>
            {
                c.Parameters.Add("@id", SqlDbType.Int).Value = r.GetInt32(0);
                c.Parameters.Add("@titre", SqlDbType.NVarChar, 250).Value = r.GetString(1);
                c.Parameters.Add("@auteur", SqlDbType.NVarChar, 200).Value = r.GetString(2);
                c.Parameters.Add("@isbn", SqlDbType.NVarChar, 32).Value = r.GetString(3);
                c.Parameters.Add("@annee", SqlDbType.Int).Value = r.GetInt32(4);
                c.Parameters.Add("@quantite", SqlDbType.Int).Value = r.GetInt32(5);
            });
        ImportTable(source, destination, transaction, "SELECT id, nom, email, telephone FROM Membre ORDER BY id",
            "dbo.Membre", "id,nom,email,telephone", "@id,@nom,@email,@telephone", (r, c) =>
            {
                c.Parameters.Add("@id", SqlDbType.Int).Value = r.GetInt32(0);
                c.Parameters.Add("@nom", SqlDbType.NVarChar, 200).Value = r.GetString(1);
                c.Parameters.Add("@email", SqlDbType.NVarChar, 320).Value = r.GetString(2);
                c.Parameters.Add("@telephone", SqlDbType.NVarChar, 40).Value = r.GetString(3);
            });
        ImportTable(source, destination, transaction, "SELECT id, login, mot_de_passe_hash FROM Utilisateur ORDER BY id",
            "dbo.Utilisateur", "id,login,mot_de_passe_hash", "@id,@login,@hash", (r, c) =>
            {
                c.Parameters.Add("@id", SqlDbType.Int).Value = r.GetInt32(0);
                c.Parameters.Add("@login", SqlDbType.NVarChar, 100).Value = r.GetString(1);
                c.Parameters.Add("@hash", SqlDbType.NVarChar, 256).Value = r.GetString(2);
            });
        ImportTable(source, destination, transaction, "SELECT id, livre_id, membre_id, date_emprunt, date_retour_prevue, date_retour FROM Emprunt ORDER BY id",
            "dbo.Emprunt", "id,livre_id,membre_id,date_emprunt,date_retour_prevue,date_retour", "@id,@livre,@membre,@emprunt,@prevue,@retour", (r, c) =>
            {
                c.Parameters.Add("@id", SqlDbType.Int).Value = r.GetInt32(0);
                c.Parameters.Add("@livre", SqlDbType.Int).Value = r.GetInt32(1);
                c.Parameters.Add("@membre", SqlDbType.Int).Value = r.GetInt32(2);
                c.Parameters.Add("@emprunt", SqlDbType.DateTime2).Value = ParseLegacyDate(r.GetValue(3));
                c.Parameters.Add("@prevue", SqlDbType.DateTime2).Value = ParseLegacyDate(r.GetValue(4));
                c.Parameters.Add("@retour", SqlDbType.DateTime2).Value = r.IsDBNull(5) ? DBNull.Value : ParseLegacyDate(r.GetValue(5));
            });
        using (var mark = new SqlCommand("INSERT INTO dbo.LegacyImport(source_sha256, source_path) VALUES(@hash, @path)", destination, transaction))
        {
            mark.Parameters.Add("@hash", SqlDbType.Char, 64).Value = hash;
            mark.Parameters.Add("@path", SqlDbType.NVarChar, 1000).Value = sourcePath;
            mark.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static void ImportTable(SqliteConnection source, SqlConnection target, SqlTransaction transaction,
        string selectSql, string table, string columns, string values, Action<SqliteDataReader, SqlCommand> addParameters)
    {
        using var setIdentity = new SqlCommand($"SET IDENTITY_INSERT {table} ON", target, transaction);
        setIdentity.ExecuteNonQuery();
        try
        {
            using var select = new SqliteCommand(selectSql, source);
            using var read = select.ExecuteReader();
            using var insert = new SqlCommand($"INSERT INTO {table} ({columns}) VALUES ({values})", target, transaction);
            while (read.Read())
            {
                insert.Parameters.Clear();
                addParameters(read, insert);
                insert.ExecuteNonQuery();
            }
        }
        finally
        {
            using var reset = new SqlCommand($"SET IDENTITY_INSERT {table} OFF", target, transaction);
            reset.ExecuteNonQuery();
        }
    }

    private static DateTime ParseLegacyDate(object value) => DateTime.ParseExact(
        Convert.ToString(value, CultureInfo.InvariantCulture)!, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None);
}
