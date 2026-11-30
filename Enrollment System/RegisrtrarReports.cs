using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class RegisrtrarReports : Form
    {
        private GridPager pager;
        private const string SearchPlaceholder = "Search name, Student ID., LRN";

        public RegisrtrarReports() : this(null) { }
        public RegisrtrarReports(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);

            pager = new GridPager(this, dataGridView1RegistrarReportsmanagement, 10);   // btnNextPage / btnPrevPage

            Ui.Combo(cmbFilterGrade, "All grades", "Grade 7", "Grade 8", "Grade 9", "Grade 10");
            Ui.Combo(cmbFilterStatus, "All status", "Pending", "Assessed", "Reserved", "Enrolled", "Rejected");
            dtpEnrollmentSummaryReport.Value = DateTime.Today;

            txtSearchStudent.Text = SearchPlaceholder;
            txtSearchStudent.ForeColor = Color.Gray;

            // ikonekta ang events
            this.Load -= RegisrtrarReports_Load; this.Load += RegisrtrarReports_Load;
            cmbFilterGrade.SelectedIndexChanged -= cmbFilterGrade_SelectedIndexChanged; cmbFilterGrade.SelectedIndexChanged += cmbFilterGrade_SelectedIndexChanged;
            cmbFilterStatus.SelectedIndexChanged -= cmbFilterStatus_SelectedIndexChanged; cmbFilterStatus.SelectedIndexChanged += cmbFilterStatus_SelectedIndexChanged;
            dtpEnrollmentSummaryReport.ValueChanged -= dtpEnrollmentSummaryReport_ValueChanged; dtpEnrollmentSummaryReport.ValueChanged += dtpEnrollmentSummaryReport_ValueChanged;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            btnPrint.Click -= btnPrint_Click; btnPrint.Click += btnPrint_Click;
            btnExportExcel.Click -= btnExportExcel_Click; btnExportExcel.Click += btnExportExcel_Click;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnEnrollment.Click -= btnEnrollment_Click; btnEnrollment.Click += btnEnrollment_Click;
            btnAssessment.Click -= btnAssessment_Click; btnAssessment.Click += btnAssessment_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }

        private void RegisrtrarReports_Load(object sender, EventArgs e)
        {
            LoadReport();
        }
        private void LoadReport()
        {
            try
            {
                DataTable t = Db.Query(@"
                    SELECT v.EnrollmentId, v.StudentNo AS [Student No], v.FullName AS [Name], v.Grade,
                           v.SectionName AS [Section], v.EnrollmentType AS [Type], v.Status,
                           ISNULL(a.PaymentPlan, '—') AS [Plan], v.DateEnrolled AS [Date Enrolled]
                    FROM dbo.vEnrollmentList v
                    LEFT JOIN dbo.Assessments a ON a.EnrollmentId = v.EnrollmentId
                    WHERE v.SchoolYearId = @sy
                    ORDER BY v.Grade, v.SectionName, v.FullName", Db.P("@sy", Db.SchoolYearId));
                pager.SetData(t);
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
            // mga nag-enroll hanggang sa napiling petsa
            string date = "[Date Enrolled] <= #" +
                          dtpEnrollmentSummaryReport.Value.Date.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture) + "#";
            string grade = cmbFilterGrade.SelectedIndex > 0 ? "Grade = " + (cmbFilterGrade.SelectedIndex + 6) : "";
            string status = cmbFilterStatus.SelectedIndex > 0 ? "Status = '" + cmbFilterStatus.Text + "'" : "";

            string k = txtSearchStudent.Text;
            if (k == SearchPlaceholder) k = "";   // ★ BAGO: placeholder lang ito → ipakita agad lahat
            string search = Ui.LikeAny(k, "Student No", "Name", "Section", "Type");   // ★ BINAGO: k na ang ginagamit

            pager.SetFilter(Ui.And(date, grade, status, search));
        }

        private void cmbFilterGrade_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void cmbFilterStatus_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void dtpEnrollmentSummaryReport_ValueChanged(object sender, EventArgs e) { ApplyFilter(); }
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

        private void btnPrint_Click(object sender, EventArgs e)
        {
            DataTable t = pager.FilteredTable();
            if (t.Rows.Count == 0) { MessageBox.Show("The report is empty. No records match the selected filters."); return; }

            int nNew = 0, nTransferee = 0, nReturnee = 0;
            foreach (DataRow r in t.Rows)
            {
                string type = Db.Str(r["Type"]);
                if (type == "New enrollment") nNew++;
                else if (type == "Transferee") nTransferee++;
                else if (type == "Returnee") nReturnee++;
            }

            List<PrintLine> footer = new List<PrintLine>();
            footer.Add(PrintLine.N("New enrollment", nNew.ToString()));
            footer.Add(PrintLine.N("Transferee", nTransferee.ToString()));
            footer.Add(PrintLine.N("Returnee", nReturnee.ToString()));
            footer.Add(PrintLine.B("TOTAL STUDENTS", t.Rows.Count.ToString()));

            string subtitle = "As of " + dtpEnrollmentSummaryReport.Value.ToString("MMM d, yyyy") +
                              "   ·   " + cmbFilterGrade.Text + "   ·   " + cmbFilterStatus.Text;
            Printer.PrintTable("ENROLLMENT SUMMARY, SY " + Db.SchoolYearName, subtitle, t, footer);
        }

        private void btnExportExcel_Click(object sender, EventArgs e)
        {
            Printer.ExportCsv(pager.FilteredTable(), "EnrollmentSummary_" + Db.SchoolYearName + ".csv");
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
            Nav.Go(this, new RegistrarAssessment());
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            LoadReport();
        }
    }
}
