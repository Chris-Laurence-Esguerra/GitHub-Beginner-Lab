using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class RegistrarAssessment : Form
    {
        private int enrollmentId;
        private int grade;
        private string studentNo = "";
        private DateTime dateEnrolled = DateTime.Today;
        private int currentSectionId;
        private string savedPlan;
        private bool hasPayments;

        // laman ng cmbSection
        private class SectionItem
        {
            public int Id; public string Name; public int Capacity; public int Filled;
            public int Available { get { return Capacity - Filled; } }
            public override string ToString() { return Name + "  (" + Filled + "/" + Capacity + ")"; }
        }

        public RegistrarAssessment() : this(null) { }
        public RegistrarAssessment(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);

            txtStudentLRN.ReadOnly = true;
            txtName.ReadOnly = true;
            txtGrade.ReadOnly = true;
            txtType.ReadOnly = true;
            cmbSection.DropDownStyle = ComboBoxStyle.DropDownList;

            // ikonekta ang events
            this.Load -= RegistrarAssessment_Load; this.Load += RegistrarAssessment_Load;
            txtSearchStudent.KeyDown -= txtSearchStudent_TextChanged; txtSearchStudent.KeyDown += txtSearchStudent_TextChanged;
            rbFullPayment.CheckedChanged -= rbFullPayment_CheckedChanged; rbFullPayment.CheckedChanged += rbFullPayment_CheckedChanged;
            rbLowMonthlyDp.CheckedChanged -= rbLowMonthlyDp_CheckedChanged; rbLowMonthlyDp.CheckedChanged += rbLowMonthlyDp_CheckedChanged;
            rbLowDpMonthly.CheckedChanged -= rbLowDpMonthly_CheckedChanged; rbLowDpMonthly.CheckedChanged += rbLowDpMonthly_CheckedChanged;
            cmbSection.SelectedIndexChanged -= cmbSection_SelectedIndexChanged; cmbSection.SelectedIndexChanged += cmbSection_SelectedIndexChanged;
            btnSaveAssessment.Click -= btnSaveAssessment_Click; btnSaveAssessment.Click += btnSaveAssessment_Click;
            btnPrintAssessment.Click -= btnPrintAssessment_Click; btnPrintAssessment.Click += btnPrintAssessment_Click;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnEnrollment.Click -= btnEnrollment_Click; btnEnrollment.Click += btnEnrollment_Click;
            btnAssessment.Click -= btnAssessment_Click; btnAssessment.Click += btnAssessment_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }

        private void RegistrarAssessment_Load(object sender, EventArgs e)
        {
            ShowFees();
            if (enrollmentId == 0) ClearStudent();
        }
        private void ShowFees()
        {
            lblTuitionFeeVal.Text = Billing.TuitionFee.ToString("N2");
            lblMiscFeeVal.Text = Billing.MiscFee.ToString("N2");
            Ui.SetText(this, Billing.OtherFees.ToString("N2"), "lblOtherFeesVal", "lblOtherFeeVal", "lblOtherFeesTitle");
            lblRegFeeVal.Text = Billing.RegistrationFee.ToString("N2");
            lblTotalAssessmentVal.Text = Billing.Total.ToString("N2");
        }

        private void ClearStudent()
        {
            enrollmentId = 0; grade = 0; studentNo = ""; currentSectionId = 0; savedPlan = null; hasPayments = false;
            txtStudentLRN.Clear(); txtName.Clear(); txtGrade.Clear(); txtType.Clear();
            chkForm137.Checked = false; chkPsaBirthCert.Checked = false; chkGoodMoral.Checked = false;
            chkIdPicture.Checked = false; chkCertOfCompletion.Checked = false;
            rbFullPayment.Checked = false; rbLowMonthlyDp.Checked = false; rbLowDpMonthly.Checked = false;
            cmbSection.Items.Clear();
            ShowCapacity();
            RefreshSchedule();
        }

        private void txtSearchStudent_TextChanged(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;

            string k = txtSearchStudent.Text.Trim();
            if (k == "") { MessageBox.Show("Enter a name, Student ID, or LRN."); return; }

            DataTable t = Db.Query(@"
                SELECT EnrollmentId, StudentNo AS [Student No], LRN, FullName AS [Name], Grade,
                       EnrollmentType AS [Type], Status
                FROM dbo.vEnrollmentList
                WHERE SchoolYearId = @sy AND Status <> 'Rejected'
                  AND (StudentNo LIKE @k OR LRN LIKE @k OR FullName LIKE @k)
                ORDER BY CASE Status WHEN 'Pending' THEN 0 ELSE 1 END, FullName",
                Db.P("@sy", Db.SchoolYearId), Db.P("@k", "%" + k + "%"));

            if (t.Rows.Count == 0) { MessageBox.Show("No student found. Make sure the student has been saved in Enrollment first."); return; }
            DataRow r = Ui.PickRow(t, "Select a student");
            if (r != null) LoadEnrollment(Convert.ToInt32(r["EnrollmentId"]));
        }
        public void LoadStudent(string no)
        {
            int id = StudentInfo.FindEnrollmentId(no);
            if (id > 0) LoadEnrollment(id);
        }

        // Ilalagay ang info sa txtStudentLRN, txtName, txtGrade, txtType + requirements + plan + section
        private void LoadEnrollment(int id)
        {
            DataTable t = Db.Query(@"
                SELECT v.*, a.PaymentPlan, r.EnrollmentId AS ReqId, r.Form137, r.PsaBirthCert, r.GoodMoral, r.IdPicture, r.CertOfCompletion,
                       (SELECT COUNT(*) FROM dbo.Payments p WHERE p.EnrollmentId = v.EnrollmentId AND p.Status <> 'Rejected') AS PayCount
                FROM dbo.vEnrollmentList v
                LEFT JOIN dbo.Assessments a  ON a.EnrollmentId = v.EnrollmentId
                LEFT JOIN dbo.Requirements r ON r.EnrollmentId = v.EnrollmentId
                WHERE v.EnrollmentId = @id", Db.P("@id", id));
            if (t.Rows.Count == 0) return;
            DataRow r = t.Rows[0];

            ClearStudent();
            enrollmentId = id;
            studentNo = Db.Str(r["StudentNo"]);
            grade = Db.Int(r["Grade"]);
            dateEnrolled = Convert.ToDateTime(r["DateEnrolled"]);
            currentSectionId = Db.Int(r["SectionId"]);
            hasPayments = Db.Int(r["PayCount"]) > 0;

            txtStudentLRN.Text = Db.Str(r["LRN"]);
            txtName.Text = Db.Str(r["FullName"]);
            txtGrade.Text = "Grade " + grade;
            txtType.Text = Db.Str(r["EnrollmentType"]);

            if (r["ReqId"] != DBNull.Value)
            {
                chkForm137.Checked = Convert.ToBoolean(r["Form137"]);
                chkPsaBirthCert.Checked = Convert.ToBoolean(r["PsaBirthCert"]);
                chkGoodMoral.Checked = Convert.ToBoolean(r["GoodMoral"]);
                chkIdPicture.Checked = Convert.ToBoolean(r["IdPicture"]);
                chkCertOfCompletion.Checked = Convert.ToBoolean(r["CertOfCompletion"]);
            }

            savedPlan = r["PaymentPlan"] == DBNull.Value ? null : r["PaymentPlan"].ToString();
            rbFullPayment.Checked = savedPlan == Billing.PlanFull;
            rbLowMonthlyDp.Checked = savedPlan == Billing.PlanLowMonthlyDp;
            rbLowDpMonthly.Checked = savedPlan == Billing.PlanLowDpMonthly;

            LoadSections();
            RefreshSchedule();
        }

        // ---------------- Section assignment ----------------
        private void LoadSections()
        {
            cmbSection.Items.Clear();
            DataTable t = Db.Query(@"
                SELECT sec.SectionId, sec.SectionName, sec.Capacity,
                       (SELECT COUNT(*) FROM dbo.Enrollments e
                        WHERE e.SectionId = sec.SectionId AND e.Status IN ('Reserved','Enrolled')
                          AND e.EnrollmentId <> @id) AS Filled
                FROM dbo.Sections sec
                WHERE sec.SchoolYearId = @sy AND sec.Grade = @g
                ORDER BY sec.SectionName",
                Db.P("@id", enrollmentId), Db.P("@sy", Db.SchoolYearId), Db.P("@g", grade));

            foreach (DataRow r in t.Rows)
            {
                SectionItem item = new SectionItem();
                item.Id = Db.Int(r["SectionId"]);
                item.Name = Db.Str(r["SectionName"]);
                item.Capacity = Db.Int(r["Capacity"]);
                item.Filled = Db.Int(r["Filled"]);
                cmbSection.Items.Add(item);
                if (item.Id == currentSectionId) cmbSection.SelectedItem = item;
            }
            ShowCapacity();
        }

        private void cmbSection_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowCapacity();
        }
        private void ShowCapacity()
        {
            SectionItem s = cmbSection.SelectedItem as SectionItem;
            lblCapacityVal.Text = s == null ? "00" : s.Capacity.ToString();
            lblFilledVal.Text = s == null ? "00" : s.Filled.ToString();
            lblAvailableVal.Text = s == null ? "00" : s.Available.ToString();
        }

        // ---------------- Payment method / plan ----------------
        private void rbFullPayment_CheckedChanged(object sender, EventArgs e) { RefreshSchedule(); }
        private void rbLowMonthlyDp_CheckedChanged(object sender, EventArgs e) { RefreshSchedule(); }
        private void rbLowDpMonthly_CheckedChanged(object sender, EventArgs e) { RefreshSchedule(); }

        private string SelectedPlan()
        {
            if (rbFullPayment.Checked) return Billing.PlanFull;
            if (rbLowMonthlyDp.Checked) return Billing.PlanLowMonthlyDp;
            if (rbLowDpMonthly.Checked) return Billing.PlanLowDpMonthly;
            return null;
        }

        // Payment schedule: Upon enrollment + Installment 1-3 (Full payment = 0 ang installments)
        private void RefreshSchedule()
        {
            Label[] due = { lblDueInstallment1, lblDueInstallment2, lblDueInstallment3 };
            Label[] amt = { lblAmountInstallment1, lblAmountInstallment2, lblAmountInstallment3 };
            string plan = SelectedPlan();

            if (plan == null)
            {
                lblDueUponEnrollment.Text = "—";
                lblAmountUponEnrollment.Text = "0.00";
                for (int i = 0; i < 3; i++) { due[i].Text = "—"; amt[i].Text = "0.00"; }
                return;
            }

            List<Billing.Item> sched = Billing.Schedule(plan, dateEnrolled, Db.SchoolYearStart);
            lblDueUponEnrollment.Text = sched[0].DueDate.ToString("MMM d, yyyy");
            lblAmountUponEnrollment.Text = sched[0].Amount.ToString("N2");

            for (int i = 0; i < 3; i++)
            {
                if (plan == Billing.PlanFull || sched.Count <= i + 1)
                {
                    due[i].Text = "—";
                    amt[i].Text = "0.00";
                }
                else
                {
                    due[i].Text = sched[i + 1].DueDate.ToString("MMM d, yyyy");
                    amt[i].Text = sched[i + 1].Amount.ToString("N2");
                }
            }
        }

        private void btnSaveAssessment_Click(object sender, EventArgs e)
        {
            if (enrollmentId == 0) { MessageBox.Show("Please search for a student first (type in the Search box, then press Enter)."); return; }
            string plan = SelectedPlan();
            if (plan == null) { MessageBox.Show("Please select a Payment method / plan."); return; }
            SectionItem sec = cmbSection.SelectedItem as SectionItem;
            if (sec == null) { MessageBox.Show("Please select a Section."); return; }
            if (sec.Available <= 0 && sec.Id != currentSectionId)
            {
                MessageBox.Show("Section " + sec.Name + " is already full. Please choose another one.", "Section full", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (hasPayments && savedPlan != null && plan != savedPlan)
            {
                MessageBox.Show("The student already has payments, so the payment plan can no longer be changed (" + savedPlan + ").",
                                "Payment plan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection con = AppConnection.GetConnection())
                {
                    con.Open();
                    using (SqlTransaction tr = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Requirements
                            Db.Cmd(con, tr, @"
                                IF EXISTS (SELECT 1 FROM dbo.Requirements WHERE EnrollmentId = @id)
                                    UPDATE dbo.Requirements SET Form137 = @f1, PsaBirthCert = @f2, GoodMoral = @f3,
                                           IdPicture = @f4, CertOfCompletion = @f5, UpdatedAt = GETDATE()
                                    WHERE EnrollmentId = @id
                                ELSE
                                    INSERT INTO dbo.Requirements (EnrollmentId, Form137, PsaBirthCert, GoodMoral, IdPicture, CertOfCompletion)
                                    VALUES (@id, @f1, @f2, @f3, @f4, @f5)",
                                Db.P("@id", enrollmentId), Db.P("@f1", chkForm137.Checked), Db.P("@f2", chkPsaBirthCert.Checked),
                                Db.P("@f3", chkGoodMoral.Checked), Db.P("@f4", chkIdPicture.Checked),
                                Db.P("@f5", chkCertOfCompletion.Checked)).ExecuteNonQuery();

                            // 2. Section + status (Pending -> Assessed)
                            Db.Cmd(con, tr, @"
                                UPDATE dbo.Enrollments
                                SET SectionId = @sec, Status = CASE WHEN Status = 'Pending' THEN 'Assessed' ELSE Status END
                                WHERE EnrollmentId = @id",
                                Db.P("@sec", sec.Id), Db.P("@id", enrollmentId)).ExecuteNonQuery();

                            // 3. Assessment of fees
                            int assessmentId = Convert.ToInt32(Db.Cmd(con, tr, @"
                                IF EXISTS (SELECT 1 FROM dbo.Assessments WHERE EnrollmentId = @id)
                                    UPDATE dbo.Assessments SET PaymentPlan = @plan, TuitionFee = @t, MiscFee = @m, OtherFees = @o,
                                           RegistrationFee = @r, TotalAssessment = @total, UponEnrollment = @upon,
                                           AssessedBy = @by, AssessedAt = GETDATE()
                                    WHERE EnrollmentId = @id
                                ELSE
                                    INSERT INTO dbo.Assessments (EnrollmentId, PaymentPlan, TuitionFee, MiscFee, OtherFees,
                                           RegistrationFee, TotalAssessment, UponEnrollment, AssessedBy)
                                    VALUES (@id, @plan, @t, @m, @o, @r, @total, @upon, @by);
                                SELECT AssessmentId FROM dbo.Assessments WHERE EnrollmentId = @id;",
                                Db.P("@id", enrollmentId), Db.P("@plan", plan), Db.P("@t", Billing.TuitionFee),
                                Db.P("@m", Billing.MiscFee), Db.P("@o", Billing.OtherFees), Db.P("@r", Billing.RegistrationFee),
                                Db.P("@total", Billing.Total), Db.P("@upon", Billing.UponEnrollment(plan)),
                                Db.P("@by", Session.Display)).ExecuteScalar());

                            // 4. Payment schedule
                            Db.Cmd(con, tr, "EXEC dbo.usp_BuildSchedule @a", Db.P("@a", assessmentId)).ExecuteNonQuery();

                            tr.Commit();
                        }
                        catch
                        {
                            tr.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string missing = MissingRequirements();
            MessageBox.Show("Assessment saved for " + txtName.Text + ".\n\n" +
                            "Section: " + sec.Name + "\nPlan: " + plan + "\nUpon enrollment: " + Ui.Peso(Billing.UponEnrollment(plan)) +
                            (missing == "" ? "" : "\n\nMissing requirements:\n" + missing) +
                            "\n\nNEXT: Cashier → Student Management to pay the ₱1,000 registration fee.",
                            "Assessment saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadEnrollment(enrollmentId);
        }

        private string MissingRequirements()
        {
            string s = "";
            CheckBox[] reqs = { chkForm137, chkPsaBirthCert, chkGoodMoral, chkIdPicture, chkCertOfCompletion };
            foreach (CheckBox c in reqs)
                if (!c.Checked) s += "• " + c.Text + "\n";
            return s.TrimEnd();
        }

        private void btnPrintAssessment_Click(object sender, EventArgs e)
        {
            if (enrollmentId == 0) { MessageBox.Show("Please search for a student first."); return; }
            string plan = SelectedPlan();
            SectionItem sec = cmbSection.SelectedItem as SectionItem;

            List<PrintLine> L = new List<PrintLine>();
            L.Add(PrintLine.H("STUDENT"));
            L.Add(PrintLine.N("Student No. / LRN", studentNo + " / " + txtStudentLRN.Text));
            L.Add(PrintLine.B("Name", txtName.Text));
            L.Add(PrintLine.N("Grade / Section", txtGrade.Text + " — " + (sec == null ? "(not assigned yet)" : sec.Name)));
            L.Add(PrintLine.N("Enrollment type", txtType.Text));

            L.Add(PrintLine.H("REQUIREMENTS"));
            CheckBox[] reqs = { chkForm137, chkPsaBirthCert, chkGoodMoral, chkIdPicture, chkCertOfCompletion };
            foreach (CheckBox c in reqs)
                L.Add(c.Checked ? PrintLine.N(c.Text, "Submitted") : PrintLine.W(c.Text, "MISSING — must be submitted"));

            L.Add(PrintLine.H("ASSESSMENT OF FEES"));
            L.Add(PrintLine.N("Tuition fee", Billing.TuitionFee.ToString("N2")));
            L.Add(PrintLine.N("Miscellaneous fee", Billing.MiscFee.ToString("N2")));
            L.Add(PrintLine.N("Other school fees", Billing.OtherFees.ToString("N2")));
            L.Add(PrintLine.N("Registration fee", Billing.RegistrationFee.ToString("N2")));
            L.Add(PrintLine.B("TOTAL ASSESSMENT", Ui.Peso(Billing.Total)));

            L.Add(PrintLine.H("PAYMENT PLAN: " + (plan ?? "(none selected yet)")));
            if (plan != null)
                foreach (Billing.Item i in Billing.Schedule(plan, dateEnrolled, Db.SchoolYearStart))
                    L.Add(PrintLine.N(i.Description + "  (" + i.DueDate.ToString("MMM d, yyyy") + ")", i.Amount.ToString("N2")));

            L.Add(PrintLine.Sep());
            L.Add(PrintLine.N("Please pay the ₱1,000 registration fee at the Cashier to reserve your slot.", ""));
            L.Add(PrintLine.N("Assessed by", Session.Display));

            Printer.PrintLines("ASSESSMENT SLIP", L);
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegistrarEnrollmentDashboard());
        }

        private void btnStudent_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegistrarStudentManagement());
        }

        private void btnEnrollment_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegistarEnrollment());
        }

        private void btnAssessment_Click(object sender, EventArgs e)
        {

        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegisrtrarReports());
        }

        private void txtSearchStudent_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
