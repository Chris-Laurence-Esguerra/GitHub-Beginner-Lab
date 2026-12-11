CREATE TABLE [dbo].[PaymentSchedule] (
    [ScheduleId]    INT             IDENTITY (1, 1) NOT NULL,
    [AssessmentId]  INT             NOT NULL,
    [InstallmentNo] INT             NOT NULL,
    [Description]   VARCHAR (50)    NOT NULL,
    [DueDate]       DATE            NOT NULL,
    [AmountDue]     DECIMAL (10, 2) NOT NULL,
    [AmountPaid]    DECIMAL (10, 2) DEFAULT ((0)) NOT NULL,
    PRIMARY KEY CLUSTERED ([ScheduleId] ASC),
    FOREIGN KEY ([AssessmentId]) REFERENCES [dbo].[Assessments] ([AssessmentId]) ON DELETE CASCADE
);

