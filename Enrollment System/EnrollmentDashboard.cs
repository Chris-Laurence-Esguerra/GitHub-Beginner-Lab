using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using static Enrollment_System.DB;

namespace Enrollment_System
{
    public partial class RegistrarEnrollmentDashboard : Form
    {
        private Panel barRegistered, barEnrolled, barAssessed, barHasPayment;
        private Panel barG7, barG8, barG9, barG10;

        // ★ BAGO: placeholder text ng search box
        private const string SearchPlaceholder = "Search grade, section";

        public RegistrarEnrollmentDashboard() : this(null) { }

        private void txtSearchStudent_TextChanged(object sender, EventArgs e)
        {
            LoadGrid();
        }
        private void txtSearchStudent_Enter(object sender, EventArgs e)
        {
            if (txtSearchStudent.Text == SearchPlaceholder)
            {
                txtSearchStudent.Text = "";
                txtSearchStudent.ForeColor = Color.Black;
            }
        }

        // ★ BAGO: pag-alis sa search box na walang laman, ibabalik ang placeholder
        private void txtSearchStudent_Leave(object sender, EventArgs e)
        {
            if (txtSearchStudent.Text.Trim() == "")
            {
                txtSearchStudent.Text = SearchPlaceholder;
                txtSearchStudent.ForeColor = Color.Gray;
            }
        }
        private void pictureBox12_Click(object sender, EventArgs e)
        {

        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            EnrollmentDashboard_Load(sender, e);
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
            Nav.Go(this, new RegistrarAssessment());
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegisrtrarReports());
        }

        private void progressBar1_Click(object sender, EventArgs e)
        {

        }

        public RegistrarEnrollmentDashboard(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);
            Ui.PrepareGrid(dgvSectionCapacity);

            // Graph bars: Enrollment pipeline at Enrolled by grade level
            barRegistered = Ui.MakeBar(lblRegisteredVal);
            barEnrolled = Ui.MakeBar(lblEnrolledVal);
            barAssessed = Ui.MakeBar(lblAssessedVal);
            barHasPayment = Ui.MakeBar(lblHasPaymentVal);
            barG10 = Ui.MakeBar(lblGrade10Val);
            barG9 = Ui.MakeBar(lblGrade9Val);
            barG8 = Ui.MakeBar(lblGrade8Val);
            barG7 = Ui.MakeBar(lblGrade7Val);

            txtSearchStudent.Text = SearchPlaceholder;
            txtSearchStudent.ForeColor = Color.Gray;

