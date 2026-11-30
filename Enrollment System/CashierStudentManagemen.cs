using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class CashierStudentManagemen : Form
    {
        private GridPager pager;
        private DataTable schoolYears;
        private const string SearchPlaceholder = "Search name, Student ID., LRN";


        public CashierStudentManagemen() : this(null) { }
        public CashierStudentManagemen(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);

            pager = new GridPager(this, dataGridView1studentmanagement, 10);

            Ui.Combo(cmbFilterGrade, "All grades", "Grade 7", "Grade 8", "Grade 9", "Grade 10");
            Ui.Combo(cmbFilterSection, "All sections");
            Ui.Combo(cmbFilterStatus, "All status", "Not assessed", "Unpaid", "Partial", "Overdue", "Fully paid");
            LoadSchoolYears();

            txtSearchStudent.Text = SearchPlaceholder;
            txtSearchStudent.ForeColor = Color.Gray;

            // ikonekta ang events
            this.Load -= CashierStudentManagemen_Load; this.Load += CashierStudentManagemen_Load;
            cmbSchoolYear.SelectedIndexChanged -= cmbSchoolYear_SelectedIndexChanged; cmbSchoolYear.SelectedIndexChanged += cmbSchoolYear_SelectedIndexChanged;
            cmbFilterGrade.SelectedIndexChanged -= cmbFilterGrade_SelectedIndexChanged; cmbFilterGrade.SelectedIndexChanged += cmbFilterGrade_SelectedIndexChanged;
            cmbFilterSection.SelectedIndexChanged -= cmbFilterSection_SelectedIndexChanged; cmbFilterSection.SelectedIndexChanged += cmbFilterSection_SelectedIndexChanged;
            cmbFilterStatus.SelectedIndexChanged -= cmbFilterStatus_SelectedIndexChanged; cmbFilterStatus.SelectedIndexChanged += cmbFilterStatus_SelectedIndexChanged;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            dataGridView1studentmanagement.CellContentClick -= dataGridView1studentmanagement_CellContentClick;
            dataGridView1studentmanagement.CellContentClick += dataGridView1studentmanagement_CellContentClick;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnRecordPayment.Click -= btnRecordPayment_Click; btnRecordPayment.Click += btnRecordPayment_Click;
            btnToVerify.Click -= btnToVerify_Click; btnToVerify.Click += btnToVerify_Click;
            btnReceipts.Click -= btnReceipts_Click; btnReceipts.Click += btnReceipts_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }

       
        private void CashierStudentManagemen_Load(object sender, EventArgs e)
        {
            LoadStudents();
         
        }
        private void LoadSchoolYears()
        {
            schoolYears = Db.Query("SELECT SchoolYearId, Name FROM dbo.SchoolYears ORDER BY StartDate DESC");
            cmbSchoolYear.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSchoolYear.Items.Clear();
            int select = 0;
            for (int i = 0; i < schoolYears.Rows.Count; i++)
            {
                cmbSchoolYear.Items.Add("SY " + schoolYears.Rows[i]["Name"]);
                if (Db.Int(schoolYears.Rows[i]["SchoolYearId"]) == Db.SchoolYearId) select = i;
            }
            if (cmbSchoolYear.Items.Count > 0) cmbSchoolYear.SelectedIndex = select;
        }

        private int SelectedSchoolYearId()
        {
            if (schoolYears == null || cmbSchoolYear.SelectedIndex < 0) return Db.SchoolYearId;
            return Db.Int(schoolYears.Rows[cmbSchoolYear.SelectedIndex]["SchoolYearId"]);
        }

        // Student Accounts: lahat ng students (galing database + New Enrollment)
        private void LoadStudents()
        {
            try
            {
                int sy = SelectedSchoolYearId();

                // listahan ng sections para sa filter
                string keep = cmbFilterSection.Text;
                cmbFilterSection.Items.Clear();
                cmbFilterSection.Items.Add("All sections");
                DataTable secs = Db.Query("SELECT SectionName FROM dbo.Sections WHERE SchoolYearId = @sy ORDER BY Grade, SectionName",
                                          Db.P("@sy", sy));
                foreach (DataRow r in secs.Rows) cmbFilterSection.Items.Add(Db.Str(r["SectionName"]));
                if (cmbFilterSection.Items.Contains(keep)) cmbFilterSection.SelectedItem = keep;
                else cmbFilterSection.SelectedIndex = 0;

                DataTable t = Db.Query(@"
                    SELECT EnrollmentId, StudentNo AS [Student No], FullName AS [Name], Grade,
                           SectionName AS [Section], ISNULL(PaymentPlan, '—') AS [Plan],
                           TotalAssessment AS [Total], TotalPaid AS [Paid], Balance,
                           CASE WHEN NextDueDate IS NULL THEN '—'
                                ELSE FORMAT(NextDueDate, 'MMM d') + ' · ' + FORMAT(NextDueAmount, 'N2') END AS [Next due],
                           AccountStatus AS [Status]
                    FROM dbo.vStudentAccounts
                    WHERE SchoolYearId = @sy AND Status <> 'Rejected'
                    ORDER BY FullName", Db.P("@sy", sy));

                pager.SetData(t);
                Ui.AddButton(dataGridView1studentmanagement, "colPay", "Pay", "Actions");
                Ui.AddButton(dataGridView1studentmanagement, "colSoa", "SOA", "");
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void ApplyFilter()
        {
            if (pager == null) return;
            string grade = cmbFilterGrade.SelectedIndex > 0 ? "Grade = " + (cmbFilterGrade.SelectedIndex + 6) : "";
            string section = cmbFilterSection.SelectedIndex > 0 ? "Section = '" + Ui.Esc(cmbFilterSection.Text) + "'" : "";
            string status = cmbFilterStatus.SelectedIndex > 0 ? "Status = '" + cmbFilterStatus.Text + "'" : "";

            string k = txtSearchStudent.Text;
            if (k == SearchPlaceholder) k = "";   // ★ BAGO: placeholder lang ito → ipakita agad lahat
            string search = Ui.LikeAny(k, "Student No", "Name", "Section");   // ★ BINAGO: k na ang ginagamit

            pager.SetFilter(Ui.And(grade, section, status, search));
        }

        private void cmbSchoolYear_SelectedIndexChanged(object sender, EventArgs e) { LoadStudents(); }
        private void cmbFilterGrade_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void cmbFilterSection_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void cmbFilterStatus_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void txtSearchStudent_TextChanged(object sender, EventArgs e) { ApplyFilter(); }

        private void txtSearchStudent_Enter(object sender, EventArgs e)
        {
            if (txtSearchStudent.Text == SearchPlaceholder)
            {
                txtSearchStudent.Text = "";
                txtSearchStudent.ForeColor = Color.Black;
            }
        }

        // ★ BAGO: pag-alis sa search box na walang laman, babalik ang placeholder
        private void txtSearchStudent_Leave(object sender, EventArgs e)
        {
            if (txtSearchStudent.Text.Trim() == "")
            {
                txtSearchStudent.Text = SearchPlaceholder;
                txtSearchStudent.ForeColor = Color.Gray;
            }
        }


        private void btnRecordPayment_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CahierRecordPayment());
        }

      

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierEnrollmentDashboard());
        }

       
        private void btnStudent_Click(object sender, EventArgs e)
        {
            LoadStudents();
        }

       

       

        private void panel3_Paint(object sender, PaintEventArgs e)
        {

        }

        private void dataGridView1studentmanagement_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

            if (e.RowIndex < 0) return;
            DataRow r = pager.RowAt(e.RowIndex);
            if (r == null) return;
            string col = dataGridView1studentmanagement.Columns[e.ColumnIndex].Name;

            if (col == "colPay")
            {
                string status = Db.Str(r["Status"]);
                if (status == "Not assessed")
                {
                    MessageBox.Show("This student has not been assessed by the Registrar yet.", "Pay",
                                     MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (status == "Fully paid")
                {
                    MessageBox.Show("This student is already fully paid.", "Pay");
                    return;
                }
                CahierRecordPayment f = new CahierRecordPayment();
                Nav.Go(this, f);
                f.LoadStudent(Db.Str(r["Student No"]));
            }
            else if (col == "colSoa")
            {
                Printer.PrintLines("STATEMENT OF ACCOUNT", StudentInfo.SoaLines(Convert.ToInt32(r["EnrollmentId"])));
            }
        }

        private void btnToVerify_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierToVerify());
        }

        private void btnReceipts_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierReceipts());
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierReports());
        }

    }
}
