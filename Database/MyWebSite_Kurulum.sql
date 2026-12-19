/* MyWebSite - clean install script (schema only, no data)
   1) Create an empty database, 2) select it, 3) run this script. */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ===================== TABLES =====================
IF OBJECT_ID(N'[dbo].[About]', N'U') IS NULL
CREATE TABLE [dbo].[About] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [Picture1] varbinary(max) NOT NULL,
    [AboutTitle] varchar(100) NOT NULL,
    [AboutDetails1] varchar(max) NOT NULL,
    [AboutAdress] varchar(100) NOT NULL,
    [AboutMail] varchar(75) NOT NULL,
    [AboutPhone] char(15) NOT NULL,
    [AboutWebSite] varchar(75) NOT NULL,
    [Picture2] varbinary(max) NOT NULL,
    [AboutName] varchar(75) NOT NULL,
    [AboutDetails2] varchar(max) NOT NULL,
    [IFrameAdress] varchar(max) NOT NULL,
    CONSTRAINT [PK_About] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[AdminLogin]', N'U') IS NULL
CREATE TABLE [dbo].[AdminLogin] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [AdminUserName] varchar(50) NOT NULL,
    [Password_] nvarchar(150) NOT NULL,
    CONSTRAINT [PK_AdminLogin] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[AdminLoginError]', N'U') IS NULL
