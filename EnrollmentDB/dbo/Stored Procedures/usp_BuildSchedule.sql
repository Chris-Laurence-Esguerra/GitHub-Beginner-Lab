
-- Gumagawa ng payment schedule mula sa assessment.
-- Upon enrollment + 10 buwanang hulog (Sept 15 hanggang June 15).
CREATE PROCEDURE dbo.usp_BuildSchedule @AssessmentId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Total DECIMAL(10,2), @Upon DECIMAL(10,2), @Plan VARCHAR(30),
            @Enrolled DATE, @SyStart DATE, @EnrollmentId INT;

    SELECT @Total = a.TotalAssessment, @Upon = a.UponEnrollment, @Plan = a.PaymentPlan,
           @Enrolled = e.DateEnrolled, @SyStart = sy.StartDate, @EnrollmentId = e.EnrollmentId
    FROM dbo.Assessments a
    JOIN dbo.Enrollments e  ON e.EnrollmentId = a.EnrollmentId
    JOIN dbo.SchoolYears sy ON sy.SchoolYearId = e.SchoolYearId
    WHERE a.AssessmentId = @AssessmentId;

    DELETE FROM dbo.PaymentSchedule WHERE AssessmentId = @AssessmentId;

    INSERT INTO dbo.PaymentSchedule (AssessmentId, InstallmentNo, Description, DueDate, AmountDue)
    VALUES (@AssessmentId, 0, 'Upon enrollment', @Enrolled, @Upon);

    IF @Plan <> 'Full payment'
    BEGIN
        DECLARE @n INT = 10, @i INT = 1;                 -- bilang ng installments
        DECLARE @Rest DECIMAL(10,2) = @Total - @Upon;
        DECLARE @Monthly DECIMAL(10,2) = ROUND(@Rest / @n, 2);
        DECLARE @First DATE = DATEFROMPARTS(YEAR(@SyStart), 9, 15);   -- unang due: Sept 15
        -- late enrollee: ang unang hulog ay sa ika-15 ng susunod na buwan pagkatapos mag-enroll
        IF @First <= @Enrolled
            SET @First = DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(@Enrolled), MONTH(@Enrolled), 15));

        WHILE @i <= @n
        BEGIN
            INSERT INTO dbo.PaymentSchedule (AssessmentId, InstallmentNo, Description, DueDate, AmountDue)
            VALUES (@AssessmentId, @i, 'Installment ' + CAST(@i AS VARCHAR(2)),
                    DATEADD(MONTH, @i - 1, @First),
                    CASE WHEN @i = @n THEN @Rest - @Monthly * (@n - 1) ELSE @Monthly END);
            SET @i = @i + 1;
        END
    END

    EXEC dbo.usp_ReapplyPayments @EnrollmentId;
END
