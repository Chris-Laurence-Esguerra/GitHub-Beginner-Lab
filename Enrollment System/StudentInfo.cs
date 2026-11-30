using System;
using System.Collections.Generic;
using System.Data;
using static Enrollment_System.DB;

namespace Enrollment_System
{
    public static class StudentInfo
    {
        private static string D(object o)
        {
            return (o == null || o == DBNull.Value) ? "—" : Convert.ToDateTime(o).ToString("MMM d, yyyy");
        }

        public static int FindEnrollmentId(string studentNo)
        {
            return Db.Int(Db.Scalar(
                "SELECT TOP 1 EnrollmentId FROM dbo.Enrollments WHERE StudentNo = @s AND SchoolYearId = @sy",
                Db.P("@s", studentNo), Db.P("@sy", Db.SchoolYearId)));
        }

        // ---------- View (Student Management Actions) / Enrollment form ----------
        public static List<PrintLine> EnrollmentLines(int enrollmentId)
        {
            List<PrintLine> L = new List<PrintLine>();
            DataTable t = Db.Query(@"
                SELECT v.*, s.BirthDate, s.Sex, s.ContactNo, s.Address, s.GuardianName, s.GuardianRelationship,
                       s.GuardianContactNo, e.PreviousSchool, e.SchoolID, e.SchoolAddress, e.SchoolType, e.EncodedBy,
                       a.TuitionFee, a.MiscFee, a.OtherFees, a.RegistrationFee, a.UponEnrollment, a.AssessedBy, a.AssessedAt,
                       r.EnrollmentId AS ReqId, r.Form137, r.PsaBirthCert, r.GoodMoral, r.IdPicture, r.CertOfCompletion
                FROM dbo.vStudentAccounts v
                JOIN dbo.Students s    ON s.StudentNo = v.StudentNo
                JOIN dbo.Enrollments e ON e.EnrollmentId = v.EnrollmentId
                LEFT JOIN dbo.Assessments a  ON a.EnrollmentId = v.EnrollmentId
                LEFT JOIN dbo.Requirements r ON r.EnrollmentId = v.EnrollmentId
                WHERE v.EnrollmentId = @id", Db.P("@id", enrollmentId));
            if (t.Rows.Count == 0) { L.Add(PrintLine.W("Walang record.", "")); return L; }
            DataRow r = t.Rows[0];

            DateTime bd = Convert.ToDateTime(r["BirthDate"]);
            int age = DateTime.Today.Year - bd.Year - (DateTime.Today.DayOfYear < bd.DayOfYear ? 1 : 0);

            L.Add(PrintLine.H("STUDENT INFORMATION"));
            L.Add(PrintLine.N("Student No.", Db.Str(r["StudentNo"])));
            L.Add(PrintLine.N("LRN", Db.Str(r["LRN"])));
            L.Add(PrintLine.B("Name", Db.Str(r["FullName"])));
            L.Add(PrintLine.N("Birthdate / Age", bd.ToString("MMM d, yyyy") + "  (" + age + " y/o)"));
            L.Add(PrintLine.N("Sex", Db.Str(r["Sex"])));
            L.Add(PrintLine.N("Contact no.", Db.Str(r["ContactNo"])));
            L.Add(PrintLine.N("Address", Db.Str(r["Address"])));
            L.Add(PrintLine.N("Guardian", Db.Str(r["GuardianName"]) + " (" + Db.Str(r["GuardianRelationship"]) + ")"));
            L.Add(PrintLine.N("Guardian contact no.", Db.Str(r["GuardianContactNo"])));

            L.Add(PrintLine.H("ENROLLMENT"));
            L.Add(PrintLine.N("School year", Db.Str(r["SchoolYear"])));
            L.Add(PrintLine.N("Grade / Section", "Grade " + r["Grade"] + " — " + (Db.Str(r["SectionName"]) == "" ? "(wala pa)" : Db.Str(r["SectionName"]))));
            L.Add(PrintLine.N("Enrollment type", Db.Str(r["EnrollmentType"])));
            L.Add(PrintLine.B("Status", Db.Str(r["Status"])));
            L.Add(PrintLine.N("Date of enrollment", D(r["DateEnrolled"])));
            L.Add(PrintLine.N("Encoded by", Db.Str(r["EncodedBy"])));
            L.Add(PrintLine.N("Previous school", Db.Str(r["PreviousSchool"])));
            L.Add(PrintLine.N("School ID / Type", Db.Str(r["SchoolID"]) + " / " + Db.Str(r["SchoolType"])));
            L.Add(PrintLine.N("School address", Db.Str(r["SchoolAddress"])));

            L.Add(PrintLine.H("REQUIREMENTS"));
            if (r["ReqId"] == DBNull.Value)
            {
                L.Add(PrintLine.W("Hindi pa na-check sa Assessment", ""));
            }
            else
            {
                AddReq(L, "Form 137", r["Form137"]);
                AddReq(L, "PSA Birth Certificate (photocopy)", r["PsaBirthCert"]);
                AddReq(L, "Certificate of Good Moral Character", r["GoodMoral"]);
                AddReq(L, "2x2 ID picture (2 pcs)", r["IdPicture"]);
                AddReq(L, "Certificate of Completion (Grade 6)", r["CertOfCompletion"]);
            }

            L.Add(PrintLine.H("ASSESSMENT"));
            if (r["AssessmentId"] == DBNull.Value)
            {
                L.Add(PrintLine.W("Hindi pa na-assess", ""));
            }
            else
            {
                L.Add(PrintLine.N("Payment plan", Db.Str(r["PaymentPlan"])));
                L.Add(PrintLine.N("Tuition fee", Ui.Peso(Db.Dec(r["TuitionFee"]))));
                L.Add(PrintLine.N("Miscellaneous fee", Ui.Peso(Db.Dec(r["MiscFee"]))));
                L.Add(PrintLine.N("Other school fees", Ui.Peso(Db.Dec(r["OtherFees"]))));
                L.Add(PrintLine.N("Registration fee", Ui.Peso(Db.Dec(r["RegistrationFee"]))));
                L.Add(PrintLine.B("Total assessment", Ui.Peso(Db.Dec(r["TotalAssessment"]))));
                L.Add(PrintLine.N("Total paid", Ui.Peso(Db.Dec(r["TotalPaid"]))));
                L.Add(PrintLine.B("Balance", Ui.Peso(Db.Dec(r["Balance"]))));
                L.Add(PrintLine.N("Account status", Db.Str(r["AccountStatus"])));
                L.Add(PrintLine.N("Assessed by", Db.Str(r["AssessedBy"]) + " · " + D(r["AssessedAt"])));
                AddSchedule(L, Db.Int(r["AssessmentId"]));
            }
            return L;
        }

        private static void AddReq(List<PrintLine> L, string name, object value)
        {
            bool ok = value != DBNull.Value && Convert.ToBoolean(value);
            L.Add(ok ? PrintLine.N(name, "Submitted") : PrintLine.W(name, "KULANG — kailangang dalhin"));
        }

        private static void AddSchedule(List<PrintLine> L, int assessmentId)
        {
            DataTable s = Db.Query(@"SELECT InstallmentNo, Description, DueDate, AmountDue, AmountPaid
                                     FROM dbo.PaymentSchedule WHERE AssessmentId = @a ORDER BY InstallmentNo",
                                   Db.P("@a", assessmentId));
            L.Add(PrintLine.H("PAYMENT SCHEDULE"));
            foreach (DataRow x in s.Rows)
            {
                decimal due = Db.Dec(x["AmountDue"]), paid = Db.Dec(x["AmountPaid"]);
                DateTime dd = Convert.ToDateTime(x["DueDate"]);
                string status = paid >= due ? "Paid"
                              : paid > 0 ? "Partial"
                              : (Db.Int(x["InstallmentNo"]) > 0 && dd < DateTime.Today) ? "OVERDUE"
                              : "Due";
                string left = Db.Str(x["Description"]) + "  (" + dd.ToString("MMM d, yyyy") + ")";
                string right = due.ToString("N2") + "   " + status;
                L.Add(status == "OVERDUE" ? PrintLine.W(left, right) : PrintLine.N(left, right));
            }
        }

        // ---------- Statement of Account ----------
        public static List<PrintLine> SoaLines(int enrollmentId)
        {
            List<PrintLine> L = new List<PrintLine>();
            DataTable t = Db.Query("SELECT * FROM dbo.vStudentAccounts WHERE EnrollmentId = @id", Db.P("@id", enrollmentId));
            if (t.Rows.Count == 0) { L.Add(PrintLine.W("Walang record.", "")); return L; }
            DataRow r = t.Rows[0];

            L.Add(PrintLine.H("STUDENT"));
            L.Add(PrintLine.B("Name", Db.Str(r["FullName"])));
            L.Add(PrintLine.N("Student No.", Db.Str(r["StudentNo"])));
            L.Add(PrintLine.N("Grade / Section", "Grade " + r["Grade"] + " — " + Db.Str(r["SectionName"])));
            L.Add(PrintLine.N("School year", Db.Str(r["SchoolYear"])));
            L.Add(PrintLine.N("Payment plan", Db.Str(r["PaymentPlan"])));
            L.Add(PrintLine.N("As of", DateTime.Today.ToString("MMM d, yyyy")));

            if (r["AssessmentId"] == DBNull.Value)
            {
                L.Add(PrintLine.W("Hindi pa na-assess ang student.", ""));
                return L;
            }

            decimal pending = Db.Dec(r["PendingAmount"]);
            L.Add(PrintLine.H("ACCOUNT SUMMARY"));
            L.Add(PrintLine.N("Total assessment", Ui.Peso(Db.Dec(r["TotalAssessment"]))));
            L.Add(PrintLine.N("Less: payments (verified)", "(" + Ui.Peso(Db.Dec(r["TotalPaid"])) + ")"));
            if (pending > 0) L.Add(PrintLine.N("Payments for verification", Ui.Peso(pending)));
            L.Add(PrintLine.B("BALANCE", Ui.Peso(Db.Dec(r["Balance"]))));
            L.Add(PrintLine.B("AMOUNT DUE NOW", Ui.Peso(Db.Dec(r["DueNow"]))));
            L.Add(PrintLine.N("Next due", r["NextDueDate"] == DBNull.Value ? "—"
                  : D(r["NextDueDate"]) + "  ·  " + Ui.Peso(Db.Dec(r["NextDueAmount"]))));
            L.Add(PrintLine.N("Account status", Db.Str(r["AccountStatus"])));

            AddSchedule(L, Db.Int(r["AssessmentId"]));

            DataTable h = Db.Query(@"SELECT ReceiptNo, RecordedAt, Description, Method, Amount, Status
                                     FROM dbo.Payments WHERE EnrollmentId = @id ORDER BY RecordedAt",
                                   Db.P("@id", enrollmentId));
            L.Add(PrintLine.H("PAYMENT HISTORY"));
            if (h.Rows.Count == 0) L.Add(PrintLine.N("Wala pang bayad", ""));
            foreach (DataRow x in h.Rows)
            {
                L.Add(PrintLine.N("OR " + x["ReceiptNo"] + "  " + D(x["RecordedAt"]) + "  " + x["Description"] + " (" + x["Method"] + ")",
                                  Db.Dec(x["Amount"]).ToString("N2") + "   " + x["Status"]));
            }
            return L;
        }

        // ---------- Official Receipt ----------
        public static List<PrintLine> ReceiptLines(int paymentId)
        {
            List<PrintLine> L = new List<PrintLine>();
            DataTable t = Db.Query(@"
                SELECT p.*, v.StudentNo, v.FullName, v.Grade, v.SectionName, v.SchoolYear, v.PaymentPlan, v.Balance
                FROM dbo.Payments p JOIN dbo.vStudentAccounts v ON v.EnrollmentId = p.EnrollmentId
                WHERE p.PaymentId = @id", Db.P("@id", paymentId));
            if (t.Rows.Count == 0) { L.Add(PrintLine.W("Walang receipt.", "")); return L; }
            DataRow r = t.Rows[0];
            string status = Db.Str(r["Status"]);

            L.Add(PrintLine.B("OR No.", Db.Str(r["ReceiptNo"])));
            L.Add(PrintLine.N("Date", Convert.ToDateTime(r["RecordedAt"]).ToString("MMM d, yyyy h:mm tt")));
            if (status == "Paid") L.Add(PrintLine.N("Status", "PAID / VERIFIED"));
            else if (status == "Rejected") L.Add(PrintLine.W("Status", "REJECTED — " + Db.Str(r["RejectReason"])));
            else L.Add(PrintLine.W("Status", "FOR VERIFICATION"));

            L.Add(PrintLine.H("RECEIVED FROM"));
            L.Add(PrintLine.B("Name", Db.Str(r["FullName"])));
            L.Add(PrintLine.N("Student No.", Db.Str(r["StudentNo"])));
            L.Add(PrintLine.N("Grade / Section", "Grade " + r["Grade"] + " — " + Db.Str(r["SectionName"])));
            L.Add(PrintLine.N("School year / Plan", Db.Str(r["SchoolYear"]) + " / " + Db.Str(r["PaymentPlan"])));

            L.Add(PrintLine.H("PAYMENT"));
            L.Add(PrintLine.N(Db.Str(r["Description"]), Db.Dec(r["Amount"]).ToString("N2")));
            L.Add(PrintLine.B("TOTAL", Ui.Peso(Db.Dec(r["Amount"]))));
            L.Add(PrintLine.N("Method", Db.Str(r["Method"])));
            if (Db.Str(r["ReferenceNo"]) != "") L.Add(PrintLine.N("Reference no.", Db.Str(r["ReferenceNo"])));
            if (r["CashTendered"] != DBNull.Value && Db.Str(r["Method"]) == "Cash")
            {
                L.Add(PrintLine.N("Cash tendered", Ui.Peso(Db.Dec(r["CashTendered"]))));
                L.Add(PrintLine.N("Change", Ui.Peso(Db.Dec(r["ChangeAmount"]))));
            }
            L.Add(PrintLine.B("Remaining balance", Ui.Peso(Db.Dec(r["Balance"]))));
            L.Add(PrintLine.Sep());
            L.Add(PrintLine.N("Received by", Db.Str(r["RecordedBy"])));
            if (Db.Str(r["VerifiedBy"]) != "") L.Add(PrintLine.N("Verified by", Db.Str(r["VerifiedBy"])));
            return L;
        }
    }
}
