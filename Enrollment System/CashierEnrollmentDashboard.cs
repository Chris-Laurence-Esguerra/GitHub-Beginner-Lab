using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class CashierEnrollmentDashboard : Form
    {
        private GridPager pager;

        public CashierEnrollmentDashboard() : this(null) { }
        public CashierEnrollmentDashboard(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);

            pager = new GridPager(this, dataGridView1TodaysTransaction, 10);

            // ikonekta ang events
            this.Load -= CashierEnrollmentDashboard_Load; this.Load += CashierEnrollmentDashboard_Load;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            dataGridView1TodaysTransaction.CellDoubleClick -= dgvCashierDashboard_CellContentClick;
            dataGridView1TodaysTransaction.CellDoubleClick += dgvCashierDashboard_CellContentClick;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnRecordPayment.Click -= btnRecordPayment_Click; btnRecordPayment.Click += btnRecordPayment_Click;
            btnToVerify.Click -= btnToVerify_Click; btnToVerify.Click += btnToVerify_Click;
            btnReceipts.Click -= btnReceipts_Click; btnReceipts.Click += btnReceipts_Click;
            btnReport.Click -= btnTransactions_Click; btnReport.Click += btnTransactions_Click;
        }
        public void LoadDashboardData()
        {
            LoadTransactions();
            LoadCollection();
        }
        private void LoadTransactions()
        {
            try
            {
                DataTable t = Db.Query(@"
                    SELECT p.ReceiptNo AS [OR No], v.StudentNo AS [Student No], v.FullName AS [Student],
                           p.Description, p.Method, p.Amount, p.Status,
                           FORMAT(p.RecordedAt, 'MMM d, yyyy h:mm tt') AS [Date]
                    FROM dbo.Payments p
                    JOIN dbo.vEnrollmentList v ON v.EnrollmentId = p.EnrollmentId
                    WHERE CAST(p.RecordedAt AS DATE) = CAST(GETDATE() AS DATE)

                    UNION ALL

                    SELECT '—', a.StudentNo, a.FullName, 'Registration fee / Upon enrollment', '—',
                           a.DueNow, 'Waiting for payment', FORMAT(a.DateEnrolled, 'MMM d, yyyy')
                    FROM dbo.vStudentAccounts a
                    WHERE a.SchoolYearId = @sy AND a.AssessmentId IS NOT NULL
                      AND a.TotalPaid = 0 AND a.PendingAmount = 0 AND a.Status <> 'Rejected'", Db.P("@sy", Db.SchoolYearId));
                pager.SetData(t);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
        private void LoadCollection()
        {
            lblCashVal.Text = "00";
            lblGcashVal.Text = "00";
            lblBankVal.Text = "00";
            try
            {
                DataTable t = Db.Query(@"
                    SELECT Method, COUNT(*) AS Cnt, SUM(Amount) AS Total
                    FROM dbo.Payments
                    WHERE Status = 'Paid' AND CAST(RecordedAt AS DATE) = CAST(GETDATE() AS DATE)
                    GROUP BY Method");
                foreach (DataRow r in t.Rows)
                {
                    string text = Db.Int(r["Cnt"]).ToString("00") + "  (" + Ui.Peso(Db.Dec(r["Total"])) + ")";
                    string m = Db.Str(r["Method"]);
                    if (m == "Cash") lblCashVal.Text = text;
                    else if (m == "GCash") lblGcashVal.Text = text;
                    else lblBankVal.Text = text;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }


        

        private void CashierEnrollmentDashboard_Load(object sender, EventArgs e)
        {

            LoadDashboardData();

        }
       

        private void dgvCashierDashboard_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            DataRow r = pager.RowAt(e.RowIndex);
            if (r == null) return;
            CahierRecordPayment f = new CahierRecordPayment();
            Nav.Go(this, f);
            f.LoadStudent(Db.Str(r["Student No"]));
        }

        private void btnStudent_Click(object sender, EventArgs e)
        {

            Nav.Go(this, new CashierStudentManagemen());
        }

        private void btnRecordPayment_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CahierRecordPayment());
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            LoadDashboardData();
        }

        
        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void txtSearchStudent_TextChanged(object sender, EventArgs e)
        {
            pager.SetFilter(Ui.LikeAny(txtSearchStudent.Text, "OR No", "Student No", "Student", "Method", "Status"));
        }

        private void btnToVerify_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierToVerify());
        }

        private void btnReceipts_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierReceipts());
        }

        private void btnTransactions_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierReports());
        }
    }
}
