CREATE TABLE [dbo].[Users] (
    [UserId]       INT            IDENTITY (1, 1) NOT NULL,
    [Username]     VARCHAR (50)   NOT NULL,
    [PasswordHash] VARCHAR (64)   NOT NULL,
    [FullName]     NVARCHAR (100) NOT NULL,
    [Role]         VARCHAR (20)   NOT NULL,
    PRIMARY KEY CLUSTERED ([UserId] ASC),
    CHECK ([Role]='Cashier' OR [Role]='Registrar'),
    UNIQUE NONCLUSTERED ([Username] ASC)
);

