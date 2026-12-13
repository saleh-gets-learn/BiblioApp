IF OBJECT_ID(N'dbo.Livre', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Livre (
        id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Livre PRIMARY KEY,
        titre NVARCHAR(250) NOT NULL,
        auteur NVARCHAR(200) NOT NULL,
        isbn NVARCHAR(32) NOT NULL,
        annee INT NOT NULL,
        quantite INT NOT NULL,
        CONSTRAINT CK_Livre_Quantite CHECK (quantite >= 1),
        CONSTRAINT CK_Livre_Annee CHECK (annee BETWEEN 1450 AND 9999)
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Livre_Isbn' AND object_id = OBJECT_ID(N'dbo.Livre'))
    CREATE UNIQUE INDEX UX_Livre_Isbn ON dbo.Livre(isbn);

IF OBJECT_ID(N'dbo.Membre', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Membre (
        id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Membre PRIMARY KEY,
        nom NVARCHAR(200) NOT NULL,
        email NVARCHAR(320) NOT NULL,
        telephone NVARCHAR(40) NOT NULL
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Membre_Email' AND object_id = OBJECT_ID(N'dbo.Membre'))
    CREATE UNIQUE INDEX UX_Membre_Email ON dbo.Membre(email);

IF OBJECT_ID(N'dbo.Utilisateur', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Utilisateur (
        id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Utilisateur PRIMARY KEY,
        login NVARCHAR(100) NOT NULL,
        mot_de_passe_hash NVARCHAR(256) NOT NULL
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Utilisateur_Login' AND object_id = OBJECT_ID(N'dbo.Utilisateur'))
    CREATE UNIQUE INDEX UX_Utilisateur_Login ON dbo.Utilisateur(login);

IF OBJECT_ID(N'dbo.Emprunt', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Emprunt (
        id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Emprunt PRIMARY KEY,
        livre_id INT NOT NULL,
        membre_id INT NOT NULL,
        date_emprunt DATETIME2(0) NOT NULL,
        date_retour_prevue DATETIME2(0) NOT NULL,
        date_retour DATETIME2(0) NULL,
        CONSTRAINT FK_Emprunt_Livre FOREIGN KEY(livre_id) REFERENCES dbo.Livre(id) ON DELETE NO ACTION,
        CONSTRAINT FK_Emprunt_Membre FOREIGN KEY(membre_id) REFERENCES dbo.Membre(id) ON DELETE NO ACTION
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Emprunt_Livre_Actifs' AND object_id = OBJECT_ID(N'dbo.Emprunt'))
    CREATE INDEX IX_Emprunt_Livre_Actifs ON dbo.Emprunt(livre_id, date_retour);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Emprunt_Membre_Actifs' AND object_id = OBJECT_ID(N'dbo.Emprunt'))
    CREATE INDEX IX_Emprunt_Membre_Actifs ON dbo.Emprunt(membre_id, date_retour);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Emprunt_Echeance' AND object_id = OBJECT_ID(N'dbo.Emprunt'))
    CREATE INDEX IX_Emprunt_Echeance ON dbo.Emprunt(date_retour_prevue) INCLUDE(livre_id, membre_id, date_retour);

IF OBJECT_ID(N'dbo.LegacyImport', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LegacyImport (
        source_sha256 CHAR(64) NOT NULL CONSTRAINT PK_LegacyImport PRIMARY KEY,
        imported_at_utc DATETIME2(0) NOT NULL CONSTRAINT DF_LegacyImport_ImportedAt DEFAULT SYSUTCDATETIME(),
        source_path NVARCHAR(1000) NOT NULL
    );
END;
