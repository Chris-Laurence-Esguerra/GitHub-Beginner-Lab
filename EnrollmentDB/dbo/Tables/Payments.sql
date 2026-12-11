CREATE TABLE [dbo].[Payments] (
    [PaymentId]    INT             IDENTITY (1, 1) NOT NULL,
    [ReceiptNo]    AS              (right('000000'+CONVERT([varchar](10),[PaymentId]),(6))) PERSISTED,
    [EnrollmentId] INT             NOT NULL,
    [Description]  NVARCHAR (200)  NOT NULL,
    [Method]       VARCHAR (20)    NOT NULL,
    [ReferenceNo]  VARCHAR (50)    NULL,
    [Amount]       DECIMAL (10, 2) NOT NULL,
    [CashTendered] DECIMAL (10, 2) NULL,
    [ChangeAmount] DECIMAL (10, 2) NULL,
    [Status]       VARCHAR (20)    DEFAULT ('For Verification') NOT NULL,
    [RecordedBy]   NVARCHAR (100)  NULL,
    [RecordedAt]   DATETIME        DEFAULT (getdate()) NOT NULL,
    [VerifiedBy]   NVARCHAR (100)  NULL,
    [VerifiedAt]   DATETIME        NULL,
    [RejectReason] NVARCHAR (200)  NULL,
    PRIMARY KEY CLUSTERED ([PaymentId] ASC),
    CHECK ([Amount]>(0)),
    CHECK ([Method]='Bank Transfer' OR [Method]='GCash' OR [Method]='Cash'),
    CHECK ([Status]='Rejected' OR [Status]='Paid' OR [Status]='For Verification'),
    FOREIGN KEY ([EnrollmentId]) REFERENCES [dbo].[Enrollments] ([EnrollmentId])
);

