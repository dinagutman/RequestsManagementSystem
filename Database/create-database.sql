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
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE TABLE [Requests] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [OrganizationName] nvarchar(200) NOT NULL,
        [Status] int NOT NULL,
        [Priority] int NOT NULL,
        [AssignedTo] nvarchar(100) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Requests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE TABLE [RequestStatusHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [RequestId] int NOT NULL,
        [PreviousStatus] int NOT NULL,
        [NewStatus] int NOT NULL,
        [ChangedAt] datetime2 NOT NULL,
        [ChangedBy] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_RequestStatusHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RequestStatusHistory_Requests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [Requests] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Requests_AssignedTo_CreatedAt] ON [Requests] ([AssignedTo], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Requests_CreatedAt] ON [Requests] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Requests_OrganizationName_CreatedAt] ON [Requests] ([OrganizationName], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Requests_Priority_CreatedAt] ON [Requests] ([Priority], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Requests_Status_CreatedAt] ON [Requests] ([Status], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RequestStatusHistory_RequestId_ChangedAt] ON [RequestStatusHistory] ([RequestId], [ChangedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206190130_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206190130_InitialCreate', N'9.0.0');
END;

COMMIT;
GO

