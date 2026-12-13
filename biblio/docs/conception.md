# Dossier de conception — BiblioApp

| Document | Valeur |
|---|---|
| Version | 1.1 |
| Date | 13 décembre 2026 |
| Plateforme | Windows Forms sur .NET 8 |
| Persistance | SQL Server LocalDB via EF Core 8 |

## 1. Architecture logicielle

Le code est réparti en couches afin de séparer l'affichage des règles de gestion et de la persistance.

```text
Forms (Windows Forms)
        │ appels métier / événements DataChanged
        ▼
Services (validation, règles de prêt, export, hachage)
        │ opérations de dépôt
        ▼
Data (repositories, initialisation, import historique)
        │ Entity Framework Core 8
        ▼
SQL Server LocalDB — BiblioDB
```

| Dossier | Rôle | Éléments principaux |
|---|---|---|
| `Forms/` | Connexion, navigation, tableau de bord et écrans métier | `LoginForm`, `MainForm`, contrôles de pages, `AppTheme` |
| `Models/` | Entités et objet de synthèse pour les listes | `Livre`, `Membre`, `Emprunt`, `Utilisateur`, `EmpruntResume` |
| `Services/` | Règles de gestion, validation, authentification et export | `BiblioService`, `ValidationUtil`, `HashUtil` |
| `Data/` | Contexte EF Core, dépôts, schéma et initialisation | `BiblioDbContext`, repositories, `DatabaseInitializer`, `schema.sql` |
| `Exceptions/` | Erreurs présentées comme erreurs métier | `BiblioException` |
| `docs/` | Spécification, rapport, conception et diagrammes | Markdown, SQL et PlantUML |
| `screenshots/` | Illustrations de l'application et emplacements pour les vues restantes | PNG et fichiers d'aide facultatifs |

Les repositories isolent les opérations de lecture et d'écriture. `BiblioService` valide les entrées et signale les mises à jour par `DataChanged`, ce qui permet aux pages visibles de rafraîchir leurs données.

## 2. Interface

`MainForm` conserve les pages de tableau de bord, de catalogue, de membres et d'emprunts et les affiche depuis une barre latérale. Les pages utilisent des panneaux de mise en page WinForms, des grilles triables et une classe partagée `AppTheme` pour les couleurs, polices Segoe UI et styles de grille. Le projet cible `PerMonitorV2`; les formulaires utilisent `AutoScaleMode.Dpi`.

La page du tableau de bord présente quatre indicateurs et deux listes de synthèse. Les vues de gestion regroupent recherche, actions et grille. Les formulaires d'édition vérifient leurs valeurs et les suppressions sont confirmées. Les retards sont colorés en rouge.

## 3. Modèle de données

| Table | Colonnes principales | Contraintes |
|---|---|---|
| `dbo.Livre` | `id INT IDENTITY`, `titre NVARCHAR(250)`, `auteur NVARCHAR(200)`, `isbn NVARCHAR(32)`, `annee INT`, `quantite INT` | PK; ISBN unique; contrôles sur année et quantité. |
| `dbo.Membre` | `id INT IDENTITY`, `nom NVARCHAR(200)`, `email NVARCHAR(320)`, `telephone NVARCHAR(40)` | PK; e-mail unique. |
| `dbo.Emprunt` | `id INT IDENTITY`, `livre_id`, `membre_id`, `date_emprunt DATETIME2(0)`, `date_retour_prevue DATETIME2(0)`, `date_retour DATETIME2(0) NULL` | PK; FK vers Livre et Membre; suppressions référencées restreintes. |
| `dbo.Utilisateur` | `id INT IDENTITY`, `login NVARCHAR(100)`, `mot_de_passe_hash NVARCHAR(256)` | PK; login unique. |
| `dbo.LegacyImport` | empreinte SHA-256, date UTC et chemin de la source | Empreinte unique pour l'idempotence de l'import. |

Des index uniques protègent l'ISBN, l'adresse e-mail et le login. Des index sur livre, membre et échéance soutiennent la consultation des prêts. Le DDL idempotent se trouve dans [`Data/schema.sql`](../Data/schema.sql); le modèle EF Core correspondant est configuré dans `Data/BiblioDbContext.cs`.

```mermaid
erDiagram
    LIVRE ||--o{ EMPRUNT : "est concerne par"
    MEMBRE ||--o{ EMPRUNT : "effectue"
    LIVRE {
        int Id PK
        string Titre
        string Auteur
        string Isbn UK
        int Annee
        int Quantite
    }
    MEMBRE {
        int Id PK
        string Nom
        string Email UK
        string Telephone
    }
    EMPRUNT {
        int Id PK
        int LivreId FK
        int MembreId FK
        datetime DateEmprunt
        datetime DateRetourPrevue
        datetime DateRetour "nullable"
    }
    UTILISATEUR {
        int Id PK
        string Login UK
        string MotDePasseHash
    }
```

