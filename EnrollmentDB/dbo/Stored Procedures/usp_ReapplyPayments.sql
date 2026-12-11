
/* ---------------------------------------------------------------------
   3. STORED PROCEDURES
   --------------------------------------------------------------------- */

-- Ibinabahagi ang lahat ng "Paid" na bayad sa schedule (pinakaunang due muna)
-- at ina-update ang status: Assessed -> Reserved (>= 1,000) -> Enrolled (bayad ang Upon enrollment)
CREATE PROCEDURE dbo.usp_ReapplyPayments @EnrollmentId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @AssessmentId INT = (SELECT AssessmentId FROM dbo.Assessments WHERE EnrollmentId = @EnrollmentId);
    DECLARE @TotalPaid DECIMAL(10,2) =
        (SELECT ISNULL(SUM(Amount), 0) FROM dbo.Payments WHERE EnrollmentId = @EnrollmentId AND Status = 'Paid');
    DECLARE @Left DECIMAL(10,2) = @TotalPaid;

    IF @AssessmentId IS NULL RETURN;

    UPDATE dbo.PaymentSchedule SET AmountPaid = 0 WHERE AssessmentId = @AssessmentId;

    DECLARE @Id INT, @Due DECIMAL(10,2), @Pay DECIMAL(10,2);
    DECLARE c CURSOR LOCAL FAST_FORWARD FOR
        SELECT ScheduleId, AmountDue FROM dbo.PaymentSchedule
        WHERE AssessmentId = @AssessmentId ORDER BY InstallmentNo;
    OPEN c;
    FETCH NEXT FROM c INTO @Id, @Due;
    WHILE @@FETCH_STATUS = 0 AND @Left > 0
    BEGIN
        SET @Pay = CASE WHEN @Left >= @Due THEN @Due ELSE @Left END;
        UPDATE dbo.PaymentSchedule SET AmountPaid = @Pay WHERE ScheduleId = @Id;
        SET @Left = @Left - @Pay;
        FETCH NEXT FROM c INTO @Id, @Due;
    END
    CLOSE c;
    DEALLOCATE c;

    DECLARE @UponLeft DECIMAL(10,2) =
        (SELECT AmountDue - AmountPaid FROM dbo.PaymentSchedule WHERE AssessmentId = @AssessmentId AND InstallmentNo = 0);

    UPDATE dbo.Enrollments
    SET Status = CASE WHEN @UponLeft <= 0     THEN 'Enrolled'
                      WHEN @TotalPaid >= 1000 THEN 'Reserved'
                      ELSE 'Assessed' END
    WHERE EnrollmentId = @EnrollmentId
      AND Status IN ('Assessed','Reserved','Enrolled');
END