CREATE TABLE [dbo].[AdminLoginError] (
    [ID] int IDENTITY(1,1) NOT NULL,
    [IPAdress] varchar(45) NOT NULL,
    [Geo] varchar(75) NOT NULL,
    [UserInfo] varchar(250) NOT NULL,
    [CreateDate] datetime NOT NULL CONSTRAINT [DF_AdminLoginError_CreateDate] DEFAULT (getdate()),
    CONSTRAINT [PK_AdminLoginError] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[AdminLogs]', N'U') IS NULL
CREATE TABLE [dbo].[AdminLogs] (
    [ID] int IDENTITY(1,1) NOT NULL,
    [LogType] varchar(50) NOT NULL,
    [ErrorMessage] varchar(max) NOT NULL,
    [CreateDate] datetime NOT NULL CONSTRAINT [DF_AdminLogs_CreateDate] DEFAULT (getdate()),
    [IPAdress] varchar(45) NOT NULL,
    CONSTRAINT [PK_AdminLogs] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[AdminMail]', N'U') IS NULL
CREATE TABLE [dbo].[AdminMail] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [MailAdress] varchar(75) NOT NULL,
    [MailPassword] nvarchar(150) NOT NULL,
    [ServerName] varchar(20) NOT NULL,
    [MailPort] int NOT NULL,
    [IsSSL] bit NOT NULL CONSTRAINT [DF_AdminMail_IsSSL] DEFAULT ((0)),
    CONSTRAINT [PK__AdminMai__3214EC272B9EF22C] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[CertificateDownloadLog]', N'U') IS NULL
CREATE TABLE [dbo].[CertificateDownloadLog] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [CertificateId] int NOT NULL,
    [DownloadUtc] datetime2(7) NOT NULL CONSTRAINT [DF_CDL_DownloadUtc] DEFAULT (getdate()),
    [ClientIp] nvarchar(64) NOT NULL,
    [UserAgent] nvarchar(512) NULL,
    [City] nvarchar(128) NULL,
    [DownloadIndex] int NOT NULL CONSTRAINT [DF__Certifica__Downl__536D5C82] DEFAULT ((1)),
    CONSTRAINT [PK_CertificateDownloadLog] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[Certificates]', N'U') IS NULL
CREATE TABLE [dbo].[Certificates] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [CertificateName] nvarchar(100) NOT NULL,
    [CertificateDescription] nvarchar(255) NULL,
    [CertificatePdf] varbinary(max) NOT NULL,
    [CertificateThumbnail] varbinary(max) NULL,
    [UploadDate] datetime2(7) NOT NULL CONSTRAINT [DF_Certificates_UploadDate] DEFAULT (getdate()),
    [UploaderIP] nvarchar(64) NULL,
    [IsActive] bit NOT NULL CONSTRAINT [DF_Certificates_IsActive] DEFAULT ((1)),
    CONSTRAINT [PK_Certificates] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[Contact]', N'U') IS NULL
CREATE TABLE [dbo].[Contact] (
    [ID] int IDENTITY(1,1) NOT NULL,
    [ContactName] nvarchar(75) NOT NULL,
    [ContactMail] varchar(75) NOT NULL,
    [ContactPhone] varchar(30) NOT NULL,
    [ContactSubject] nvarchar(75) NOT NULL,
    [ContactMessage] nvarchar(500) NOT NULL,
    [CreateDate] datetime NULL CONSTRAINT [DF_Contact_CreateDate] DEFAULT (getdate()),
    [IPAdress] varchar(45) NULL,
    [UserGeo] varchar(75) NULL,
    [UserInfo] varchar(250) NULL,
    CONSTRAINT [PK_Contact] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[CvDownloadLog]', N'U') IS NULL
CREATE TABLE [dbo].[CvDownloadLog] (
    [ID] int IDENTITY(1,1) NOT NULL,
    [IPAdress] varchar(45) NULL,
    [UserGeo] varchar(75) NULL,
    [UserInfo] varchar(250) NULL,
    [DownloadDate] datetime NOT NULL CONSTRAINT [DF_CvDownloadLog_DownloadDate] DEFAULT (getdate()),
    CONSTRAINT [PK_CvDownloadLog] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[Educations]', N'U') IS NULL
CREATE TABLE [dbo].[Educations] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [SchoolName] varchar(75) NOT NULL,
    [SectionName] varchar(75) NOT NULL,
    [Years] varchar(12) NOT NULL,
    [Status] bit NOT NULL CONSTRAINT [DF_Educations_Status] DEFAULT ((1)),
    CONSTRAINT [PK_Educations] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[FileDownloadLog]', N'U') IS NULL
CREATE TABLE [dbo].[FileDownloadLog] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [FileId] int NOT NULL,
    [DownloadUtc] datetime2(7) NOT NULL CONSTRAINT [DF_FDL_DownloadUtc] DEFAULT (getdate()),
    [ClientIp] nvarchar(64) NOT NULL,
    [UserAgent] nvarchar(512) NULL,
    [City] nvarchar(128) NULL,
    [DownloadIndex] int NOT NULL,
    CONSTRAINT [PK__FileDown__3214EC077354F833] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[FileStore]', N'U') IS NULL
CREATE TABLE [dbo].[FileStore] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [PackageKey] nvarchar(128) NOT NULL,
    [Version] nvarchar(32) NOT NULL,
    [ArchiveType] nvarchar(10) NOT NULL,
    [FileNameOriginal] nvarchar(260) NOT NULL,
    [FileNameStored] nvarchar(260) NOT NULL,
    [RelativePath] nvarchar(500) NOT NULL,
    [FileSizeBytes] bigint NOT NULL,
    [Sha256] varchar(64) NOT NULL,
    [UploadUtc] datetime2(7) NOT NULL CONSTRAINT [DF_FS_UploadUtc] DEFAULT (getdate()),
    [LastModifiedUtc] datetime2(7) NOT NULL,
    [DownloadPasswordHash] varchar(64) NOT NULL,
    [UploadedByIp] nvarchar(64) NOT NULL,
    [IsActive] bit NOT NULL CONSTRAINT [DF_FS_IsActive] DEFAULT ((1)),
    [DownloadCount] int NOT NULL CONSTRAINT [DF_FS_DlCount] DEFAULT ((0)),
    CONSTRAINT [PK__FileStor__3214EC074E2E683D] PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [CK__FileStore__Archi__473C8FC7] CHECK ([ArchiveType]='rar' OR [ArchiveType]='zip'),
    CONSTRAINT [CK_FileStore_Version_Format] CHECK ([Version] like '[0-9]%.%[0-9]%.%[0-9]%' AND NOT [Version] like '%.%.%.%')
);
GO
IF OBJECT_ID(N'[dbo].[Icons]', N'U') IS NULL
CREATE TABLE [dbo].[Icons] (
    [ID] int IDENTITY(1,1) NOT NULL,
    [Icon] varchar(200) NOT NULL,
    [Status] bit NOT NULL CONSTRAINT [DF_Icons_Status] DEFAULT ((1)),
    CONSTRAINT [PK_Icons] PRIMARY KEY CLUSTERED ([ID] ASC),
    CONSTRAINT [UQ_Icons_Icon] UNIQUE NONCLUSTERED ([Icon] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[Jobs]', N'U') IS NULL
CREATE TABLE [dbo].[Jobs] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [JobName] varchar(75) NOT NULL,
    [JobTitle] varchar(75) NOT NULL,
    [JobYears] varchar(12) NOT NULL,
    [JobAbout] varchar(max) NOT NULL,
    [Status] bit NOT NULL CONSTRAINT [DF__Jobs__Status__5EDF0F2E] DEFAULT ((1)),
    CONSTRAINT [PK_Jobs] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[MyCV]', N'U') IS NULL
CREATE TABLE [dbo].[MyCV] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [CV] varbinary(max) NOT NULL,
    CONSTRAINT [PK_MyCV] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[Projects]', N'U') IS NULL
CREATE TABLE [dbo].[Projects] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [ProjectName] varchar(75) NOT NULL,
    [ProjectDescription] varchar(max) NOT NULL,
    [ProjectImg] varbinary(max) NOT NULL,
    [ProjectGithubLink] varchar(75) NOT NULL,
    [ProjectLink] varchar(75) NOT NULL,
    [Status] bit NOT NULL CONSTRAINT [DF__Projects__Status__60C757A0] DEFAULT ((1)),
    CONSTRAINT [PK_Projects] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[Skills]', N'U') IS NULL
CREATE TABLE [dbo].[Skills] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [SkillName] varchar(50) NOT NULL,
    [SkillPercent] tinyint NOT NULL,
    [Skillcon] varchar(75) NOT NULL,
    [Status] bit NOT NULL CONSTRAINT [DF__Skills__Status__73DA2C14] DEFAULT ((1)),
    CONSTRAINT [PK_Skills] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[SocialMedia]', N'U') IS NULL
CREATE TABLE [dbo].[SocialMedia] (
    [ID] tinyint IDENTITY(1,1) NOT NULL,
    [FacebookLink] varchar(200) NOT NULL,
    [GithubLink] varchar(200) NOT NULL,
    [InstagramLink] varchar(200) NOT NULL,
    [LinkedinLink] varchar(200) NOT NULL,
    CONSTRAINT [PK_SocialMedia] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO
IF OBJECT_ID(N'[dbo].[WebLog]', N'U') IS NULL
CREATE TABLE [dbo].[WebLog] (
    [ID] int IDENTITY(1,1) NOT NULL,
    [IPAdress] varchar(45) NULL,
    [UserGeo] varchar(75) NULL,
    [UserInfo] varchar(250) NULL,
    [CreateDate] datetime NOT NULL CONSTRAINT [DF_WebLog_CreateDate] DEFAULT (getdate()),
    CONSTRAINT [PK_WebLog] PRIMARY KEY CLUSTERED ([ID] ASC)
);
GO

-- ===================== FOREIGN KEYS =====================

-- ===================== INDEXES =====================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AdminLoginError_IPAdress' AND object_id = OBJECT_ID(N'[dbo].[AdminLoginError]'))
CREATE NONCLUSTERED INDEX [IX_AdminLoginError_IPAdress] ON [dbo].[AdminLoginError] ([IPAdress] ASC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CertificateDownloadLog_DownloadUtc' AND object_id = OBJECT_ID(N'[dbo].[CertificateDownloadLog]'))
CREATE NONCLUSTERED INDEX [IX_CertificateDownloadLog_DownloadUtc] ON [dbo].[CertificateDownloadLog] ([DownloadUtc] ASC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Contact_CreateDate' AND object_id = OBJECT_ID(N'[dbo].[Contact]'))
CREATE NONCLUSTERED INDEX [IX_Contact_CreateDate] ON [dbo].[Contact] ([CreateDate] ASC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Contact_IPAdress_CreateDate' AND object_id = OBJECT_ID(N'[dbo].[Contact]'))
CREATE NONCLUSTERED INDEX [IX_Contact_IPAdress_CreateDate] ON [dbo].[Contact] ([IPAdress] ASC, [CreateDate] ASC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CvDownloadLog_DownloadDate' AND object_id = OBJECT_ID(N'[dbo].[CvDownloadLog]'))
CREATE NONCLUSTERED INDEX [IX_CvDownloadLog_DownloadDate] ON [dbo].[CvDownloadLog] ([DownloadDate] ASC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FileDownloadLog_FileId_DownloadUtc' AND object_id = OBJECT_ID(N'[dbo].[FileDownloadLog]'))
CREATE NONCLUSTERED INDEX [IX_FileDownloadLog_FileId_DownloadUtc] ON [dbo].[FileDownloadLog] ([FileId] ASC, [DownloadUtc] DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FileStore_Package_Version' AND object_id = OBJECT_ID(N'[dbo].[FileStore]'))
CREATE NONCLUSTERED INDEX [IX_FileStore_Package_Version] ON [dbo].[FileStore] ([PackageKey] ASC, [Version] DESC, [UploadUtc] DESC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FileStore_PkgVer_File' AND object_id = OBJECT_ID(N'[dbo].[FileStore]'))
CREATE NONCLUSTERED INDEX [IX_FileStore_PkgVer_File] ON [dbo].[FileStore] ([PackageKey] ASC, [Version] ASC, [FileNameStored] ASC) INCLUDE ([IsActive], [UploadUtc], [ArchiveType], [RelativePath], [FileSizeBytes], [Sha256], [LastModifiedUtc]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_FileStore_PkgVer_IsActive_UploadUtc' AND object_id = OBJECT_ID(N'[dbo].[FileStore]'))
CREATE NONCLUSTERED INDEX [IX_FileStore_PkgVer_IsActive_UploadUtc] ON [dbo].[FileStore] ([PackageKey] ASC, [Version] ASC, [IsActive] ASC, [UploadUtc] DESC) INCLUDE ([ArchiveType], [FileNameStored], [RelativePath], [FileSizeBytes], [Sha256], [LastModifiedUtc], [DownloadCount]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_FileStore_PkgVerFile' AND object_id = OBJECT_ID(N'[dbo].[FileStore]'))
CREATE UNIQUE NONCLUSTERED INDEX [UQ_FileStore_PkgVerFile] ON [dbo].[FileStore] ([PackageKey] ASC, [Version] ASC, [FileNameStored] ASC);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_WebLog_CreateDate' AND object_id = OBJECT_ID(N'[dbo].[WebLog]'))
CREATE NONCLUSTERED INDEX [IX_WebLog_CreateDate] ON [dbo].[WebLog] ([CreateDate] ASC);
GO

-- ===================== VIEWS / FUNCTIONS / PROCEDURES / TRIGGERS =====================
-- AboutGet
CREATE OR ALTER PROCEDURE [dbo].[AboutGet]
AS
select TOP 1 * from About ORDER BY ID
GO
CREATE OR ALTER PROC [dbo].[AboutUpdate] 
    @Picture1 varbinary(max),
    @AboutTitle varchar(50),
    @AboutDetails1 varchar(MAX),
    @AboutAdress varchar(30),
    @AboutMail varchar(40),
    @AboutPhone char(15),
    @AboutWebSite varchar(30),
    @Picture2 varbinary(max),
    @AboutName varchar(30),
    @AboutDetails2 varchar(MAX),
    @IFrameAdress varchar(MAX)
AS
BEGIN
    UPDATE About
    SET 
        AboutTitle     = TRIM(@AboutTitle),
        AboutDetails1  = TRIM(@AboutDetails1),
        AboutAdress    = TRIM(@AboutAdress),
        AboutMail      = TRIM(@AboutMail),
        AboutPhone     = TRIM(@AboutPhone),
        AboutWebSite   = TRIM(@AboutWebSite),
        AboutName      = TRIM(@AboutName),
        AboutDetails2  = TRIM(@AboutDetails2),
        IFrameAdress   = TRIM(@IFrameAdress),
        Picture1       = ISNULL(@Picture1, Picture1),
        Picture2       = ISNULL(@Picture2, Picture2)
END
GO
-- ---------------------------------------------------------------------
-- 5) Admin "Temizlik": DELETE instead of TRUNCATE.
--    TRUNCATE needs ALTER permission on the tables (db_ddladmin). With this procedure the
--    site user only needs EXECUTE, so DDL rights can be removed (see Permissions script).
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.AdminCleanupLogs
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
        DELETE FROM dbo.AdminLogs;
        DELETE FROM dbo.AdminLoginError;
        DELETE FROM dbo.WebLog;
    COMMIT;
END;
GO
-- AdminLoginErrorCount
CREATE OR ALTER PROCEDURE [dbo].[AdminLoginErrorCount]
AS
SELECT COUNT(*)'Sayisi' FROM AdminLoginError
GO
CREATE OR ALTER PROC AdminLoginErrorDelete @ID INT
AS
DELETE FROM AdminLoginError WHERE ID=@ID
GO
-- Procedures: @IPAdress varchar(25) -> varchar(45). Bodies unchanged.
-- (ContactAdd is updated in 2026-11-28_ContactAdd.sql.)
-- AdminLoginErrorGet
CREATE OR ALTER PROCEDURE [dbo].[AdminLoginErrorGet] @IPAdress varchar(45)
AS
BEGIN
    IF (SELECT COUNT(*) FROM AdminLoginError WHERE IPAdress = @IPAdress AND CreateDate > DATEADD(HOUR, -24, GETDATE())) >= 3
    BEGIN
        RAISERROR('Yasaklı Kullanıcı Giriş Yapmaya Çalışıyor: %s', 16, 1, @IPAdress);		
    END
END;
GO
-- AdminLoginErrorGetAll
CREATE OR ALTER PROCEDURE [dbo].[AdminLoginErrorGetAll]
AS
SELECT * FROM AdminLoginError ORDER BY  1 DESC
GO
-- AdminLoginGet
CREATE OR ALTER PROCEDURE [dbo].[AdminLoginGet]   AS  SELECT TOP 1 *FROM AdminLogin ORDER BY ID
GO
-- AdminLoginInsert
CREATE OR ALTER PROCEDURE [dbo].[AdminLoginInsert] @IPAdress varchar(45),@Geo varchar(75),@UserInfo varchar(250)
AS
INSERT AdminLoginError VALUES (@IPAdress,@Geo,@UserInfo,GETDATE())
GO
-- ---------------------------------------------------------------------
-- 4) Admin login lookup: drop the cursor-based keyword blacklist.
--    The query is parameterized, so the blacklist added no protection; it ran a cursor
--    on every login and logged the user name into the IP column.
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.AdminLoginSignUp
    @AdminUserName varchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Password_
    FROM dbo.AdminLogin
    WHERE AdminUserName = @AdminUserName;
END;
GO
CREATE OR ALTER PROCEDURE [dbo].[AdminLoginUpdate]   @AdminUserName varchar(50),@Password_ nvarchar(150)  AS  UPDATE AdminLogin SET AdminUserName=@AdminUserName ,Password_=@Password_
GO
-- AdminLogsAdd
CREATE OR ALTER PROCEDURE AdminLogsAdd @LogType VARCHAR(50),@ErrorMessage VARCHAR(MAX),@IPAdress varchar(45)
AS
INSERT AdminLogs VALUES (@LogType,@ErrorMessage,GETDATE(),@IPAdress)
GO
-- AdminLogsCount
CREATE OR ALTER PROCEDURE AdminLogsCount
AS
SELECT COUNT(ID) 'Sayisi' FROM AdminLogs
GO
CREATE OR ALTER PROC AdminLogsDelete @ID INT
AS
DELETE FROM AdminLogs WHERE ID=@ID
GO
-- AdminLogsGet
CREATE OR ALTER PROCEDURE [dbo].[AdminLogsGet]    AS  SELECT * FROM AdminLogs ORDER BY ID DESC
GO
-- AdminMailGet
CREATE OR ALTER PROCEDURE [dbo].[AdminMailGet]    AS  SELECT TOP 1 * FROM AdminMail
GO
CREATE OR ALTER PROCEDURE [dbo].[AdminMailUpdate]   @MailAdress varchar(75),@MailPassword Nvarchar(150),@ServerName varchar(20),@IsSSL bit,@MailPort int  AS  UPDATE AdminMail SET MailAdress=@MailAdress,MailPassword=@MailPassword,ServerName=@ServerName,IsSSL=@IsSSL,MailPort=@MailPort
GO
-- CertificateDownloadCount
CREATE OR ALTER PROCEDURE CertificateDownloadCount
AS
SELECT COUNT(*) FROM CertificateDownloadLog
GO
CREATE OR ALTER PROCEDURE [dbo].[CertificateDownloadLogDelete]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM [dbo].[CertificateDownloadLog]
    WHERE [Id] = @Id;
END
GO
-- CertificateDownloadLogGet
CREATE OR ALTER PROCEDURE [dbo].[CertificateDownloadLogGet]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        CDL.[Id],
        CDL.[CertificateId],
        C.[CertificateName],
        CDL.[DownloadUtc],
        CDL.[ClientIp],
        CDL.[City],
        CDL.[UserAgent]
    FROM [dbo].[CertificateDownloadLog] CDL
    LEFT JOIN [dbo].[Certificates] C ON CDL.[CertificateId] = C.[Id]
    ORDER BY CDL.[DownloadUtc] DESC;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[CertificateDownloadLogInsert]
    @CertificateId INT,
    @ClientIp NVARCHAR(64),
    @UserAgent NVARCHAR(512) = NULL,
    @City NVARCHAR(128) = NULL,
    @DownloadIndex INT = 1
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [dbo].[CertificateDownloadLog]
    (
        [CertificateId],
        [ClientIp],
        [UserAgent],
        [City],
        [DownloadIndex]
    )
    VALUES
    (
        @CertificateId,
        @ClientIp,
        @UserAgent,
        @City,
        @DownloadIndex
    );
END
GO
-- CertificatesCount
CREATE OR ALTER PROCEDURE CertificatesCount
AS
SELECT COUNT(*) FROM [Certificates]
WHERE IsActive=1
GO
CREATE OR ALTER PROCEDURE [dbo].[CertificatesDelete]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM [dbo].[Certificates] WHERE [Id] = @Id;
END
GO
-- CertificatesGet
CREATE OR ALTER PROCEDURE dbo.CertificatesGet
AS
BEGIN
    SET NOCOUNT ON;

    SELECT 
        Id,
        CertificateName,
        CertificateDescription,
        UploadDate,
        CertificateThumbnail,
        IsActive
    FROM dbo.Certificates
    ORDER BY UploadDate DESC;
END
GO
-- CertificatesGetById
CREATE OR ALTER PROCEDURE [dbo].[CertificatesGetById]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        Id,
        CertificateName,
        CertificateDescription,
        CertificatePdf,
        CertificateThumbnail,
        UploadDate,
        IsActive
    FROM dbo.Certificates
    WHERE Id = @Id;
END
GO
CREATE OR ALTER PROCEDURE dbo.CertificatesInsert
    @CertificateName NVARCHAR(100),
    @CertificateDescription NVARCHAR(255) = NULL,
    @CertificatePdf VARBINARY(MAX),
    @CertificateThumbnail VARBINARY(MAX),
    @UploaderIP NVARCHAR(50),
    @IsActive BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Certificates
    (
        CertificateName,
        CertificateDescription,
        CertificatePdf,
        CertificateThumbnail,
        UploadDate,
        UploaderIP,
        IsActive
    )
    VALUES
    (
        @CertificateName,
        @CertificateDescription,
        @CertificatePdf,
        @CertificateThumbnail,
        GETDATE(),
        @UploaderIP,
        @IsActive
    );
END
GO
CREATE OR ALTER PROCEDURE dbo.CertificatesToggle
    @Id INT,
    @IsActive BIT
AS
BEGIN
    UPDATE Certificates
    SET IsActive = @IsActive
    WHERE Id = @Id
END
GO
CREATE OR ALTER PROCEDURE dbo.CertificatesUpdate
    @Id INT,
    @CertificateName NVARCHAR(100),
    @CertificateDescription NVARCHAR(255) = NULL,
    @CertificatePdf VARBINARY(MAX) = NULL,
    @CertificateThumbnail VARBINARY(MAX) = NULL,
    @IsActive BIT
AS
BEGIN
    UPDATE Certificates
    SET 
        CertificateName = @CertificateName,
        CertificateDescription = @CertificateDescription,
        CertificatePdf = ISNULL(@CertificatePdf, CertificatePdf),
        CertificateThumbnail = ISNULL(@CertificateThumbnail, CertificateThumbnail),
        IsActive = @IsActive
    WHERE Id = @Id;
END
GO
-- ContactAdd: returns a status code instead of silently returning.
--   0 = inserted, 1 = rate limited, 2 = invalid input
-- Removed: keyword blacklist (all queries are parameterized; it silently dropped
-- legitimate messages containing ';', '--', 'update', ...) and HTML encoding
-- (output is encoded by Razor / mail code; storing encoded text caused double encoding).
CREATE OR ALTER PROCEDURE [dbo].[ContactAdd]
    @ContactName    NVARCHAR(75),
    @ContactMail    NVARCHAR(75),
    @ContactPhone   NVARCHAR(30),
    @ContactSubject NVARCHAR(75),
    @ContactMessage NVARCHAR(500),
    @IPAdress       NVARCHAR(45),
    @UserGeo        NVARCHAR(75),
    @UserInfo       NVARCHAR(250)
AS
BEGIN
    SET NOCOUNT ON;

    IF @ContactName IS NULL OR LEN(TRIM(@ContactName)) = 0
       OR @ContactMail IS NULL OR LEN(TRIM(@ContactMail)) = 0
       OR @ContactMail NOT LIKE '%_@_%.__%'
       OR @ContactMessage IS NULL OR LEN(TRIM(@ContactMessage)) = 0
    BEGIN
        SELECT 2 AS Result;
        RETURN;
    END

    -- Rate limit: max 3 messages per IP in 5 minutes
    IF (SELECT COUNT(*) FROM Contact
        WHERE IPAdress = @IPAdress AND CreateDate > DATEADD(MINUTE, -5, GETDATE())) >= 3
    BEGIN
        EXEC AdminLogsAdd N'RATE LIMIT AŞILDI', N'Aynı IP adresinden 5 dakika içinde 3+ mesaj gönderildi', @IPAdress;
        SELECT 1 AS Result;
        RETURN;
    END

    INSERT INTO Contact (ContactName, ContactMail, ContactPhone, ContactSubject, ContactMessage,
                         CreateDate, IPAdress, UserGeo, UserInfo)
    VALUES (TRIM(@ContactName), TRIM(@ContactMail), @ContactPhone, TRIM(@ContactSubject), @ContactMessage,
            GETDATE(), @IPAdress, @UserGeo, @UserInfo);

    SELECT 0 AS Result;
END;
GO
-- ContactCount
CREATE OR ALTER PROCEDURE [dbo].[ContactCount]      AS  SELECT COUNT(*)'Sayisi' FROM Contact
GO
CREATE OR ALTER PROC ContactDelete @ID SMALLINT
AS 
DELETE FROM Contact WHERE ID=@ID
GO
-- ContactGet
CREATE OR ALTER PROCEDURE [dbo].[ContactGet]    AS  SELECT * FROM Contact ORDER BY ID DESC
GO
CREATE OR ALTER PROCEDURE dbo.ContactMonthReport
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @start datetime = DATEFROMPARTS(YEAR(GETDATE()), 1, 1);
    SELECT MONTH(CreateDate) AS Ay, COUNT(*) AS Sayisi
    FROM dbo.Contact
    WHERE CreateDate >= @start AND CreateDate < DATEADD(YEAR, 1, @start)
    GROUP BY MONTH(CreateDate)
    ORDER BY Ay;
END;
GO
-- CvDownloadCount
CREATE OR ALTER PROCEDURE CvDownloadCount
AS
SELECT COUNT(*) FROM CvDownloadLog
GO
-- CvDownloadLogAdd
CREATE OR ALTER PROCEDURE [dbo].[CvDownloadLogAdd]  
    @IPAdress varchar(45),
    @UserGeo VARCHAR(75),
    @UserInfo VARCHAR(250)
AS
BEGIN
    INSERT INTO CvDownloadLog (IPAdress, UserGeo, UserInfo, DownloadDate)
    VALUES (@IPAdress, @UserGeo, @UserInfo, GETDATE());
END
GO
CREATE OR ALTER PROCEDURE [dbo].[CvDownloadLogDelete]
    @ID INT
AS
BEGIN
    DELETE FROM CvDownloadLog WHERE ID = @ID;
END
GO
-- CvDownloadLogGet
CREATE OR ALTER PROCEDURE [dbo].[CvDownloadLogGet]
AS
BEGIN
    SELECT *
    FROM CvDownloadLog
    ORDER BY ID DESC;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[EducationAdd]
    @SchoolName VARCHAR(75),
    @SectionName VARCHAR(75),
    @Years VARCHAR(12),
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Educations (SchoolName, SectionName, Years, Status)
    VALUES (@SchoolName, @SectionName, @Years, @Status);
END
GO
-- EducationCount
CREATE OR ALTER PROCEDURE [dbo].[EducationCount]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(ID) AS [Sayisi]
    FROM Educations
    WHERE Status=1
END
GO
CREATE OR ALTER PROC EducationDelete @ID tinyint
AS
DELETE FROM Educations WHERE ID=@ID
GO
-- EducationGet
CREATE OR ALTER PROCEDURE [dbo].[EducationGet]    AS  SELECT * FROM Educations
GO
-- EducationGetByID
CREATE OR ALTER PROCEDURE [dbo].[EducationGetByID]   @ID tinyint  AS  SELECT * FROM Educations WHERE ID=@ID
GO
CREATE OR ALTER PROCEDURE [dbo].[EducationStatusUpdate]
    @ID INT,
    @Status BIT
AS
BEGIN
    UPDATE Educations
    SET [Status] = @Status
    WHERE [ID] = @ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[EducationUpdate]
    @ID TINYINT,
    @SchoolName VARCHAR(75),
    @SectionName VARCHAR(75),
    @Years VARCHAR(12),
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Educations
    SET SchoolName = @SchoolName,
        SectionName = @SectionName,
        Years = @Years,
        Status = @Status
    WHERE ID = @ID;
END
GO
-- FileDownloadCount
CREATE OR ALTER PROCEDURE FileDownloadCount
AS
SELECT COUNT(*) FROM [FileDownloadLog]
GO
-- Tek log sil
CREATE OR ALTER PROCEDURE [dbo].[FileDownloadLog_Delete]
    @Id       INT,
    @ClientIp NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @fileId INT;
    SELECT @fileId = FileId FROM dbo.FileDownloadLog WHERE Id = @Id;

    DELETE FROM dbo.FileDownloadLog WHERE Id = @Id;

END
GO
-- Log liste (FileStore join'li)
CREATE OR ALTER PROCEDURE [dbo].[FileDownloadLog_List]
    @FileId     INT            = NULL,
    @PackageKey NVARCHAR(128)  = NULL,
    @FromUtc    DATETIME2      = NULL,
    @ToUtc      DATETIME2      = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (2000)
        l.Id,
        l.FileId,
        l.DownloadUtc,
        l.ClientIp,
        l.UserAgent,
        l.DownloadIndex,
        l.City,                          -- tabloya eklediyseniz
        f.PackageKey,
        f.Version,
        f.FileNameStored
    FROM dbo.FileDownloadLog AS l
    LEFT JOIN dbo.FileStore AS f ON f.Id = l.FileId
    WHERE (@FileId     IS NULL OR l.FileId     = @FileId)
      AND (@PackageKey IS NULL OR f.PackageKey = @PackageKey)
      AND (@FromUtc    IS NULL OR l.DownloadUtc >= @FromUtc)
      AND (@ToUtc      IS NULL OR l.DownloadUtc <  @ToUtc)
    ORDER BY l.Id DESC;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[FileStore_Add]
    @PackageKey NVARCHAR(128),
    @Version NVARCHAR(32),
    @ArchiveType NVARCHAR(10),
    @FileNameOriginal NVARCHAR(260),
    @FileNameStored NVARCHAR(260),
    @RelativePath NVARCHAR(500),
    @FileSizeBytes BIGINT,
    @Sha256 VARCHAR(64),
    @LastModifiedUtc DATETIME2,
    @DownloadPasswordHash VARCHAR(64),
    @UploadedByIp NVARCHAR(64),
    @NewId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1
               FROM dbo.FileStore
               WHERE PackageKey=@PackageKey
                 AND Version=@Version
                 AND FileNameStored=@FileNameStored)
    BEGIN
        RAISERROR(N'Duplicate file for same Package/Version.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.FileStore
    (
        PackageKey, Version, ArchiveType, FileNameOriginal, FileNameStored,
        RelativePath, FileSizeBytes, Sha256, LastModifiedUtc,
        DownloadPasswordHash, UploadedByIp
    )
    VALUES
    (
        @PackageKey, @Version, @ArchiveType, @FileNameOriginal, @FileNameStored,
        @RelativePath, @FileSizeBytes, @Sha256, GETDATE(),
        @DownloadPasswordHash, @UploadedByIp
    );
END
GO
CREATE OR ALTER PROCEDURE [dbo].[FileStore_Delete]
    @Id INT,
    @ClientIp NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @fn NVARCHAR(260), @path NVARCHAR(500);
    SELECT @fn = FileNameStored, @path = RelativePath FROM dbo.FileStore WHERE Id=@Id;

    DELETE FROM dbo.FileStore WHERE Id=@Id;

END
GO
-- FileStore_GetById
CREATE OR ALTER PROCEDURE dbo.FileStore_GetById
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        Id, PackageKey, Version, ArchiveType,
        FileNameOriginal, FileNameStored, RelativePath,
        FileSizeBytes, Sha256, UploadUtc, LastModifiedUtc,
        DownloadPasswordHash, UploadedByIp, IsActive, DownloadCount
    FROM dbo.FileStore
    WHERE Id = @Id;
END
GO
-- TOP(1) latest by Package + Version
CREATE OR ALTER PROCEDURE dbo.FileStore_GetByKeyVersion
    @PackageKey NVARCHAR(128),
    @Version    NVARCHAR(32)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) *
    FROM dbo.FileStore
    WHERE PackageKey = @PackageKey
      AND Version    = @Version
      AND IsActive   = 1
    ORDER BY UploadUtc DESC, Id DESC;
END
GO
-- Explicit file (Package + Version + FileNameStored)
CREATE OR ALTER PROCEDURE dbo.FileStore_GetByKeyVersionFile
    @PackageKey     NVARCHAR(128),
    @Version        NVARCHAR(32),
    @FileNameStored NVARCHAR(260)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT *
    FROM dbo.FileStore
    WHERE PackageKey     = @PackageKey
      AND Version        = @Version
      AND FileNameStored = @FileNameStored
      AND IsActive       = 1;
END
GO
-- FileStore_List
CREATE OR ALTER PROCEDURE dbo.FileStore_List
    @PackageKey NVARCHAR(128) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        Id, PackageKey, Version, ArchiveType,
        FileNameOriginal, FileNameStored, RelativePath,
        FileSizeBytes, Sha256, UploadUtc, LastModifiedUtc,
        DownloadPasswordHash, UploadedByIp, IsActive, DownloadCount
    FROM dbo.FileStore
    WHERE (@PackageKey IS NULL OR PackageKey = @PackageKey)
    ORDER BY PackageKey, Version DESC, UploadUtc DESC, Id DESC;
END
GO
-- FileStore_PublicList
CREATE OR ALTER PROCEDURE dbo.FileStore_PublicList
    @PackageKey nvarchar(200) = NULL,
    @Version    nvarchar(50)  = NULL,
    @Search     nvarchar(260) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (500)
        Id, PackageKey, Version, ArchiveType,
        FileNameOriginal, FileNameStored, RelativePath,
        FileSizeBytes, Sha256, UploadUtc, LastModifiedUtc,
        IsActive, DownloadCount
    FROM dbo.FileStore
    WHERE IsActive = 1
      AND (@PackageKey IS NULL OR PackageKey = @PackageKey)
      AND (@Version    IS NULL OR Version = @Version)
      AND (
           @Search IS NULL OR
           FileNameStored   LIKE '%' + @Search + '%' OR
           FileNameOriginal LIKE '%' + @Search + '%'
      )
    ORDER BY PackageKey, Version DESC, UploadUtc DESC;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[FileStore_RegisterDownload]
    @Id        INT,
    @ClientIp  NVARCHAR(64),
    @UserAgent NVARCHAR(512),
    @City      NVARCHAR(128) = NULL  
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @newIndex INT;

    UPDATE dbo.FileStore
      SET DownloadCount = DownloadCount + 1
    WHERE Id = @Id;

    SELECT @newIndex = DownloadCount
    FROM dbo.FileStore
    WHERE Id = @Id;

    INSERT INTO dbo.FileDownloadLog
        (FileId, ClientIp, UserAgent,City, DownloadIndex)
    VALUES
        (@Id,   @ClientIp, @UserAgent,@City, @newIndex);
END
GO
-- Dosyayı aktif/pasif yap
CREATE OR ALTER PROCEDURE [dbo].[FileStore_SetActive]
    @Id        INT,
    @IsActive  BIT,
    @ClientIp  NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.FileStore
       SET IsActive       = @IsActive,
           LastModifiedUtc = GETDATE()
     WHERE Id = @Id;
END
GO
-- =====================================================================
-- 2026-11-28  Transparent upgrade of download password hashes (SHA256 -> PBKDF2).
-- Called by the app only after a CORRECT password was entered for a file whose hash is still legacy.
-- Updates only if the stored hash is still the old one (no overwrite if it changed meanwhile).
-- New format is Base64(salt+hash) = 64 chars: fits the existing varchar(64) column. Idempotent.
-- =====================================================================
CREATE OR ALTER PROCEDURE dbo.FileStore_UpgradePasswordHash
    @Id      int,
    @OldHash varchar(64),
    @NewHash varchar(64)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.FileStore
    SET DownloadPasswordHash = @NewHash
    WHERE Id = @Id AND DownloadPasswordHash = @OldHash;
END;
GO
CREATE OR ALTER PROCEDURE IconDelete @ID INT
AS
DELETE FROM Icons WHERE ID=@ID
GO
-- IconsGetAll
CREATE OR ALTER PROCEDURE IconsGetAll
AS
SELECT * FROM Icons
GO
-- IconsGetByID
CREATE OR ALTER PROCEDURE IconsGetByID @ID INT
AS
SELECT TOP 1 * FROM Icons WHERE ID=@ID
GO
CREATE OR ALTER PROCEDURE [dbo].[IconsInsert]
    @IconsString VARCHAR(200),
    @Status BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        INSERT INTO dbo.Icons (Icon, Status)
        VALUES (LTRIM(RTRIM(@IconsString)), @Status);
    END TRY
    BEGIN CATCH
        DECLARE @ErrMsg NVARCHAR(4000), @ErrSeverity INT, @ErrState INT;
        SELECT @ErrMsg = ERROR_MESSAGE(), @ErrSeverity = ERROR_SEVERITY(), @ErrState = ERROR_STATE();
        RAISERROR(@ErrMsg, @ErrSeverity, @ErrState);
    END CATCH
END
GO
CREATE OR ALTER PROCEDURE [dbo].[IconsStatusUpdate]
    @ID INT,
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        UPDATE dbo.Icons
           SET Status = @Status
         WHERE ID = @ID;
    END TRY
    BEGIN CATCH
        DECLARE @ErrMsg NVARCHAR(4000), @ErrSeverity INT, @ErrState INT;
        SELECT @ErrMsg = ERROR_MESSAGE(), @ErrSeverity = ERROR_SEVERITY(), @ErrState = ERROR_STATE();
        RAISERROR(@ErrMsg, @ErrSeverity, @ErrState);
    END CATCH
END
GO
CREATE OR ALTER PROCEDURE [dbo].[IconsUpdate]
    @ID INT,
    @IconsString VARCHAR(200),
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        UPDATE dbo.Icons
           SET Icon = LTRIM(RTRIM(@IconsString)),
               Status = @Status
         WHERE ID = @ID;
    END TRY
    BEGIN CATCH
        DECLARE @ErrMsg NVARCHAR(4000), @ErrSeverity INT, @ErrState INT;
        SELECT @ErrMsg = ERROR_MESSAGE(), @ErrSeverity = ERROR_SEVERITY(), @ErrState = ERROR_STATE();
        RAISERROR(@ErrMsg, @ErrSeverity, @ErrState);
    END CATCH
END
GO
CREATE OR ALTER PROCEDURE [dbo].[JobsAdd]
    @JobName VARCHAR(75),
    @JobTitle VARCHAR(75),
    @JobYears VARCHAR(12),
    @JobAbout VARCHAR(MAX),
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Jobs (JobName, JobTitle, JobYears, JobAbout, Status)
    VALUES (@JobName, @JobTitle, @JobYears, @JobAbout, @Status);
END
GO
-- JobsCount
CREATE OR ALTER PROCEDURE [dbo].[JobsCount]
AS
SELECT COUNT(ID) 'Sayisi' FROM Jobs
WHERE Status=1
GO
CREATE OR ALTER PROC JobsDelete @ID tinyint
as
DELETE FROM Jobs WHERE ID=@ID
GO
-- JobsGet
CREATE OR ALTER PROCEDURE [dbo].[JobsGet]
AS
BEGIN
    SET NOCOUNT ON;
 SELECT *
    FROM Jobs
    ORDER BY ID DESC;
END
GO
-- JobsGetByID
CREATE OR ALTER PROCEDURE [dbo].[JobsGetByID]
    @ID INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT *
    FROM Jobs
    WHERE ID = @ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[JobsStatusUpdate]
    @ID INT,
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Jobs
    SET Status = @Status
    WHERE ID = @ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[JobsUpdate]
    @ID INT,
    @JobName VARCHAR(75),
    @JobTitle VARCHAR(75),
    @JobYears VARCHAR(12),
    @JobAbout VARCHAR(MAX),
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Jobs
    SET JobName = @JobName,
        JobTitle = @JobTitle,
        JobYears = @JobYears,
        JobAbout = @JobAbout,
        Status = @Status
    WHERE ID = @ID;
END
GO
-- ---------------------------------------------------------------------
-- 6) Optional retention (KVKK): deletes visit/download logs older than @Days.
--    Contact messages are NOT touched. Nothing calls this automatically;
--    run manually (EXEC dbo.LogRetentionCleanup 365) or schedule it if you decide to.
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.LogRetentionCleanup
    @Days int = 365
AS
BEGIN
    SET NOCOUNT ON;
    IF @Days < 30 THROW 50001, N'Saklama süresi en az 30 gün olmalı.', 1;
    DECLARE @cutoff datetime = DATEADD(DAY, -@Days, GETDATE());
    DECLARE @cutoffUtc datetime2 = DATEADD(DAY, -@Days, SYSUTCDATETIME());

    DELETE FROM dbo.WebLog                 WHERE CreateDate   < @cutoff;
    DELETE FROM dbo.CvDownloadLog          WHERE DownloadDate < @cutoff;
    DELETE FROM dbo.CertificateDownloadLog WHERE DownloadUtc  < @cutoffUtc;
    DELETE FROM dbo.FileDownloadLog        WHERE DownloadUtc  < @cutoffUtc;
    DELETE FROM dbo.AdminLogs              WHERE CreateDate   < @cutoff;
END;
GO
-- MyCVGet
CREATE OR ALTER PROCEDURE MyCVGet
AS
SELECT TOP 1 * FROM MyCV ORDER BY ID
GO
CREATE OR ALTER PROC  MyCVUpdate @CV VARBINARY(MAX) 
AS
UPDATE MyCV SET CV=@CV
GO
-- ProjectCount
CREATE OR ALTER PROCEDURE [dbo].[ProjectCount]
AS
SELECT COUNT(ID) 'Sayisi' FROM Projects
WHERE Status=1
GO
CREATE OR ALTER PROC ProjectsDelete @ID TINYINT
AS
DELETE FROM Projects WHERE ID=@ID
GO
-- ProjectsGet
CREATE OR ALTER PROCEDURE [dbo].[ProjectsGet]    AS  SELECT * FROM Projects
GO
-- ProjectsGetByID
CREATE OR ALTER PROCEDURE [dbo].[ProjectsGetByID]   @ID TINYINT  AS  SELECT TOP 1 * FROM Projects WHERE ID=@ID
GO
CREATE OR ALTER PROCEDURE [dbo].[ProjectsInsert]
    @ProjectName VARCHAR(75),
    @ProjectDescription VARCHAR(MAX),
    @ProjectImg VARBINARY(MAX),
    @ProjectGithubLink VARCHAR(75),
    @ProjectLink VARCHAR(75),
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO Projects (
        ProjectName,
        ProjectDescription,
        ProjectImg,
        ProjectGithubLink,
        ProjectLink,
        Status
    )
    VALUES (
        @ProjectName,
        @ProjectDescription,
        @ProjectImg,
        @ProjectGithubLink,
        @ProjectLink,
        @Status
    );
END
GO
CREATE OR ALTER PROCEDURE [dbo].[ProjectsStatusUpdate]
    @ID INT,
    @Status BIT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE Projects
    SET Status = @Status
    WHERE ID = @ID;
END
GO
CREATE OR ALTER PROCEDURE [dbo].[ProjectsUpdate]
    @ProjectName VARCHAR(75),
    @ProjectDescription VARCHAR(MAX),
    @ProjectImg VARBINARY(MAX),
    @ProjectGithubLink VARCHAR(75),
    @ProjectLink VARCHAR(75),
    @Status BIT,
    @ID INT
AS
BEGIN
    SET NOCOUNT ON;

    IF (@ProjectImg IS NULL OR DATALENGTH(@ProjectImg) = 0)
    BEGIN
        UPDATE Projects WITH (ROWLOCK)
        SET
            ProjectName = @ProjectName,
            ProjectDescription = @ProjectDescription,
            ProjectGithubLink = @ProjectGithubLink,
            ProjectLink = @ProjectLink,
            Status = @Status
        WHERE ID = @ID;
    END
    ELSE
    BEGIN
        UPDATE Projects WITH (ROWLOCK)
        SET
            ProjectName = @ProjectName,
            ProjectDescription = @ProjectDescription,
            ProjectImg = @ProjectImg,
            ProjectGithubLink = @ProjectGithubLink,
            ProjectLink = @ProjectLink,
            Status = @Status
        WHERE ID = @ID;
    END
END
GO
CREATE OR ALTER PROCEDURE [dbo].[SkillsAdd]
    @SkillName VARCHAR(50),
    @SkillPercent TINYINT,
    @Skillcon VARCHAR(75),
    @Status BIT
AS
BEGIN
    INSERT INTO Skills (SkillName, SkillPercent, Skillcon, Status)
    VALUES (@SkillName, @SkillPercent, @Skillcon, @Status)
END
GO
-- SkillsCount
CREATE OR ALTER PROCEDURE [dbo].[SkillsCount]
AS
SELECT COUNT(ID) 'Sayisi' FROM Skills
WHERE STATUS=1
GO
CREATE OR ALTER PROC SkillsDelete @ID tinyint
AS 
DELETE FROM Skills WHERE ID=@ID
GO
-- SkillsGet
CREATE OR ALTER PROCEDURE [dbo].[SkillsGet]    AS  SELECT * FROM Skills
GO
-- SkillsGetByID
CREATE OR ALTER PROCEDURE [dbo].[SkillsGetByID]     @ID TINYINT  AS  SELECT TOP 1 * FROM Skills WHERE ID=@ID
GO
CREATE OR ALTER PROCEDURE [dbo].[SkillsStatusUpdate]
    @ID TINYINT,
    @Status BIT
AS
BEGIN
    UPDATE Skills
    SET Status = @Status
    WHERE ID = @ID
END
GO
CREATE OR ALTER PROCEDURE [dbo].[SkillsUpdate]
    @SkillName VARCHAR(50),
    @SkillPercent TINYINT,
    @Skillcon VARCHAR(75),
    @Status BIT,
    @ID TINYINT
AS
BEGIN
    UPDATE Skills
    SET SkillName = @SkillName,
        SkillPercent = @SkillPercent,
        Skillcon = @Skillcon,
        Status = @Status
    WHERE ID = @ID
END
GO
-- SocialMediaGet
CREATE OR ALTER PROCEDURE [dbo].[SocialMediaGet]    AS  SELECT TOP 1 * FROM SocialMedia  ORDER BY ID
GO
CREATE OR ALTER PROC SocialMediaUpdate @FacebookLink varchar(200),@GithubLink varchar(200),@InstagramLink varchar(200),@LinkedinLink varchar(200)
AS
UPDATE SocialMedia SET FacebookLink=@FacebookLink ,GithubLink=@GithubLink, InstagramLink=@InstagramLink, LinkedinLink= @LinkedinLink
GO
-- WebLogAdd
CREATE OR ALTER PROCEDURE [dbo].[WebLogAdd]  
@IPAdress varchar(45),@UserGeo varchar(75),@UserInfo varchar(250)  AS  
INSERT WebLog VALUES (@IPAdress,@UserGeo,@UserInfo,GETDATE())
GO
-- WebLogCount
CREATE OR ALTER PROCEDURE [dbo].[WebLogCount]    AS  SELECT COUNT(*)'Sayisi' FROM WebLog
GO
CREATE OR ALTER PROC WebLogDelete @ID INT
AS
DELETE FROM  WebLog WHERE ID=@ID
GO
-- WebLogGet
CREATE OR ALTER PROCEDURE [dbo].[WebLogGet]     AS  BEGIN      SELECT *       FROM WebLog      ORDER BY ID DESC;  END;
GO
-- ---------------------------------------------------------------------
-- 3) Monthly reports: YEAR(CreateDate) = YEAR(GETDATE()) cannot use an index (full scan).
--    Same result with a sargable date range.
-- ---------------------------------------------------------------------
CREATE OR ALTER PROCEDURE dbo.WebLogMonthReport
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @start datetime = DATEFROMPARTS(YEAR(GETDATE()), 1, 1);
    SELECT MONTH(CreateDate) AS Ay, COUNT(*) AS Sayisi
    FROM dbo.WebLog
    WHERE CreateDate >= @start AND CreateDate < DATEADD(YEAR, 1, @start)
    GROUP BY MONTH(CreateDate)
    ORDER BY Ay;
END;
GO

-- ===================== INITIAL DATA =====================
-- Single-row settings tables the site expects. Fill them in from the admin panel after the first login.

-- Default admin: user "admin", password "Admin.12345"  ->  CHANGE IT right after the first login.
-- Stored as a legacy SHA-256 hash; the app upgrades it to PBKDF2 automatically on the first successful login.
IF NOT EXISTS (SELECT 1 FROM dbo.AdminLogin)
    INSERT INTO dbo.AdminLogin (AdminUserName, Password_)
    VALUES ('admin', LOWER(CONVERT(varchar(64), HASHBYTES('SHA2_256', CONVERT(varchar(50), 'Admin.12345')), 2)));
GO
IF NOT EXISTS (SELECT 1 FROM dbo.About)
    INSERT INTO dbo.About (Picture1, AboutTitle, AboutDetails1, AboutAdress, AboutMail, AboutPhone, AboutWebSite, Picture2, AboutName, AboutDetails2, IFrameAdress)
    VALUES (0x, 'Unvan', 'Kısa tanıtım', 'Şehir', 'mail@example.com', '(555) 555 5555', 'example.com', 0x, 'Ad Soyad', 'Hakkımda', '');
GO
IF NOT EXISTS (SELECT 1 FROM dbo.SocialMedia)
    INSERT INTO dbo.SocialMedia (FacebookLink, GithubLink, InstagramLink, LinkedinLink) VALUES ('', '', '', '');
GO
IF NOT EXISTS (SELECT 1 FROM dbo.AdminMail)
    INSERT INTO dbo.AdminMail (MailAdress, MailPassword, ServerName, MailPort, IsSSL) VALUES ('mail@example.com', '', 'smtp.example.com', 587, 1);
GO

-- Admin "Tümünü Temizle": deletes all rows of one whitelisted log/record table. Returns the deleted row count.
-- No dynamic SQL: unknown @Target values raise an error.
CREATE OR ALTER PROCEDURE dbo.AdminClearLog @Target varchar(30)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @n int;
    IF @Target = 'Contact'                     DELETE FROM dbo.Contact;
    ELSE IF @Target = 'WebLog'                 DELETE FROM dbo.WebLog;
    ELSE IF @Target = 'AdminLogs'              DELETE FROM dbo.AdminLogs;
    ELSE IF @Target = 'AdminLoginError'        DELETE FROM dbo.AdminLoginError;
    ELSE IF @Target = 'CvDownloadLog'          DELETE FROM dbo.CvDownloadLog;
    ELSE IF @Target = 'FileDownloadLog'        DELETE FROM dbo.FileDownloadLog;
    ELSE IF @Target = 'CertificateDownloadLog' DELETE FROM dbo.CertificateDownloadLog;
    ELSE THROW 50002, N'Geçersiz temizleme hedefi.', 1;
    SET @n = @@ROWCOUNT;
    SELECT @n AS Deleted;
END;
GO

-- Admin "Görselleri ve PDF'leri küçült": writes back one optimized blob. Whitelisted targets, no dynamic SQL.
CREATE OR ALTER PROCEDURE dbo.AdminMediaUpdate @Target varchar(30), @Id int, @Data varbinary(max)
AS
BEGIN
    SET NOCOUNT ON;
    IF @Data IS NULL OR DATALENGTH(@Data) = 0 THROW 50003, N'Boş veri yazılamaz.', 1;
    IF @Target = 'About.Picture1'          UPDATE dbo.About SET Picture1 = @Data WHERE ID = @Id;
    ELSE IF @Target = 'About.Picture2'     UPDATE dbo.About SET Picture2 = @Data WHERE ID = @Id;
    ELSE IF @Target = 'Projects.ProjectImg' UPDATE dbo.Projects SET ProjectImg = @Data WHERE ID = @Id;
    ELSE IF @Target = 'Certificates.Pdf'   UPDATE dbo.Certificates SET CertificatePdf = @Data WHERE Id = @Id;
    ELSE IF @Target = 'Certificates.Thumb' UPDATE dbo.Certificates SET CertificateThumbnail = @Data WHERE Id = @Id;
    ELSE IF @Target = 'MyCV.CV'            UPDATE dbo.MyCV SET CV = @Data WHERE ID = @Id;
    ELSE THROW 50002, N'Geçersiz hedef.', 1;
END;
GO

-- More skill icons (Font Awesome; exist in both FA 5.15 used by the admin picker and FA 6.5 used by the site).
-- Idempotent: only icons that are not already in dbo.Icons are inserted.
INSERT INTO dbo.Icons (Icon, Status)
SELECT v.Icon, 1
FROM (VALUES
    (N'fab fa-microsoft fa-3x'),
    (N'fab fa-github-alt fa-3x'),
    (N'fab fa-git-alt fa-3x'),
    (N'fab fa-npm fa-3x'),
    (N'fab fa-yarn fa-3x'),
    (N'fab fa-sass fa-3x'),
    (N'fab fa-less fa-3x'),
    (N'fab fa-bootstrap fa-3x'),
    (N'fab fa-wordpress fa-3x'),
    (N'fab fa-google fa-3x'),
    (N'fab fa-google-drive fa-3x'),
    (N'fab fa-slack fa-3x'),
    (N'fab fa-discord fa-3x'),
    (N'fab fa-figma fa-3x'),
    (N'fab fa-android fa-3x'),
    (N'fab fa-apple fa-3x'),
    (N'fab fa-ubuntu fa-3x'),
    (N'fab fa-redhat fa-3x'),
    (N'fab fa-centos fa-3x'),
    (N'fab fa-swift fa-3x'),
    (N'fab fa-unity fa-3x'),
    (N'fab fa-confluence fa-3x'),
    (N'fab fa-dropbox fa-3x'),
    (N'fab fa-whatsapp fa-3x'),
    (N'fab fa-telegram fa-3x'),
    (N'fab fa-chrome fa-3x'),
    (N'fab fa-edge fa-3x'),
    (N'fab fa-raspberry-pi fa-3x'),
    (N'fab fa-node-js fa-3x'),
    (N'fab fa-markdown fa-3x'),
    (N'fab fa-salesforce fa-3x'),
    (N'fab fa-shopify fa-3x'),
    (N'fab fa-stripe fa-3x'),
    (N'fab fa-paypal fa-3x'),
    (N'fab fa-r-project fa-3x'),
    (N'fab fa-hubspot fa-3x'),
    (N'fab fa-mailchimp fa-3x'),
    (N'fab fa-gitkraken fa-3x'),
    (N'fab fa-docker fa-3x'),
    (N'fas fa-table fa-3x'),
    (N'fas fa-file-csv fa-3x'),
    (N'fas fa-file-invoice fa-3x'),
    (N'fas fa-file-invoice-dollar fa-3x'),
    (N'fas fa-receipt fa-3x'),
    (N'fas fa-calculator fa-3x'),
    (N'fas fa-warehouse fa-3x'),
    (N'fas fa-boxes fa-3x'),
    (N'fas fa-truck fa-3x'),
    (N'fas fa-barcode fa-3x'),
    (N'fas fa-qrcode fa-3x'),
    (N'fas fa-sync-alt fa-3x'),
    (N'fas fa-exchange-alt fa-3x'),
    (N'fas fa-plug fa-3x'),
    (N'fas fa-robot fa-3x'),
    (N'fas fa-tasks fa-3x'),
    (N'fas fa-users-cog fa-3x'),
    (N'fas fa-user-tie fa-3x'),
    (N'fas fa-headset fa-3x'),
    (N'fas fa-life-ring fa-3x'),
    (N'fas fa-tachometer-alt fa-3x'),
    (N'fas fa-chart-area fa-3x'),
    (N'fas fa-poll fa-3x'),
    (N'fas fa-filter fa-3x'),
    (N'fas fa-history fa-3x'),
    (N'fas fa-memory fa-3x'),
    (N'fas fa-fingerprint fa-3x'),
    (N'fas fa-user-lock fa-3x'),
    (N'fas fa-file-signature fa-3x'),
    (N'fas fa-file-export fa-3x'),
    (N'fas fa-file-import fa-3x'),
    (N'fas fa-clock fa-3x'),
    (N'fas fa-calendar-alt fa-3x'),
    (N'fas fa-handshake fa-3x'),
    (N'fas fa-comments fa-3x'),
    (N'fas fa-bolt fa-3x'),
    (N'fas fa-industry fa-3x'),
    (N'fas fa-store fa-3x'),
    (N'fas fa-cash-register fa-3x'),
    (N'fas fa-coins fa-3x'),
    (N'fas fa-credit-card fa-3x'),
    (N'fas fa-percentage fa-3x'),
    (N'fas fa-language fa-3x'),
    (N'fas fa-keyboard fa-3x'),
    (N'fas fa-sms fa-3x'),
    (N'fas fa-paper-plane fa-3x'),
    (N'fas fa-at fa-3x'),
    (N'fas fa-inbox fa-3x'),
    (N'fas fa-archive fa-3x'),
    (N'fas fa-box-open fa-3x'),
    (N'fas fa-dolly fa-3x'),
    (N'fas fa-shipping-fast fa-3x'),
    (N'fas fa-chalkboard-teacher fa-3x'),
    (N'fas fa-user-graduate fa-3x'),
    (N'fas fa-hdd fa-3x')
) AS v(Icon)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Icons i WHERE i.Icon = v.Icon);
SELECT @@ROWCOUNT AS Inserted;
GO

-- 2026-12-19_ContactName_NVarchar: Contact.ContactName varchar(75) -> nvarchar(75) (any Unicode letter, ContactAdd already takes NVARCHAR).
IF EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
           WHERE c.object_id = OBJECT_ID(N'dbo.Contact') AND c.name = N'ContactName' AND t.name = N'varchar')
    ALTER TABLE dbo.Contact ALTER COLUMN ContactName nvarchar(75) COLLATE Turkish_CI_AS NOT NULL;
GO

-- =====================================================================
-- 2026-12-19_Blog: blog tables and procedures (idempotent)
-- =====================================================================
/* Blog: posts (Markdown + pre-rendered HTML), tags, media (images/files in DB), likes, moderated comments.
   Idempotent: safe to run more than once. */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ---------------------------------------------------------------------
-- Tables
-- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.BlogPost', N'U') IS NULL
CREATE TABLE dbo.BlogPost (
    Id              int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BlogPost PRIMARY KEY,
    Title           nvarchar(150)  NOT NULL,
    Slug            varchar(120)   NOT NULL CONSTRAINT UQ_BlogPost_Slug UNIQUE,
    Summary         nvarchar(300)  NOT NULL,
    ContentMarkdown nvarchar(max)  NOT NULL,
    ContentHtml     nvarchar(max)  NOT NULL,
    CoverMediaId    int            NULL,
    ReadingMinutes  smallint       NOT NULL CONSTRAINT DF_BlogPost_ReadingMinutes DEFAULT (1),
    IsActive        bit            NOT NULL CONSTRAINT DF_BlogPost_IsActive DEFAULT (0),
    ViewCount       int            NOT NULL CONSTRAINT DF_BlogPost_ViewCount DEFAULT (0),
    LikeCount       int            NOT NULL CONSTRAINT DF_BlogPost_LikeCount DEFAULT (0),
    CreatedUtc      datetime2(0)   NOT NULL CONSTRAINT DF_BlogPost_CreatedUtc DEFAULT (SYSUTCDATETIME()),
    UpdatedUtc      datetime2(0)   NOT NULL CONSTRAINT DF_BlogPost_UpdatedUtc DEFAULT (SYSUTCDATETIME()),
    PublishedUtc    datetime2(0)   NULL, -- set the first time the post is activated
    CONSTRAINT CK_BlogPost_Slug CHECK (Slug COLLATE Latin1_General_BIN NOT LIKE '%[^a-z0-9-]%' AND LEN(Slug) > 0)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BlogPost_Active_Published' AND object_id = OBJECT_ID(N'dbo.BlogPost'))
CREATE INDEX IX_BlogPost_Active_Published ON dbo.BlogPost (IsActive, PublishedUtc DESC)
    INCLUDE (Title, Slug, Summary, CoverMediaId, ReadingMinutes, ViewCount, LikeCount, UpdatedUtc);
GO

-- Categories: one per post (optional); managed in the admin panel. Categories are never deleted, only deactivated:
-- a post of an inactive category is hidden on the site (its own IsActive is kept, so reactivating brings it back).
IF OBJECT_ID(N'dbo.BlogCategory', N'U') IS NULL
CREATE TABLE dbo.BlogCategory (
    Id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BlogCategory PRIMARY KEY,
    Name        nvarchar(60)  NOT NULL,
    Slug        varchar(70)   NOT NULL CONSTRAINT UQ_BlogCategory_Slug UNIQUE,
    Description nvarchar(300) NULL, -- category page meta description / intro
    SortOrder   smallint      NOT NULL CONSTRAINT DF_BlogCategory_SortOrder DEFAULT (0),
    IsActive    bit           NOT NULL CONSTRAINT DF_BlogCategory_IsActive DEFAULT (1),
    CONSTRAINT CK_BlogCategory_Slug CHECK (Slug COLLATE Latin1_General_BIN NOT LIKE '%[^a-z0-9-]%' AND LEN(Slug) > 0),
    CONSTRAINT CK_BlogCategory_SortOrder CHECK (SortOrder BETWEEN 0 AND 9999)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_BlogCategory_Name' AND object_id = OBJECT_ID(N'dbo.BlogCategory'))
CREATE UNIQUE INDEX UQ_BlogCategory_Name ON dbo.BlogCategory (Name); -- case-insensitive (database collation)
GO
IF COL_LENGTH(N'dbo.BlogPost', N'CategoryId') IS NULL
ALTER TABLE dbo.BlogPost ADD CategoryId int NULL;
GO
-- No cascade: a category that has posts can't be deleted (there is no delete in the app either).
IF OBJECT_ID(N'dbo.FK_BlogPost_Category', N'F') IS NULL
ALTER TABLE dbo.BlogPost ADD CONSTRAINT FK_BlogPost_Category FOREIGN KEY (CategoryId) REFERENCES dbo.BlogCategory (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BlogPost_Category' AND object_id = OBJECT_ID(N'dbo.BlogPost'))
CREATE INDEX IX_BlogPost_Category ON dbo.BlogPost (CategoryId);
GO

IF OBJECT_ID(N'dbo.BlogTag', N'U') IS NULL
CREATE TABLE dbo.BlogTag (
    Id   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BlogTag PRIMARY KEY,
    Name nvarchar(50) NOT NULL,
    Slug varchar(60)  NOT NULL CONSTRAINT UQ_BlogTag_Slug UNIQUE,
    CONSTRAINT CK_BlogTag_Slug CHECK (Slug COLLATE Latin1_General_BIN NOT LIKE '%[^a-z0-9-]%' AND LEN(Slug) > 0)
);
GO

IF OBJECT_ID(N'dbo.BlogPostTag', N'U') IS NULL
CREATE TABLE dbo.BlogPostTag (
    PostId int NOT NULL CONSTRAINT FK_BlogPostTag_Post REFERENCES dbo.BlogPost (Id) ON DELETE CASCADE,
    TagId  int NOT NULL CONSTRAINT FK_BlogPostTag_Tag  REFERENCES dbo.BlogTag (Id)  ON DELETE CASCADE,
    CONSTRAINT PK_BlogPostTag PRIMARY KEY (PostId, TagId)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BlogPostTag_Tag' AND object_id = OBJECT_ID(N'dbo.BlogPostTag'))
CREATE INDEX IX_BlogPostTag_Tag ON dbo.BlogPostTag (TagId, PostId);
GO

-- Kind: 1 = image (shown inline, served via /img/blog/{id}), 2 = file (download via /Blog/dosya/{id}).
-- PostId is NULL while the post is still being written; set when the post is saved. Orphans are cleaned up daily.
IF OBJECT_ID(N'dbo.BlogMedia', N'U') IS NULL
CREATE TABLE dbo.BlogMedia (
    Id            int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BlogMedia PRIMARY KEY,
    PostId        int            NULL CONSTRAINT FK_BlogMedia_Post REFERENCES dbo.BlogPost (Id) ON DELETE CASCADE,
    Kind          tinyint        NOT NULL CONSTRAINT CK_BlogMedia_Kind CHECK (Kind IN (1, 2)),
    FileName      nvarchar(200)  NOT NULL,
    ContentType   varchar(100)   NOT NULL,
    SizeBytes     int            NOT NULL,
    Sha256        char(64)       NOT NULL,
    Data          varbinary(max) NOT NULL,
    DownloadCount int            NOT NULL CONSTRAINT DF_BlogMedia_DownloadCount DEFAULT (0),
    CreatedUtc    datetime2(0)   NOT NULL CONSTRAINT DF_BlogMedia_CreatedUtc DEFAULT (SYSUTCDATETIME())
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BlogMedia_Post' AND object_id = OBJECT_ID(N'dbo.BlogMedia'))
CREATE INDEX IX_BlogMedia_Post ON dbo.BlogMedia (PostId, Kind) INCLUDE (FileName, SizeBytes, DownloadCount, CreatedUtc);
GO
-- Cover image FK: NO ACTION (a cascade here would form a cycle with BlogMedia.PostId); BlogPostDelete clears it first.
IF OBJECT_ID(N'dbo.FK_BlogPost_CoverMedia', N'F') IS NULL
ALTER TABLE dbo.BlogPost ADD CONSTRAINT FK_BlogPost_CoverMedia FOREIGN KEY (CoverMediaId) REFERENCES dbo.BlogMedia (Id);
GO
-- FK lookup when a media row is deleted.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BlogPost_CoverMedia' AND object_id = OBJECT_ID(N'dbo.BlogPost'))
CREATE INDEX IX_BlogPost_CoverMedia ON dbo.BlogPost (CoverMediaId);
GO

-- One like per visitor: VisitorHash = HMAC-SHA256(IP + User-Agent); the raw IP is never stored here.
IF OBJECT_ID(N'dbo.BlogLike', N'U') IS NULL
CREATE TABLE dbo.BlogLike (
    PostId      int          NOT NULL CONSTRAINT FK_BlogLike_Post REFERENCES dbo.BlogPost (Id) ON DELETE CASCADE,
    VisitorHash binary(32)   NOT NULL,
    CreatedUtc  datetime2(0) NOT NULL CONSTRAINT DF_BlogLike_CreatedUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_BlogLike PRIMARY KEY (PostId, VisitorHash)
);
GO

IF OBJECT_ID(N'dbo.BlogComment', N'U') IS NULL
CREATE TABLE dbo.BlogComment (
    Id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BlogComment PRIMARY KEY,
    PostId      int            NOT NULL CONSTRAINT FK_BlogComment_Post REFERENCES dbo.BlogPost (Id) ON DELETE CASCADE,
    Name        nvarchar(75)   NOT NULL,
    Body        nvarchar(2000) NOT NULL,
    IsApproved  bit            NOT NULL CONSTRAINT DF_BlogComment_IsApproved DEFAULT (0),
    CreatedUtc  datetime2(0)   NOT NULL CONSTRAINT DF_BlogComment_CreatedUtc DEFAULT (SYSUTCDATETIME()),
    IPAdress    varchar(45)    NULL,
    UserGeo     nvarchar(75)   NULL,
    UserInfo    nvarchar(250)  NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BlogComment_Post' AND object_id = OBJECT_ID(N'dbo.BlogComment'))
CREATE INDEX IX_BlogComment_Post ON dbo.BlogComment (PostId, IsApproved, CreatedUtc);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_BlogComment_IP_Created' AND object_id = OBJECT_ID(N'dbo.BlogComment'))
CREATE INDEX IX_BlogComment_IP_Created ON dbo.BlogComment (IPAdress, CreatedUtc);
GO

-- ---------------------------------------------------------------------
-- Stored procedures
-- ---------------------------------------------------------------------

-- Insert (@Id = 0) or update a post with its tags and media in one transaction.
-- @TagsJson:     [{"n":"C#","s":"csharp"}, ...]
-- @MediaIdsJson: [12, 15, ...] media referenced by the post (unattached uploads are linked to it)
-- Returns: Id of the post (> 0), -1 = post not found, -2 = slug already used by another post, -3 = category not found.
CREATE OR ALTER PROCEDURE dbo.BlogPostSave
    @Id              int,
    @Title           nvarchar(150),
    @Slug            varchar(120),
    @Summary         nvarchar(300),
    @ContentMarkdown nvarchar(max),
    @ContentHtml     nvarchar(max),
    @CoverMediaId    int = NULL,
    @ReadingMinutes  smallint,
    @IsActive        bit,
    @TagsJson        nvarchar(max) = N'[]',
    @MediaIdsJson    nvarchar(max) = N'[]',
    @CategoryId      int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS (SELECT 1 FROM dbo.BlogPost WHERE Slug = @Slug AND Id <> @Id)
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END
    IF @CategoryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BlogCategory WHERE Id = @CategoryId)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    BEGIN TRAN;

    IF @Id = 0
    BEGIN
        INSERT dbo.BlogPost (Title, Slug, Summary, ContentMarkdown, ContentHtml, ReadingMinutes, IsActive, PublishedUtc, CategoryId)
        VALUES (@Title, @Slug, @Summary, @ContentMarkdown, @ContentHtml, @ReadingMinutes, @IsActive,
                CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() END, @CategoryId);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.BlogPost
           SET Title = @Title, Slug = @Slug, Summary = @Summary,
               ContentMarkdown = @ContentMarkdown, ContentHtml = @ContentHtml,
               ReadingMinutes = @ReadingMinutes, IsActive = @IsActive, CategoryId = @CategoryId,
               PublishedUtc = COALESCE(PublishedUtc, CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() END),
               UpdatedUtc = SYSUTCDATETIME()
         WHERE Id = @Id;
        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK;
            SELECT -1 AS Result;
            RETURN;
        END
    END

    -- Media: link unattached uploads referenced by this post; the cover must be an image of this post.
    UPDATE m SET PostId = @Id
      FROM dbo.BlogMedia m
      JOIN OPENJSON(@MediaIdsJson) j ON TRY_CAST(j.value AS int) = m.Id
     WHERE m.PostId IS NULL;
    IF @CoverMediaId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BlogMedia WHERE Id = @CoverMediaId AND Kind = 1 AND PostId = @Id)
        SET @CoverMediaId = NULL;
    UPDATE dbo.BlogPost SET CoverMediaId = @CoverMediaId WHERE Id = @Id;

    -- Tags: create missing ones, then replace this post's tag list.
    DECLARE @tags TABLE (Name nvarchar(50) NOT NULL, Slug varchar(60) NOT NULL PRIMARY KEY);
    INSERT @tags (Name, Slug)
    SELECT MIN(LEFT(t.n, 50)), LEFT(t.s, 60)
      FROM OPENJSON(@TagsJson) WITH (n nvarchar(50) '$.n', s varchar(60) '$.s') t
     WHERE LEN(t.s) > 0 AND t.s COLLATE Latin1_General_BIN NOT LIKE '%[^a-z0-9-]%'
     GROUP BY LEFT(t.s, 60);

    INSERT dbo.BlogTag (Name, Slug)
    SELECT t.Name, t.Slug FROM @tags t
     WHERE NOT EXISTS (SELECT 1 FROM dbo.BlogTag bt WHERE bt.Slug = t.Slug);

    DELETE FROM dbo.BlogPostTag WHERE PostId = @Id;
    INSERT dbo.BlogPostTag (PostId, TagId)
    SELECT @Id, bt.Id FROM dbo.BlogTag bt JOIN @tags t ON t.Slug = bt.Slug;

    -- Tags no post uses any more.
    DELETE bt FROM dbo.BlogTag bt WHERE NOT EXISTS (SELECT 1 FROM dbo.BlogPostTag pt WHERE pt.TagId = bt.Id);

    COMMIT;
    SELECT @Id AS Result;
END;
GO

CREATE OR ALTER PROCEDURE dbo.BlogPostDelete
    @Id int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRAN;
    UPDATE dbo.BlogPost SET CoverMediaId = NULL WHERE Id = @Id;
    DELETE FROM dbo.BlogPost WHERE Id = @Id; -- tags links, media, likes and comments cascade
    DELETE bt FROM dbo.BlogTag bt WHERE NOT EXISTS (SELECT 1 FROM dbo.BlogPostTag pt WHERE pt.TagId = bt.Id);
    COMMIT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.BlogPostStatusUpdate
    @Id int,
    @IsActive bit
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.BlogPost
       SET IsActive = @IsActive,
           PublishedUtc = COALESCE(PublishedUtc, CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() END)
     WHERE Id = @Id;
END;
GO

-- Insert (@Id = 0) or update a category (status is changed by BlogCategoryStatusUpdate).
-- Returns its Id (> 0), -1 = not found, -2 = slug already used, -3 = name already used.
CREATE OR ALTER PROCEDURE dbo.BlogCategorySave
    @Id          int,
    @Name        nvarchar(60),
    @Slug        varchar(70),
    @Description nvarchar(300) = NULL,
    @SortOrder   smallint = 0
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.BlogCategory WHERE Slug = @Slug AND Id <> @Id)
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END
    IF EXISTS (SELECT 1 FROM dbo.BlogCategory WHERE Name = @Name AND Id <> @Id)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END
    IF @Id = 0
    BEGIN
        INSERT dbo.BlogCategory (Name, Slug, Description, SortOrder) VALUES (@Name, @Slug, NULLIF(@Description, N''), @SortOrder);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END
    UPDATE dbo.BlogCategory SET Name = @Name, Slug = @Slug, Description = NULLIF(@Description, N''), SortOrder = @SortOrder WHERE Id = @Id;
    SELECT CASE WHEN @@ROWCOUNT = 0 THEN -1 ELSE @Id END AS Result;
END;
GO

-- Categories are deactivated, never deleted.
DROP PROCEDURE IF EXISTS dbo.BlogCategoryDelete;
GO

-- Inactive category: its posts are hidden on the site (posts keep their own IsActive).
CREATE OR ALTER PROCEDURE dbo.BlogCategoryStatusUpdate
    @Id int,
    @IsActive bit
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.BlogCategory SET IsActive = @IsActive WHERE Id = @Id;
    SELECT @@ROWCOUNT AS Result;
END;
GO

CREATE OR ALTER PROCEDURE dbo.BlogMediaAdd
    @PostId      int = NULL,
    @Kind        tinyint,
    @FileName    nvarchar(200),
    @ContentType varchar(100),
    @Sha256      char(64),
    @Data        varbinary(max)
AS
BEGIN
    SET NOCOUNT ON;
    IF @PostId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BlogPost WHERE Id = @PostId) SET @PostId = NULL;
    INSERT dbo.BlogMedia (PostId, Kind, FileName, ContentType, SizeBytes, Sha256, Data)
    VALUES (@PostId, @Kind, @FileName, @ContentType, DATALENGTH(@Data), @Sha256, @Data);
    SELECT CAST(SCOPE_IDENTITY() AS int) AS Id;
END;
GO

-- Counts a view (the app already skips bots and repeat visits within 24 hours).
CREATE OR ALTER PROCEDURE dbo.BlogViewAdd
    @PostId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE p SET ViewCount = ViewCount + 1 FROM dbo.BlogPost p
     WHERE p.Id = @PostId AND p.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.BlogCategory c WHERE c.Id = p.CategoryId AND c.IsActive = 0);
END;
GO

-- Like / unlike. Returns Liked (1/0) and the new LikeCount; Liked = -1 when the post is not visible.
CREATE OR ALTER PROCEDURE dbo.BlogLikeToggle
    @PostId      int,
    @VisitorHash binary(32)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.BlogPost p WHERE p.Id = @PostId AND p.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.BlogCategory c WHERE c.Id = p.CategoryId AND c.IsActive = 0))
    BEGIN
        SELECT -1 AS Liked, 0 AS LikeCount;
        RETURN;
    END
    DECLARE @liked int;
    BEGIN TRAN;
    DELETE FROM dbo.BlogLike WITH (UPDLOCK, HOLDLOCK) WHERE PostId = @PostId AND VisitorHash = @VisitorHash;
    IF @@ROWCOUNT > 0
        SET @liked = 0;
    ELSE
    BEGIN
        INSERT dbo.BlogLike (PostId, VisitorHash) VALUES (@PostId, @VisitorHash);
        SET @liked = 1;
    END
    UPDATE dbo.BlogPost SET LikeCount = (SELECT COUNT(*) FROM dbo.BlogLike WHERE PostId = @PostId) WHERE Id = @PostId;
    COMMIT;
    SELECT @liked AS Liked, LikeCount FROM dbo.BlogPost WHERE Id = @PostId;
END;
GO

-- Returns 0 = saved (waits for approval), 1 = rate limited, 2 = invalid / post not visible.
CREATE OR ALTER PROCEDURE dbo.BlogCommentAdd
    @PostId   int,
    @Name     nvarchar(75),
    @Body     nvarchar(2000),
    @IPAdress varchar(45),
    @UserGeo  nvarchar(75),
    @UserInfo nvarchar(250)
AS
BEGIN
    SET NOCOUNT ON;
    IF @Name IS NULL OR LEN(TRIM(@Name)) = 0 OR @Body IS NULL OR LEN(TRIM(@Body)) = 0
       OR NOT EXISTS (SELECT 1 FROM dbo.BlogPost p WHERE p.Id = @PostId AND p.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.BlogCategory c WHERE c.Id = p.CategoryId AND c.IsActive = 0))
    BEGIN
        SELECT 2 AS Result;
        RETURN;
    END
    -- Max 3 comments per IP in 10 minutes.
    IF (SELECT COUNT(*) FROM dbo.BlogComment
         WHERE IPAdress = @IPAdress AND CreatedUtc > DATEADD(MINUTE, -10, SYSUTCDATETIME())) >= 3
    BEGIN
        SELECT 1 AS Result;
        RETURN;
    END
    INSERT dbo.BlogComment (PostId, Name, Body, IPAdress, UserGeo, UserInfo)
    VALUES (@PostId, TRIM(@Name), TRIM(@Body), @IPAdress, @UserGeo, @UserInfo);
    SELECT 0 AS Result;
END;
GO

CREATE OR ALTER PROCEDURE dbo.BlogCommentApprove
    @Id int,
    @IsApproved bit
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.BlogComment SET IsApproved = @IsApproved WHERE Id = @Id;
END;
GO

CREATE OR ALTER PROCEDURE dbo.BlogCommentDelete
    @Id int
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.BlogComment WHERE Id = @Id;
END;
GO

-- Uploads never attached to a saved post (editor closed without saving), older than @Hours.
CREATE OR ALTER PROCEDURE dbo.BlogMediaCleanup
    @Hours int = 48
AS
BEGIN
    SET NOCOUNT ON;
    DELETE m FROM dbo.BlogMedia m
     WHERE m.PostId IS NULL
       AND m.CreatedUtc < DATEADD(HOUR, -@Hours, SYSUTCDATETIME())
       AND NOT EXISTS (SELECT 1 FROM dbo.BlogPost p WHERE p.CoverMediaId = m.Id);
END;
GO

-- Admin dashboard: blog totals (one row). "Visible" = active post in an active category (or none), same rule as the site.
CREATE OR ALTER PROCEDURE dbo.BlogDashboardTotals
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        COUNT(*)                                                                    AS PostCount,
        ISNULL(SUM(CASE WHEN p.IsActive = 1 AND ISNULL(c.IsActive, 1) = 1 THEN 1 ELSE 0 END), 0) AS VisiblePostCount,
        ISNULL(SUM(CASE WHEN p.IsActive = 0 THEN 1 ELSE 0 END), 0)                  AS DraftPostCount,
        ISNULL(SUM(CAST(p.ViewCount AS bigint)), 0)                                 AS ViewCount,
        ISNULL(SUM(CAST(p.LikeCount AS bigint)), 0)                                 AS LikeCount,
        (SELECT COUNT(*) FROM dbo.BlogComment WHERE IsApproved = 1)                 AS ApprovedCommentCount,
        (SELECT COUNT(*) FROM dbo.BlogComment WHERE IsApproved = 0)                 AS PendingCommentCount,
        (SELECT ISNULL(SUM(CAST(DownloadCount AS bigint)), 0) FROM dbo.BlogMedia WHERE Kind = 2) AS FileDownloadCount,
        (SELECT COUNT(*) FROM dbo.BlogCategory WHERE IsActive = 1)                  AS ActiveCategoryCount
    FROM dbo.BlogPost p
    LEFT JOIN dbo.BlogCategory c ON c.Id = p.CategoryId;
END;
GO

-- Admin dashboard: most viewed posts.
CREATE OR ALTER PROCEDURE dbo.BlogDashboardTopPosts
    @Top int = 10
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top)
        p.Id, p.Title, p.Slug, p.ViewCount, p.LikeCount, p.PublishedUtc,
        c.Name AS CategoryName,
        CAST(CASE WHEN p.IsActive = 1 AND ISNULL(c.IsActive, 1) = 1 THEN 1 ELSE 0 END AS bit) AS IsVisible,
        (SELECT COUNT(*) FROM dbo.BlogComment bc WHERE bc.PostId = p.Id AND bc.IsApproved = 1) AS CommentCount,
        (SELECT ISNULL(SUM(m.DownloadCount), 0) FROM dbo.BlogMedia m WHERE m.PostId = p.Id AND m.Kind = 2) AS DownloadCount
    FROM dbo.BlogPost p
    LEFT JOIN dbo.BlogCategory c ON c.Id = p.CategoryId
    ORDER BY p.ViewCount DESC, p.LikeCount DESC, p.Id DESC;
END;
GO
