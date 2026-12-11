CREATE TABLE [dbo].[SchoolYears] (
    [SchoolYearId] INT         IDENTITY (1, 1) NOT NULL,
    [Name]         VARCHAR (9) NOT NULL,
    [StartDate]    DATE        NOT NULL,
    [IsActive]     BIT         DEFAULT ((0)) NOT NULL,
    PRIMARY KEY CLUSTERED ([SchoolYearId] ASC),
    UNIQUE NONCLUSTERED ([Name] ASC)
);

