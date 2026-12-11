CREATE TABLE [dbo].[Students] (
    [StudentNo]            VARCHAR (20)   NOT NULL,
    [LRN]                  VARCHAR (12)   NOT NULL,
    [LastName]             NVARCHAR (60)  NOT NULL,
    [FirstName]            NVARCHAR (60)  NOT NULL,
    [MiddleName]           NVARCHAR (60)  NULL,
    [BirthDate]            DATE           NOT NULL,
    [Sex]                  VARCHAR (10)   NOT NULL,
    [ContactNo]            VARCHAR (20)   NOT NULL,
    [Address]              NVARCHAR (200) NOT NULL,
    [GuardianName]         NVARCHAR (100) NOT NULL,
    [GuardianRelationship] NVARCHAR (50)  NOT NULL,
    [GuardianContactNo]    VARCHAR (20)   NOT NULL,
    [DateCreated]          DATETIME       DEFAULT (getdate()) NOT NULL,
    PRIMARY KEY CLUSTERED ([StudentNo] ASC),
    UNIQUE NONCLUSTERED ([LRN] ASC)
);

