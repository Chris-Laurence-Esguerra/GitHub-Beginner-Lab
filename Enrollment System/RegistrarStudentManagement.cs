using System;
using System.Data;
using System.Drawing;   // ★ BAGO: para sa Color
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class RegistrarStudentManagement : Form
    {
        private GridPager pager;
        private const string SearchPlaceholder = "Search name, Student ID., LRN";


        public RegistrarStudentManagement() : this(null) { }

        public RegistrarStudentManagement(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);

            pager = new GridPager(this, dataGridViewRegistrarStudents, 10);   // btnNextPage / btnPrevPage

            Ui.Combo(cmbFilterGrade, "All grades", "Grade 7", "Grade 8", "Grade 9", "Grade 10");
            Ui.Combo(cmbFilterType, "All Type", "New enrollment", "Returnee", "Transferee");
            Ui.Combo(cmbFilterStatus, "All status", "Pending", "Assessed", "Reserved", "Enrolled", "Rejected");

            txtSearchStudent.Text = SearchPlaceholder;
            txtSearchStudent.ForeColor = Color.Gray;

            // ikonekta ang events
            this.Load -= RegistrarStudentManagement_Load; this.Load += RegistrarStudentManagement_Load;
            cmbFilterGrade.SelectedIndexChanged -= cmbFilterGrade_SelectedIndexChanged; cmbFilterGrade.SelectedIndexChanged += cmbFilterGrade_SelectedIndexChanged;
            cmbFilterType.SelectedIndexChanged -= cmbFilterType_SelectedIndexChanged; cmbFilterType.SelectedIndexChanged += cmbFilterType_SelectedIndexChanged;
            cmbFilterStatus.SelectedIndexChanged -= cmbFilterStatus_SelectedIndexChanged; cmbFilterStatus.SelectedIndexChanged += cmbFilterStatus_SelectedIndexChanged;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            dataGridViewRegistrarStudents.CellContentClick -= dataGridViewRegistrarStudents_CellContentClick;
            dataGridViewRegistrarStudents.CellContentClick += dataGridViewRegistrarStudents_CellContentClick;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnEnrollment.Click -= btnEnrollment_Click; btnEnrollment.Click += btnEnrollment_Click;
            btnAssessment.Click -= btnAssessment_Click; btnAssessment.Click += btnAssessment_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }

        private void RegistrarStudentManagement_Load(object sender, EventArgs e)
        {
            LoadStudents();
        }
        private void LoadStudents()
        {
            try
            {
                DataTable t = Db.Query(@"
                    SELECT EnrollmentId, StudentNo AS [Student No], FullName AS [Name], Grade,
                           SectionName AS [Section], EnrollmentType AS [Type], Status, DateEnrolled AS [Date Enrolled]
                    FROM dbo.vEnrollmentList
                    WHERE SchoolYearId = @sy
                    ORDER BY EnrollmentId DESC", Db.P("@sy", Db.SchoolYearId));

                pager.SetData(t);
                Ui.AddButton(dataGridViewRegistrarStudents, "colView", "View", "Actions");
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
            string type = cmbFilterType.SelectedIndex > 0 ? "[Type] = '" + cmbFilterType.Text + "'" : "";
            string status = cmbFilterStatus.SelectedIndex > 0 ? "Status = '" + cmbFilterStatus.Text + "'" : "";

            string k = txtSearchStudent.Text;
            if (k == SearchPlaceholder) k = "";   // ★ BAGO: placeholder lang ito → ipakita agad lahat ng students
            string search = Ui.LikeAny(k, "Student No", "Name", "Section");   // ★ BINAGO: k na ang ginagamit

            pager.SetFilter(Ui.And(grade, type, status, search));
        }

        private void cmbFilterGrade_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void cmbFilterType_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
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







        private void btnPrevPage_Click(object sender, EventArgs e)
        {
            
        }

        private void btnNextPage_Click(object sender, EventArgs e)
        {
            
            LoadStudents();
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegistrarEnrollmentDashboard());
        }

        private void btnStudent_Click(object sender, EventArgs e)
        {
            LoadStudents();   // nandito na — i-refresh lang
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

        private void dataGridViewRegistrarStudents_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dataGridViewRegistrarStudents.Columns[e.ColumnIndex].Name != "colView") return;

            DataRow r = pager.RowAt(e.RowIndex);
            if (r == null) return;
            int enrollmentId = Convert.ToInt32(r["EnrollmentId"]);
            Ui.ShowLines("Student Information", StudentInfo.EnrollmentLines(enrollmentId));
        }
    }
}
