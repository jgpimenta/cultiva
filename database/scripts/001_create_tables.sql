-- Esse script é referência. A criação real vai ser feita via EF Migrations.
-- Rode: dotnet ef migrations add InitialCreate
--       dotnet ef database update

-- Tabela base de controle
-- CreatedAt, UpdatedAt, IsActive estão em todas as tabelas via BaseEntity

CREATE TABLE Organizations (
    Id          UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    Name        NVARCHAR(200)       NOT NULL,
    Description NVARCHAR(MAX)       NULL,
    Website     NVARCHAR(500)       NULL,
    CNPJ        NVARCHAR(18)        NULL,
    LogoUrl     NVARCHAR(500)       NULL,
    CreatedAt   DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2           NULL,
    IsActive    BIT                 NOT NULL DEFAULT 1
);

CREATE TABLE Users (
    Id              UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    Name            NVARCHAR(200)       NOT NULL,
    Email           NVARCHAR(256)       NOT NULL UNIQUE,
    GoogleId        NVARCHAR(200)       NULL,
    AvatarUrl       NVARCHAR(500)       NULL,
    Role            INT                 NOT NULL DEFAULT 3,
    OrganizationId  UNIQUEIDENTIFIER    NULL REFERENCES Organizations(Id),
    CreatedAt       DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2           NULL,
    IsActive        BIT                 NOT NULL DEFAULT 1
);

CREATE TABLE Projects (
    Id               UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    Title            NVARCHAR(300)       NOT NULL,
    Description      NVARCHAR(MAX)       NULL,
    Segment          INT                 NOT NULL,
    Status           INT                 NOT NULL DEFAULT 1,
    TotalBudget      DECIMAL(18,2)       NULL,
    StartDate        DATETIME2           NULL,
    EndDate          DATETIME2           NULL,
    TargetLocation   NVARCHAR(200)       NULL,
    EstimatedAudience INT               NULL,
    FundingSource    NVARCHAR(500)       NULL,
    AiSummary        NVARCHAR(MAX)       NULL,
    OrganizationId   UNIQUEIDENTIFIER    NOT NULL REFERENCES Organizations(Id),
    OwnerId          UNIQUEIDENTIFIER    NOT NULL REFERENCES Users(Id),
    CreatedAt        DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt        DATETIME2           NULL,
    IsActive         BIT                 NOT NULL DEFAULT 1
);

CREATE TABLE ProjectMembers (
    Id          UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    ProjectId   UNIQUEIDENTIFIER    NOT NULL REFERENCES Projects(Id),
    UserId      UNIQUEIDENTIFIER    NOT NULL REFERENCES Users(Id),
    Role        INT                 NOT NULL DEFAULT 3,
    CreatedAt   DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2           NULL,
    IsActive    BIT                 NOT NULL DEFAULT 1,
    UNIQUE(ProjectId, UserId)
);

CREATE TABLE ProjectTasks (
    Id              UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    Title           NVARCHAR(300)       NOT NULL,
    Description     NVARCHAR(MAX)       NULL,
    Status          INT                 NOT NULL DEFAULT 1,
    Priority        INT                 NOT NULL DEFAULT 2,
    DueDate         DATETIME2           NULL,
    EstimatedHours  INT                 NULL,
    WasAiGenerated  BIT                 NOT NULL DEFAULT 0,
    ProjectId       UNIQUEIDENTIFIER    NOT NULL REFERENCES Projects(Id),
    AssigneeId      UNIQUEIDENTIFIER    NULL REFERENCES Users(Id),
    ParentTaskId    UNIQUEIDENTIFIER    NULL REFERENCES ProjectTasks(Id),
    CreatedAt       DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2           NULL,
    IsActive        BIT                 NOT NULL DEFAULT 1
);

CREATE TABLE ProjectDocuments (
    Id              UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    FileName        NVARCHAR(500)       NOT NULL,
    BlobUrl         NVARCHAR(1000)      NOT NULL,
    Type            INT                 NOT NULL DEFAULT 99,
    FileSizeBytes   BIGINT              NOT NULL,
    AiExtractedText NVARCHAR(MAX)       NULL,
    AiInsights      NVARCHAR(MAX)       NULL,
    IsAiProcessed   BIT                 NOT NULL DEFAULT 0,
    ProjectId       UNIQUEIDENTIFIER    NOT NULL REFERENCES Projects(Id),
    UploadedById    UNIQUEIDENTIFIER    NOT NULL REFERENCES Users(Id),
    CreatedAt       DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt       DATETIME2           NULL,
    IsActive        BIT                 NOT NULL DEFAULT 1
);

CREATE TABLE ProjectStatusHistory (
    Id          UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    ProjectId   UNIQUEIDENTIFIER    NOT NULL REFERENCES Projects(Id),
    FromStatus  INT                 NOT NULL,
    ToStatus    INT                 NOT NULL,
    Comment     NVARCHAR(MAX)       NULL,
    ChangedById UNIQUEIDENTIFIER    NOT NULL REFERENCES Users(Id),
    CreatedAt   DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt   DATETIME2           NULL,
    IsActive    BIT                 NOT NULL DEFAULT 1
);

CREATE TABLE ProjectEvents (
    Id               UNIQUEIDENTIFIER    PRIMARY KEY DEFAULT NEWID(),
    Title            NVARCHAR(300)       NOT NULL,
    Description      NVARCHAR(MAX)       NULL,
    Type             INT                 NOT NULL DEFAULT 99,
    EventDate        DATETIME2           NOT NULL,
    EndDate          DATETIME2           NULL,
    Location         NVARCHAR(500)       NULL,
    IsOnline         BIT                 NOT NULL DEFAULT 0,
    ExpectedAudience INT                 NULL,
    ActualAudience   INT                 NULL,
    Notes            NVARCHAR(MAX)       NULL,
    ProjectId        UNIQUEIDENTIFIER    NOT NULL REFERENCES Projects(Id),
    CreatedById      UNIQUEIDENTIFIER    NOT NULL REFERENCES Users(Id),
    CreatedAt        DATETIME2           NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt        DATETIME2           NULL,
    IsActive         BIT                 NOT NULL DEFAULT 1
);