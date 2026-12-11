
CREATE VIEW dbo.vStudentAccounts AS
SELECT  v.EnrollmentId, v.SchoolYearId, v.SchoolYear, v.StudentNo, v.LRN, v.FullName,
        v.Grade, v.SectionName, v.SectionId, v.EnrollmentType, v.Status, v.DateEnrolled,
        a.AssessmentId, a.PaymentPlan,
        ISNULL(a.TotalAssessment, 0)                     AS TotalAssessment,
        ISNULL(p.Paid, 0)                                AS TotalPaid,
        ISNULL(p.Pending, 0)                             AS PendingAmount,
        ISNULL(a.TotalAssessment, 0) - ISNULL(p.Paid, 0) AS Balance,
        nd.DueDate                                       AS NextDueDate,
        nd.Remaining                                     AS NextDueAmount,
        ISNULL(od.DueNow, 0)                             AS DueNow,
        CASE WHEN a.AssessmentId IS NULL                                  THEN 'Not assessed'
             WHEN ISNULL(a.TotalAssessment, 0) - ISNULL(p.Paid, 0) <= 0    THEN 'Fully paid'
             WHEN ISNULL(od.HasOverdue, 0) = 1                             THEN 'Overdue'
             WHEN ISNULL(p.Paid, 0) = 0                                    THEN 'Unpaid'
             ELSE 'Partial' END                          AS AccountStatus
FROM dbo.vEnrollmentList v
LEFT JOIN dbo.Assessments a ON a.EnrollmentId = v.EnrollmentId
OUTER APPLY (SELECT SUM(CASE WHEN Status = 'Paid' THEN Amount ELSE 0 END)             AS Paid,
                    SUM(CASE WHEN Status = 'For Verification' THEN Amount ELSE 0 END) AS Pending
             FROM dbo.Payments WHERE EnrollmentId = v.EnrollmentId) p
OUTER APPLY (SELECT TOP 1 DueDate, AmountDue - AmountPaid AS Remaining
             FROM dbo.PaymentSchedule
             WHERE AssessmentId = a.AssessmentId AND AmountPaid < AmountDue
             ORDER BY InstallmentNo) nd
OUTER APPLY (SELECT SUM(AmountDue - AmountPaid) AS DueNow,
                    MAX(CASE WHEN InstallmentNo > 0 AND DueDate < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS HasOverdue
             FROM dbo.PaymentSchedule
             WHERE AssessmentId = a.AssessmentId AND AmountPaid < AmountDue
               AND DueDate <= CAST(GETDATE() AS DATE)) od;
