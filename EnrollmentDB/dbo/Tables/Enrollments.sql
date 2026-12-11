CREATE TABLE [dbo].[Enrollments] (
    [EnrollmentId]   INT            IDENTITY (1, 1) NOT NULL,
    [StudentNo]      VARCHAR (20)   NOT NULL,
    [SchoolYearId]   INT            NOT NULL,
    [Grade]          INT            NOT NULL,
    [EnrollmentType] VARCHAR (20)   NOT NULL,
    [PreviousSchool] NVARCHAR (150) NULL,
    [SchoolID]       VARCHAR (20)   NULL,
    [SchoolAddress]  NVARCHAR (200) NULL,
    [SchoolType]     VARCHAR (20)   NULL,
    [SectionId]      INT            NULL,
    [Status]         VARCHAR (20)   DEFAULT ('Pending') NOT NULL,
    [DateEnrolled]   DATE           DEFAULT (CONVERT([date],getdate())) NOT NULL,
    [EncodedBy]      NVARCHAR (100) NULL,
    PRIMARY KEY CLUSTERED ([EnrollmentId] ASC),
    CHECK ([EnrollmentType]='Transferee' OR [EnrollmentType]='Returnee' OR [EnrollmentType]='New enrollment'),
    CHECK ([Grade]>=(7) AND [Grade]<=(10)),
    CHECK ([Status]='Rejected' OR [Status]='Enrolled' OR [Status]='Reserved' OR [Status]='Assessed' OR [Status]='Pending'),
    FOREIGN KEY ([SchoolYearId]) REFERENCES [dbo].[SchoolYears] ([SchoolYearId]),
    FOREIGN KEY ([SectionId]) REFERENCES [dbo].[Sections] ([SectionId]),
    FOREIGN KEY ([StudentNo]) REFERENCES [dbo].[Students] ([StudentNo]),
    CONSTRAINT [UQ_StudentPerYear] UNIQUE NONCLUSTERED ([StudentNo] ASC, [SchoolYearId] ASC)
);

