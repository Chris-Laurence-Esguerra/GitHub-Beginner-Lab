CREATE TABLE [dbo].[Sections] (
    [SectionId]    INT            IDENTITY (1, 1) NOT NULL,
    [SchoolYearId] INT            NOT NULL,
    [Grade]        INT            NOT NULL,
    [SectionName]  NVARCHAR (50)  NOT NULL,
    [Adviser]      NVARCHAR (100) NULL,
    [Capacity]     INT            DEFAULT ((40)) NOT NULL,
    PRIMARY KEY CLUSTERED ([SectionId] ASC),
    CHECK ([Grade]>=(7) AND [Grade]<=(10)),
    FOREIGN KEY ([SchoolYearId]) REFERENCES [dbo].[SchoolYears] ([SchoolYearId]),
    CONSTRAINT [UQ_Section] UNIQUE NONCLUSTERED ([SchoolYearId] ASC, [Grade] ASC, [SectionName] ASC)
);

