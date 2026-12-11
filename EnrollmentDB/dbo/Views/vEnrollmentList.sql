
/* ---------------------------------------------------------------------
   2. VIEWS
   --------------------------------------------------------------------- */

CREATE VIEW dbo.vEnrollmentList AS
SELECT  e.EnrollmentId, e.SchoolYearId, sy.Name AS SchoolYear,
        s.StudentNo, s.LRN,
        s.LastName + ', ' + s.FirstName + ISNULL(' ' + NULLIF(s.MiddleName, ''), '') AS FullName,
        e.Grade, ISNULL(sec.SectionName, '') AS SectionName, e.SectionId,
        e.EnrollmentType, e.Status, e.DateEnrolled, e.EncodedBy
FROM dbo.Enrollments e
JOIN dbo.Students    s  ON s.StudentNo = e.StudentNo
JOIN dbo.SchoolYears sy ON sy.SchoolYearId = e.SchoolYearId
LEFT JOIN dbo.Sections sec ON sec.SectionId = e.SectionId;
