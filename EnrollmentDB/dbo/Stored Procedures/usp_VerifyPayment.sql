
-- Cashier: i-verify ang payment
CREATE PROCEDURE dbo.usp_VerifyPayment @PaymentId INT, @VerifiedBy NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @EnrollmentId INT = (SELECT EnrollmentId FROM dbo.Payments WHERE PaymentId = @PaymentId);

    UPDATE dbo.Payments
    SET Status = 'Paid', VerifiedBy = @VerifiedBy, VerifiedAt = GETDATE()
    WHERE PaymentId = @PaymentId AND Status = 'For Verification';

    EXEC dbo.usp_ReapplyPayments @EnrollmentId;
END
