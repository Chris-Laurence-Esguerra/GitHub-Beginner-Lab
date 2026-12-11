CREATE TABLE [dbo].[Assessments] (
    [AssessmentId]    INT             IDENTITY (1, 1) NOT NULL,
    [EnrollmentId]    INT             NOT NULL,
    [PaymentPlan]     VARCHAR (30)    NOT NULL,
    [TuitionFee]      DECIMAL (10, 2) NOT NULL,
    [MiscFee]         DECIMAL (10, 2) NOT NULL,
    [OtherFees]       DECIMAL (10, 2) NOT NULL,
    [RegistrationFee] DECIMAL (10, 2) NOT NULL,
    [TotalAssessment] DECIMAL (10, 2) NOT NULL,
    [UponEnrollment]  DECIMAL (10, 2) NOT NULL,
    [AssessedBy]      NVARCHAR (100)  NULL,
    [AssessedAt]      DATETIME        DEFAULT (getdate()) NOT NULL,
    PRIMARY KEY CLUSTERED ([AssessmentId] ASC),
    CHECK ([PaymentPlan]='Low DP-Monthly' OR [PaymentPlan]='Low Monthly-DP' OR [PaymentPlan]='Full payment'),
    FOREIGN KEY ([EnrollmentId]) REFERENCES [dbo].[Enrollments] ([EnrollmentId]),
    UNIQUE NONCLUSTERED ([EnrollmentId] ASC)
);