Les diagrammes complémentaires sont disponibles en [PlantUML : classes](diagramme_classes.puml) et [cas d'utilisation](diagramme_cas_utilisation.puml).

## 4. Règles métier et flux transactionnels

### 4.1 Création d'un emprunt

1. L'interface transmet l'identifiant du livre et celui du membre au service.
2. Le repository ouvre une transaction SQL sérialisable.
3. Le livre et le membre sont vérifiés; le nombre de prêts actifs du membre et du livre est relu dans la transaction.
4. L'opération est rejetée si le membre a déjà trois prêts actifs ou si aucun exemplaire n'est disponible.
5. Un emprunt est inséré avec la date courante et une échéance à 14 jours; la transaction est validée.
6. Le service déclenche `DataChanged` pour mettre à jour le tableau de bord et les listes.

### 4.2 Retour d'un emprunt

Le repository ouvre une transaction, retrouve l'emprunt actif, enregistre la date de retour réelle et valide l'écriture. Une seconde tentative de retour est refusée. La disponibilité du livre est ensuite recalculée à partir du nombre d'emprunts encore actifs.

### 4.3 Mise à jour et suppression

Les services valident les données avant écriture. Une suppression est précédée d'une confirmation utilisateur. Les contraintes de clé étrangère empêchent de supprimer un livre ou un membre encore référencé par l'historique des emprunts.

## 5. Authentification et mots de passe

Les nouveaux mots de passe sont représentés par un hachage PBKDF2 avec sel aléatoire et paramètres encodés avec le résultat. Pour préserver la compatibilité avec les données de l'application précédente, un hachage SHA-256 historique peut être vérifié à la première connexion; après réussite, il est remplacé par un hachage PBKDF2. Un mot de passe en clair n'est pas conservé dans la base.

Le login `admin` / `admin123` est un compte initial de démonstration. Il doit être remplacé avant un usage réel.

## 6. Initialisation et reprise des données

`DatabaseInitializer` lit la chaîne `ConnectionStrings:BiblioDatabase` dans `appsettings.json`. Il crée la base `BiblioDB` si elle manque, applique le script SQL et ajoute des données de démonstration uniquement lorsque le catalogue et la liste des membres sont vides.

Lorsque l'import historique est activé, le fichier SQLite est ouvert en lecture seule. L'import copie les identifiants et enregistrements utiles dans une transaction et stocke l'empreinte SHA-256 de la source dans `LegacyImport`. La même source n'est donc pas importée une seconde fois. La recherche privilégie `%LOCALAPPDATA%\BiblioApp\biblio.db`, puis les emplacements de repli documentés dans le README. Les données SQL Server normales sont accessibles via EF Core; le fournisseur SQLite sert uniquement au lecteur de migration.

## 7. Configuration, sauvegarde et évolution

- Configurer l'instance et la chaîne de connexion dans `appsettings.json`.
- Le compte Windows doit avoir les droits nécessaires pour créer la base au premier lancement.
- Sauvegarder et restaurer `BiblioDB` avec SQL Server Management Studio ou les outils SQL Server adaptés à l'instance.
- Ajouter les évolutions de structure de manière idempotente dans `Data/schema.sql` et reporter le mapping dans `BiblioDbContext`.
- Avant une mise à jour, effectuer une sauvegarde et valider l'évolution sur une copie de la base.

## 8. Déploiement et limites connues

La configuration fournie vise LocalDB sur Windows. Une instance SQL Server partagée nécessite de remplacer la chaîne de connexion et de configurer les comptes et droits de façon appropriée. Les sauvegardes ne sont pas automatisées par l'application. L'interface est destinée à un poste de bibliothécaire et ne constitue pas un système de gestion de rôles.

## 9. Illustrations de l'interface réalisée

Les captures ci-dessous montrent l'application réalisée et les quatre principales vues accessibles après connexion.

### Tableau de bord

![Vue du tableau de bord](../screenshots/02-tableau-de-bord.png)

### Catalogue des livres

![Vue du catalogue](../screenshots/03-livres.png)

### Gestion des membres

![Vue des membres](../screenshots/04-membres.png)

### Gestion des emprunts

![Vue des emprunts](../screenshots/05-emprunts.png)
