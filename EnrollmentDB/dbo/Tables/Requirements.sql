CREATE TABLE [dbo].[Requirements] (
    [EnrollmentId]     INT      NOT NULL,
    [Form137]          BIT      DEFAULT ((0)) NOT NULL,
    [PsaBirthCert]     BIT      DEFAULT ((0)) NOT NULL,
    [GoodMoral]        BIT      DEFAULT ((0)) NOT NULL,
    [IdPicture]        BIT      DEFAULT ((0)) NOT NULL,
    [CertOfCompletion] BIT      DEFAULT ((0)) NOT NULL,
    [UpdatedAt]        DATETIME DEFAULT (getdate()) NOT NULL,
    PRIMARY KEY CLUSTERED ([EnrollmentId] ASC),
    FOREIGN KEY ([EnrollmentId]) REFERENCES [dbo].[Enrollments] ([EnrollmentId])
);