            // ikonekta ang events
            this.Load -= EnrollmentDashboard_Load; this.Load += EnrollmentDashboard_Load;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            btnNewEnrollment.Click -= btnNewEnrollment_Click; btnNewEnrollment.Click += btnNewEnrollment_Click;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnEnrollment.Click -= btnEnrollment_Click; btnEnrollment.Click += btnEnrollment_Click;
            btnAssessment.Click -= btnAssessment_Click; btnAssessment.Click += btnAssessment_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }

        private void EnrollmentDashboard_Load(object sender, EventArgs e)
        {
            LoadCounts();
            LoadGrid();
        }
        private void LoadCounts()
        {
            try
            {
                DataTable t = Db.Query(@"
                    SELECT COUNT(*) AS Registered,
                           ISNULL(SUM(CASE WHEN Status = 'Enrolled' THEN 1 ELSE 0 END), 0)        AS Enrolled,
                           ISNULL(SUM(CASE WHEN AssessmentId IS NOT NULL THEN 1 ELSE 0 END), 0)   AS Assessed,
                           ISNULL(SUM(CASE WHEN TotalPaid > 0 THEN 1 ELSE 0 END), 0)              AS HasPayment,
                           ISNULL(SUM(CASE WHEN Grade = 7  AND Status = 'Enrolled' THEN 1 ELSE 0 END), 0) AS G7,
                           ISNULL(SUM(CASE WHEN Grade = 8  AND Status = 'Enrolled' THEN 1 ELSE 0 END), 0) AS G8,
                           ISNULL(SUM(CASE WHEN Grade = 9  AND Status = 'Enrolled' THEN 1 ELSE 0 END), 0) AS G9,
                           ISNULL(SUM(CASE WHEN Grade = 10 AND Status = 'Enrolled' THEN 1 ELSE 0 END), 0) AS G10
                    FROM dbo.vStudentAccounts
                    WHERE SchoolYearId = @sy AND Status <> 'Rejected'", Db.P("@sy", Db.SchoolYearId));
                DataRow r = t.Rows[0];

                int registered = Db.Int(r["Registered"]);
                ShowCount(lblRegisteredVal, barRegistered, registered, registered);
                ShowCount(lblAssessedVal, barAssessed, Db.Int(r["Assessed"]), registered);
                ShowCount(lblHasPaymentVal, barHasPayment, Db.Int(r["HasPayment"]), registered);
                ShowCount(lblEnrolledVal, barEnrolled, Db.Int(r["Enrolled"]), registered);
                
                ShowCount(lblGrade7Val, barG7, Db.Int(r["G7"]), GradeCapacity(7));
                ShowCount(lblGrade8Val, barG8, Db.Int(r["G8"]), GradeCapacity(8));
                ShowCount(lblGrade9Val, barG9, Db.Int(r["G9"]), GradeCapacity(9));
                ShowCount(lblGrade10Val, barG10, Db.Int(r["G10"]), GradeCapacity(10));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dashboard error: " + ex.Message);
            }
        }

        private int GradeCapacity(int grade)
        {
            return Db.Int(Db.Scalar("SELECT ISNULL(SUM(Capacity), 0) FROM dbo.Sections WHERE SchoolYearId = @sy AND Grade = @g",
                                    Db.P("@sy", Db.SchoolYearId), Db.P("@g", grade)));
        }

        private void ShowCount(Label label, Panel bar, int value, int max)
        {
            label.Text = value.ToString("00");
            Ui.SetBar(bar, value, max);
        }

        // ---------------- Section capacity grid ----------------
        // Walang search: listahan ng sections.  May search: mga student na tugma.
        private void LoadGrid()
        {
            try
            {
                string k = txtSearchStudent.Text.Trim();
                if (k == SearchPlaceholder) k = "";
                DataTable t;
                if (k == "")
                {
                    t = Db.Query(@"
                        SELECT sec.Grade AS [Grade], sec.SectionName AS [Section],
                               COUNT(e.EnrollmentId) AS [Filled], sec.Capacity AS [Capacity],
                               sec.Capacity - COUNT(e.EnrollmentId) AS [Available],
                               CASE WHEN COUNT(e.EnrollmentId) >= sec.Capacity THEN 'Full' ELSE 'Open' END AS [Status]
                        FROM dbo.Sections sec
                        LEFT JOIN dbo.Enrollments e ON e.SectionId = sec.SectionId AND e.Status IN ('Reserved','Enrolled')
                        WHERE sec.SchoolYearId = @sy
                        GROUP BY sec.SectionId, sec.Grade, sec.SectionName, sec.Capacity
                        ORDER BY sec.Grade, sec.SectionName", Db.P("@sy", Db.SchoolYearId));
                }
                else
                {
                    t = Db.Query(@"
                        SELECT StudentNo AS [Student No], FullName AS [Name], Grade,
                               SectionName AS [Section], EnrollmentType AS [Type], Status
                        FROM dbo.vEnrollmentList
                        WHERE SchoolYearId = @sy
                          AND (StudentNo LIKE @k OR LRN LIKE @k OR FullName LIKE @k OR SectionName LIKE @k)
                        ORDER BY FullName", Db.P("@sy", Db.SchoolYearId), Db.P("@k", "%" + k + "%"));
                }
                dgvSectionCapacity.DataSource = t;
                Ui.FormatGrid(dgvSectionCapacity);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }


        private void btnNewEnrollment_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegistarEnrollment());
        }
    }
}