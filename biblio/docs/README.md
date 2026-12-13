# BiblioApp — Gestion de bibliothèque

Application Windows de gestion de bibliothèque développée en C# avec .NET 8 et Windows Forms. L'interface est en français. La persistance utilise SQL Server LocalDB et Entity Framework Core 8.

## Documentation et aperçu

- [Rapport du projet](docs/rapport.md)
- [Cahier des charges](docs/cahier-des-charges.md)
- [Dossier de conception](docs/conception.md)
- [Schéma SQL Server](Data/schema.sql)
- [Diagramme de classes](docs/diagramme_classes.puml)
- [Diagramme de cas d'utilisation](docs/diagramme_cas_utilisation.puml)

### Tableau de bord

![Tableau de bord BiblioApp](screenshots/02-tableau-de-bord.png)

### Catalogue des livres

![Catalogue des livres](screenshots/03-livres.png)

### Gestion des membres

![Gestion des membres](screenshots/04-membres.png)

### Gestion des emprunts

![Gestion des emprunts](screenshots/05-emprunts.png)

## Fonctionnalités

- Connexion avec contrôle de mot de passe haché, message d'erreur et validation par Entrée.
- Tableau de bord : livres, membres, emprunts actifs, retards, emprunts récents et retards en cours.
- Gestion du catalogue : recherche par titre, auteur ou ISBN; tri; ajout, modification et suppression confirmée; quantités disponibles.
- Gestion des membres : recherche par nom ou e-mail; tri; ajout, modification et suppression confirmée.
- Gestion des emprunts : création, durée nominale de 14 jours, modification d'échéance, retour, suppression confirmée et filtre des retards.
- Mise en évidence des retards et export CSV de l'historique.
- Création automatique de la base et import SQLite historique en lecture seule, sans réimporter deux fois la même source.
- Navigation latérale et interface Windows Forms adaptée au DPI et au redimensionnement.

## Prérequis

- Windows 10 ou 11.
- SDK .NET 8.
- SQL Server Express LocalDB, instance `(localdb)\MSSQLLocalDB`.

LocalDB est inclus dans certaines installations de Visual Studio ou peut être installé gratuitement avec SQL Server Express. Consultez le [guide Microsoft LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb). Dans PowerShell, vérifiez l'instance avec :

```powershell
sqllocaldb info MSSQLLocalDB
```

Au premier démarrage, l'utilisateur Windows doit pouvoir créer la base et son schéma. Pour une autre instance SQL Server, adaptez la chaîne de connexion dans `appsettings.json` et vérifiez les droits SQL associés.

## Restaurer, compiler et lancer

Depuis le dossier qui contient `BiblioApp.sln` :

```powershell
dotnet restore
dotnet build
dotnet run
```

La compilation a été vérifiée avec `dotnet build` sur cette version du projet.

## Configuration SQL Server

Le fichier [`appsettings.json`](appsettings.json) contient la configuration par défaut :

```text
Server=(localdb)\MSSQLLocalDB;Database=BiblioDB;Trusted_Connection=True;TrustServerCertificate=True
```

Au démarrage, l'application crée `BiblioDB` si elle n'existe pas, applique le script idempotent [`Data/schema.sql`](Data/schema.sql), puis insère les données de démonstration si le catalogue et la table des membres sont vides. Les entités principales sont `Livre`, `Membre`, `Emprunt` et `Utilisateur`; le suivi d'import utilise aussi `LegacyImport`.

Les contraintes et index assurent notamment l'unicité des ISBN, e-mails et logins ainsi que les relations entre les prêts, les livres et les membres. Les prêts et retours sont traités dans des transactions SQL sérialisables.

## Import de la base SQLite historique

L'import est activé par `Database:ImportLegacySqlite` dans `appsettings.json`. Le fichier recherché en premier est `%LOCALAPPDATA%\BiblioApp\biblio.db`; les emplacements de repli sont le dossier de travail puis celui de l'application. Le fichier SQLite est ouvert en lecture seule et reste inchangé.

La base SQLite trouvée dans `%LOCALAPPDATA%\BiblioApp\biblio.db` est la source utilisée par l'application; les deux copies inspectées lors de la migration avaient la même empreinte. BiblioApp enregistre le SHA-256 de la source dans `dbo.LegacyImport`, préserve les identifiants importés et ignore une source déjà importée. `Microsoft.Data.Sqlite` reste donc une dépendance pour cette migration uniquement; les opérations courantes utilisent EF Core avec le fournisseur SQL Server.

## Compte de démonstration et sécurité

```text
Identifiant : admin
Mot de passe : admin123
```

Ce compte facilite la première connexion et doit être remplacé avant tout usage réel. Les nouveaux mots de passe sont hachés avec PBKDF2 et sel aléatoire. Un ancien hachage SHA-256 de la base importée n'est accepté qu'à la première authentification réussie, puis remplacé par un hachage PBKDF2. Aucun mot de passe en clair n'est stocké.

## Structure du dépôt

```text
BiblioApp.sln                 Solution Visual Studio
Forms/                        Connexion, navigation et écrans métier
Models/                       Entités et objets de synthèse
Services/                     Règles métier, validation et sécurité
Data/                         EF Core, repositories, schéma et import
Exceptions/                   Exceptions métier
docs/                         Rapport, spécification et conception
screenshots/                  Captures d'écran et emplacements réservés
```

## Checklist de vérification manuelle

### Démarrage, persistance et sécurité

- [ ] Installer/démarrer LocalDB et lancer `dotnet run`.
- [ ] Vérifier que `BiblioDB` et les tables existent et que les données attendues sont visibles.
- [ ] Fermer puis relancer l'application; vérifier la persistance et l'absence de doublons.
- [ ] Comparer l'empreinte SHA-256 du fichier SQLite avant et après l'import; le fichier source doit rester inchangé.
- [ ] Se connecter avec `admin` / `admin123`, tester un mauvais mot de passe et la validation avec Entrée.
- [ ] Se déconnecter puis se reconnecter.

### Interface

- [ ] Ouvrir chaque page depuis la navigation latérale : Tableau de bord, Livres, Membres et Emprunts.
- [ ] Redimensionner et maximiser la fenêtre; vérifier que le texte, les boutons et les grilles restent utilisables.
- [ ] Contrôler l'affichage sur les mises à l'échelle Windows 100 %, 150 % et 200 %.
- [ ] Vérifier les boîtes de dialogue d'ajout et de modification, les messages de validation et les confirmations de suppression.

### Livres et membres

- [ ] Rechercher un livre par titre, auteur et ISBN; trier par les en-têtes du tableau.
- [ ] Ajouter et modifier un livre; vérifier que la quantité disponible est actualisée.
- [ ] Tester un ISBN dupliqué, une quantité inférieure à un et une année invalide.
- [ ] Supprimer un livre; tester l'annulation, la confirmation et le refus si l'historique le référence.
- [ ] Rechercher un membre par nom et e-mail; ajouter et modifier un membre.
- [ ] Tester un e-mail invalide ou dupliqué; tester la confirmation avant suppression.

### Emprunts, retards et export

- [ ] Créer un emprunt valide et vérifier une échéance à 14 jours.
- [ ] Tenter un emprunt sans exemplaire disponible et dépasser la limite de trois prêts actifs pour un membre.
- [ ] Modifier une échéance; vérifier les règles sur les dates et les emprunts déjà rendus.
- [ ] Enregistrer un retour et vérifier les statistiques ainsi que la disponibilité du livre.
- [ ] Filtrer les retards et vérifier leur mise en évidence rouge dans la liste et le tableau de bord.
- [ ] Supprimer un emprunt après confirmation et vérifier son retrait de l'historique.
- [ ] Exporter le CSV et contrôler les colonnes, les dates et les accents dans un tableur.

## Captures complémentaires

Les captures disponibles couvrent le tableau de bord et les pages Livres, Membres et Emprunts. Des emplacements sont conservés pour l'écran de connexion et l'export CSV. Ces vues peuvent être ajoutées dans `screenshots/` si elles sont nécessaires à la remise.
