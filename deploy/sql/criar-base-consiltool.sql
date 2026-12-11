IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [Nome] nvarchar(max) NOT NULL,
        [Ativo] bit NOT NULL,
        [DeveMudarPassword] bit NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [Auditoria] (
        [Id] bigint NOT NULL IDENTITY,
        [Quando] datetime2 NOT NULL,
        [Utilizador] nvarchar(256) NOT NULL,
        [Accao] nvarchar(60) NOT NULL,
        [VeiculoId] int NULL,
        [Detalhe] nvarchar(max) NULL,
        CONSTRAINT [PK_Auditoria] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [Veiculos] (
        [Id] int NOT NULL IDENTITY,
        [Vin] nvarchar(17) NOT NULL,
        [CodMarca] nvarchar(30) NULL,
        [DescMarca] nvarchar(50) NULL,
        [CodModelo] nvarchar(30) NULL,
        [DescModelo] nvarchar(50) NULL,
        [Km] int NOT NULL,
        [TipoImport] nvarchar(20) NULL,
        [Matricula] nvarchar(30) NOT NULL,
        [MatriculaAnterior] nvarchar(50) NULL,
        [Observacoes] nvarchar(2000) NULL,
        [Estado] int NOT NULL,
        [Selecionado] bit NOT NULL,
        [MensagemErro] nvarchar(1000) NULL,
        [Origem] int NOT NULL,
        [FicheiroOrigem] nvarchar(260) NULL,
        [LinhaOrigem] int NULL,
        [CriadoEm] datetime2 NOT NULL,
        [CriadoPor] nvarchar(256) NOT NULL,
        [AlteradoEm] datetime2 NULL,
        [AlteradoPor] nvarchar(256) NULL,
        [RejeitadoEm] datetime2 NULL,
        [RejeitadoPor] nvarchar(256) NULL,
        [ImportadoEm] datetime2 NULL,
        [ImportadoPor] nvarchar(256) NULL,
        CONSTRAINT [PK_Veiculos] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [IX_Auditoria_Quando] ON [Auditoria] ([Quando]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [IX_Auditoria_VeiculoId] ON [Auditoria] ([VeiculoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE INDEX [IX_Veiculos_Estado] ON [Veiculos] ([Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Veiculos_Matricula] ON [Veiculos] ([Matricula]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Veiculos_Vin] ON [Veiculos] ([Vin]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203232109_Inicial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203232109_Inicial', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    DROP INDEX [IX_Veiculos_Matricula] ON [Veiculos];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Veiculos]') AND [c].[name] = N'MensagemErro');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Veiculos] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Veiculos] ALTER COLUMN [MensagemErro] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [CamposIncertos] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [Lote] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [MarcaTexto] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [ModeloPorEquivalencia] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [ModeloTexto] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [NumeroProcesso] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Auditoria]') AND [c].[name] = N'Detalhe');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Auditoria] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Auditoria] ALTER COLUMN [Detalhe] nvarchar(4000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    CREATE TABLE [Equivalencias] (
        [Id] int NOT NULL IDENTITY,
        [CodMarca] nvarchar(30) NOT NULL,
        [TextoOrigem] nvarchar(200) NOT NULL,
        [CodModelo] nvarchar(30) NOT NULL,
        [DescModelo] nvarchar(50) NULL,
        [CriadoPor] nvarchar(256) NOT NULL,
        [CriadoEm] datetime2 NOT NULL,
        [AlteradoPor] nvarchar(256) NULL,
        [AlteradoEm] datetime2 NULL,
        CONSTRAINT [PK_Equivalencias] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    CREATE TABLE [ImportacaoErros] (
        [Id] bigint NOT NULL IDENTITY,
        [ExecucaoId] uniqueidentifier NOT NULL,
        [Quando] datetime2 NOT NULL,
        [Utilizador] nvarchar(256) NOT NULL,
        [VeiculoId] int NULL,
        [Vin] nvarchar(30) NOT NULL,
        [Marca] nvarchar(100) NULL,
        [Modelo] nvarchar(200) NULL,
        [Mensagem] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_ImportacaoErros] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    CREATE INDEX [IX_Veiculos_Lote] ON [Veiculos] ([Lote]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    CREATE INDEX [IX_Veiculos_Matricula] ON [Veiculos] ([Matricula]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Equivalencias_CodMarca_TextoOrigem] ON [Equivalencias] ([CodMarca], [TextoOrigem]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    CREATE INDEX [IX_ImportacaoErros_ExecucaoId] ON [ImportacaoErros] ([ExecucaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    CREATE INDEX [IX_ImportacaoErros_Quando] ON [ImportacaoErros] ([Quando]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204083619_Fase2e3'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204083619_Fase2e3', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204085245_VistasChat'
)
BEGIN
    EXEC(N'
    CREATE VIEW dbo.vw_Chat_Veiculos AS
    SELECT Id, Vin, Matricula, MatriculaAnterior,
           COALESCE(DescMarca, MarcaTexto) AS Marca, COALESCE(DescModelo, ModeloTexto) AS Modelo, MarcaTexto, ModeloTexto,
           Km, TipoImport,
           CASE Estado WHEN 1 THEN ''PorValidar'' WHEN 2 THEN ''Validado'' WHEN 3 THEN ''ComErro'' WHEN 4 THEN ''Rejeitado'' WHEN 5 THEN ''Importado'' END AS Estado,
           CASE Origem WHEN 1 THEN ''Manual'' WHEN 2 THEN ''Excel'' WHEN 3 THEN ''Pdf'' WHEN 4 THEN ''Texto'' END AS Origem,
           FicheiroOrigem, CriadoEm, CriadoPor, ImportadoEm, ImportadoPor, NumeroProcesso, Observacoes, MensagemErro
    FROM dbo.Veiculos')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204085245_VistasChat'
)
BEGIN
    EXEC(N'
    CREATE VIEW dbo.vw_Chat_ErrosImportacao AS
    SELECT Quando, Utilizador, Vin, Marca, Modelo, Mensagem FROM dbo.ImportacaoErros')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204085245_VistasChat'
)
BEGIN
    EXEC(N'
    CREATE VIEW dbo.vw_Chat_Auditoria AS
    SELECT VeiculoId, Quando, Utilizador, Accao, Detalhe FROM dbo.Auditoria WHERE VeiculoId IS NOT NULL')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204085245_VistasChat'
)
BEGIN
    EXEC(N'
    CREATE VIEW dbo.vw_Chat_Equivalencias AS
    SELECT CodMarca, TextoOrigem, CodModelo, DescModelo, CriadoPor, CriadoEm FROM dbo.Equivalencias')
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204085245_VistasChat'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204085245_VistasChat', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204172257_NovoProcessoViaturaExistente'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [ChaveFaturacaoExistente] nvarchar(60) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204172257_NovoProcessoViaturaExistente'
)
BEGIN
    ALTER TABLE [Veiculos] ADD [NovoProcessoConfirmado] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204172257_NovoProcessoViaturaExistente'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204172257_NovoProcessoViaturaExistente', N'10.0.15');
END;

COMMIT;
GO

