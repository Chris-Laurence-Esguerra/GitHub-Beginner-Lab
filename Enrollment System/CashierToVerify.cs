using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class CashierToVerify : Form
    {
        private GridPager pager;
        private int selectedPaymentId;
        private const string SearchPlaceholder = "Search name, Student ID., LRN";


        public CashierToVerify() : this(null) { }

        public CashierToVerify(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);

            pager = new GridPager(this, dgvToVerify, 10);
            Ui.Combo(cmbFilterMethod, "All methods", "Cash", "GCash", "Bank Transfer");
            txtReceiptNo.ReadOnly = true;

            txtSearchStudent.Text = SearchPlaceholder;
            txtSearchStudent.ForeColor = Color.Gray;

            // ikonekta ang events
            this.Load -= CashierToVerify_Load; this.Load += CashierToVerify_Load;
            cmbFilterMethod.SelectedIndexChanged -= cmbFilterMethod_SelectedIndexChanged; cmbFilterMethod.SelectedIndexChanged += cmbFilterMethod_SelectedIndexChanged;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            dgvToVerify.SelectionChanged -= dgvToVerify_SelectionChanged; dgvToVerify.SelectionChanged += dgvToVerify_SelectionChanged;
            btnVerify.Click -= btnVerifyAndIssue_Click; btnVerify.Click += btnVerifyAndIssue_Click;
            btnReject.Click -= btnReject_Click; btnReject.Click += btnReject_Click;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnRecordPayment.Click -= btnRecordPayment_Click; btnRecordPayment.Click += btnRecordPayment_Click;
            btnToVerify.Click -= btnToVerify_Click; btnToVerify.Click += btnToVerify_Click;
            btnReceipts.Click -= btnReceipts_Click; btnReceipts.Click += btnReceipts_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }
        private void CashierToVerify_Load(object sender, EventArgs e)
        {
            LoadData();
        }
        private void LoadData()
        {
            try
            {
                DataTable t = Db.Query(@"
                    SELECT p.PaymentId, p.ReceiptNo AS [OR No], v.FullName AS [Student], p.Method,
                           ISNULL(p.ReferenceNo, '—') AS [Reference no], p.Amount,
                           FORMAT(p.RecordedAt, 'MMM d, yyyy h:mm tt') AS [Submitted]
                    FROM dbo.Payments p
                    JOIN dbo.vEnrollmentList v ON v.EnrollmentId = p.EnrollmentId
                    WHERE p.Status = 'For Verification'
                    ORDER BY p.RecordedAt");
                pager.SetData(t);
                ApplyFilter();
                ShowDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void ApplyFilter()
        {
            if (pager == null) return;
            string method = cmbFilterMethod.SelectedIndex > 0 ? "Method = '" + cmbFilterMethod.Text + "'" : "";

            string k = txtSearchStudent.Text;
            if (k == SearchPlaceholder) k = "";   // ★ BAGO: placeholder lang ito → ipakita agad lahat
            string search = Ui.LikeAny(k, "OR No", "Student", "Reference no");   // ★ BINAGO: k na ang ginagamit

            pager.SetFilter(Ui.And(method, search));
        }

        private void cmbFilterMethod_SelectedIndexChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void txtSearchStudent_TextChanged(object sender, EventArgs e) { ApplyFilter(); }
        private void dgvToVerify_SelectionChanged(object sender, EventArgs e) { ShowDetails(); }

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

        // Payment details (kanang panel)
        private void ShowDetails()
        {
            if (pager == null) return;
            DataRow row = pager.CurrentRow();
            selectedPaymentId = row == null ? 0 : Convert.ToInt32(row["PaymentId"]);

            if (selectedPaymentId == 0)
            {
                lblStudentVal.Text = "—";
                lblGradeSectionVal.Text = "—";
                lblMethodVal.Text = "—";
                Ui.SetText(this, "—", "lblReferenceVal", "lblReferenceNoVal", "lblRefNoVal");
                lblAmountVal.Text = "0.00";
                lblBalanceNowVal.Text = "0.00";
                txtReceiptNo.Text = "";
                return;
            }

            DataTable t = Db.Query(@"
                SELECT v.FullName, v.StudentNo, v.Grade, v.SectionName, v.Balance, p.Method, p.ReferenceNo, p.Amount, p.ReceiptNo
                FROM dbo.Payments p JOIN dbo.vStudentAccounts v ON v.EnrollmentId = p.EnrollmentId
                WHERE p.PaymentId = @id", Db.P("@id", selectedPaymentId));
            if (t.Rows.Count == 0) return;
            DataRow r = t.Rows[0];

            lblStudentVal.Text = Db.Str(r["FullName"]) + " (" + r["StudentNo"] + ")";
            lblGradeSectionVal.Text = "Grade " + r["Grade"] + " — " + Db.Str(r["SectionName"]);
            lblMethodVal.Text = Db.Str(r["Method"]);
            string reference = Db.Str(r["ReferenceNo"]) == "" ? "—" : Db.Str(r["ReferenceNo"]);
            Ui.SetText(this, reference, "lblReferenceVal", "lblReferenceNoVal", "lblRefNoVal");
            lblAmountVal.Text = Db.Dec(r["Amount"]).ToString("N2");
            lblBalanceNowVal.Text = Db.Dec(r["Balance"]).ToString("N2");
            txtReceiptNo.Text = Db.Str(r["ReceiptNo"]);
        }

       
        private void label21_Click(object sender, EventArgs e)
        {

        }

        private void btnToVerify_Click(object sender, EventArgs e)
        {
            LoadData();
        }

        private void panel4_Paint(object sender, PaintEventArgs e)
        {

        }

       

        private void dgvToVerify_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            ShowDetails();
        }

        // ---------- Payment details (kanang panel) ----------
        private int SelectedPaymentId()
        {
            if (dgvToVerify.CurrentRow == null) return 0;
            return Convert.ToInt32(dgvToVerify.CurrentRow.Cells["PaymentID"].Value);
        }

        
        private void btnVerifyAndIssue_Click(object sender, EventArgs e)
        {
            if (selectedPaymentId == 0) { MessageBox.Show("Please select a payment from the list."); return; }
            if (MessageBox.Show("Verify this payment (OR " + txtReceiptNo.Text + ")?", "Verify",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                int id = selectedPaymentId;
                Db.Exec("EXEC dbo.usp_VerifyPayment @id, @by", Db.P("@id", id), Db.P("@by", Session.Display));

                if (MessageBox.Show("Payment verified! The student's account has been updated.\n\nPrint the Official Receipt?", "Verified",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    Printer.PrintLines("OFFICIAL RECEIPT", StudentInfo.ReceiptLines(id));
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void btnReject_Click(object sender, EventArgs e)
        {
            if (selectedPaymentId == 0) { MessageBox.Show("Please select a payment from the list."); return; }
            string reason = Ui.Prompt("Reject payment", "Reason for rejection:", "");
            if (string.IsNullOrWhiteSpace(reason)) return;
            try
            {
                Db.Exec(@"UPDATE dbo.Payments SET Status = 'Rejected', RejectReason = @r, VerifiedBy = @by, VerifiedAt = GETDATE()
                          WHERE PaymentId = @id AND Status = 'For Verification'",
                        Db.P("@r", reason), Db.P("@by", Session.Display), Db.P("@id", selectedPaymentId));
                MessageBox.Show("Payment has been rejected.", "Rejected");
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
        

       
        private void CashierToVerify_Load_1(object sender, EventArgs e)
        {

        }

        private void label17_Click(object sender, EventArgs e)
        {

        }

        private void panel3_Paint(object sender, PaintEventArgs e)
        {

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
