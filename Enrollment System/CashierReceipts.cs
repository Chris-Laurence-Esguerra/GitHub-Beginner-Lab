using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class CashierReceipts : Form
    {
        private GridPager pager;
        private const string SearchPlaceholder = "Search name, Student ID., LRN";


        public CashierReceipts() : this(null) { }
        public CashierReceipts(string username)
        {
            InitializeComponent(); Session.Remember(username);
            Nav.Setup(this);

            pager = new GridPager(this, dataGridView1receiptmanagement, 10);
            Ui.Combo(cmbFilterStatus, "All status", "Paid", "For Verification", "Rejected");
            dtpCashierReceipts.Value = DateTime.Today;

            txtSearchStudent.Text = SearchPlaceholder;
            txtSearchStudent.ForeColor = Color.Gray;

            // ikonekta ang events
            this.Load -= CashierReceipts_Load; this.Load += CashierReceipts_Load;
            dtpCashierReceipts.ValueChanged -= dtpCashierReceipts_ValueChanged; dtpCashierReceipts.ValueChanged += dtpCashierReceipts_ValueChanged;
            cmbFilterStatus.SelectedIndexChanged -= cmbFilterStatus_SelectedIndexChanged; cmbFilterStatus.SelectedIndexChanged += cmbFilterStatus_SelectedIndexChanged;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            dataGridView1receiptmanagement.CellContentClick -= dataGridView1receiptmanagement_CellContentClick;
            dataGridView1receiptmanagement.CellContentClick += dataGridView1receiptmanagement_CellContentClick;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnRecordPayment.Click -= btnRecordPayment_Click; btnRecordPayment.Click += btnRecordPayment_Click;
            btnToVerify.Click -= btnToVerify_Click; btnToVerify.Click += btnToVerify_Click;
            btnReceipts.Click -= btnReceipts_Click; btnReceipts.Click += btnReceipts_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }
        private void CashierReceipts_Load(object sender, EventArgs e)
        {
            LoadReceipts();
        }
        private void LoadReceipts()
        {
            try
            {
                DataTable t = Db.Query(@"
                    SELECT p.PaymentId, p.ReceiptNo AS [OR No], FORMAT(p.RecordedAt, 'h:mm tt') AS [Time],
                           v.FullName AS [Student], p.Description, p.Method, p.Amount, p.Status
                    FROM dbo.Payments p
                    JOIN dbo.vEnrollmentList v ON v.EnrollmentId = p.EnrollmentId
                    WHERE CAST(p.RecordedAt AS DATE) = @d
                    ORDER BY p.PaymentId DESC", Db.P("@d", dtpCashierReceipts.Value.Date));
                pager.SetData(t);
                Ui.AddButton(dataGridView1receiptmanagement, "colView", "View", "Actions");
                Ui.AddButton(dataGridView1receiptmanagement, "colPrint", "Print", "");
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
            string status = cmbFilterStatus.SelectedIndex > 0 ? "Status = '" + cmbFilterStatus.Text + "'" : "";

            string k = txtSearchStudent.Text;
            if (k == SearchPlaceholder) k = "";   // ★ BAGO: placeholder lang ito → ipakita agad lahat
            string search = Ui.LikeAny(k, "OR No", "Student", "Description", "Method");   // ★ BINAGO: k na ang ginagamit

            pager.SetFilter(Ui.And(status, search));
        }

        private void dtpCashierReceipts_ValueChanged(object sender, EventArgs e) { LoadReceipts(); }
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
        private void dataGridView1receiptmanagement_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataRow r = pager.RowAt(e.RowIndex);
            if (r == null) return;
            int paymentId = Convert.ToInt32(r["PaymentId"]);
            string col = dataGridView1receiptmanagement.Columns[e.ColumnIndex].Name;

            if (col == "colView")
                Ui.ShowLines("Official Receipt", StudentInfo.ReceiptLines(paymentId));
            else if (col == "colPrint")
                Printer.PrintLines("OFFICIAL RECEIPT (REPRINT)", StudentInfo.ReceiptLines(paymentId));
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierEnrollmentDashboard());
        }

        private void btnStudent_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierStudentManagemen());
        }

        private void btnRecordPayment_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CahierRecordPayment());
        }

        private void btnToVerify_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierToVerify());
        }

        private void btnReceipts_Click(object sender, EventArgs e)
        {
            LoadReceipts();   // nandito na — i-refresh lang
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierReports());
        }
    }
}
