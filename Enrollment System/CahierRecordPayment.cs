using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Enrollment_System
{
    public partial class CahierRecordPayment : Form
    {
        private int enrollmentId;
        private decimal balance, pending, totalPaid;
        private int lastPaymentId;
        private bool loading;

        // natitirang halaga at description ng bawat checkbox sa Payment schedule
        private decimal remUpon, rem1, rem2, rem3;
        private string descUpon = "Upon enrollment", desc1 = "", desc2 = "", desc3 = "";

        public CahierRecordPayment() : this(null) { }

        // ginagamit ng lumang code: new CahierRecordPayment(user, studentNo)
        public CahierRecordPayment(string username, string studentNo) : this(username)
        {
            if (!string.IsNullOrEmpty(studentNo)) LoadStudent(studentNo);
        }

        public CahierRecordPayment(string username)
        {
            InitializeComponent();
            chkUponEnrollment.Font = new Font(chkUponEnrollment.Font.FontFamily, 9.75f, FontStyle.Bold);
            chkUponEnrollment.ForeColor = Color.Black;
            chkUponEnrollment.AutoSize = true;
            Session.Remember(username);
            Nav.Setup(this);

            Ui.Combo(cmbMethod, "Cash", "GCash", "Bank Transfer");
            txtChange.ReadOnly = true;
            txtDate.ReadOnly = true;
            txtReceiptNo.ReadOnly = true;
            txtBalanceAfterPayment.ReadOnly = true;

            // ikonekta ang events
            this.Load -= CahierRecordPayment_Load; this.Load += CahierRecordPayment_Load;
            txtSearchStudent.KeyDown -= txtSearchStudent_TextChanged; txtSearchStudent.KeyDown += txtSearchStudent_TextChanged;
            chkUponEnrollment.CheckedChanged -= chkUponEnrollment_CheckedChanged; chkUponEnrollment.CheckedChanged += chkUponEnrollment_CheckedChanged;
            chkInstallment1.CheckedChanged -= chkInstallment1_CheckedChanged; chkInstallment1.CheckedChanged += chkInstallment1_CheckedChanged;
            chkInstallment2.CheckedChanged -= chkInstallment2_CheckedChanged; chkInstallment2.CheckedChanged += chkInstallment2_CheckedChanged;
            chkInstallment3.CheckedChanged -= chkInstallment3_CheckedChanged; chkInstallment3.CheckedChanged += chkInstallment3_CheckedChanged;
            cmbMethod.SelectedIndexChanged -= cmbMethod_SelectedIndexChanged; cmbMethod.SelectedIndexChanged += cmbMethod_SelectedIndexChanged;
            txtAmountToPay.TextChanged -= txtAmountToPay_TextChanged; txtAmountToPay.TextChanged += txtAmountToPay_TextChanged;
            txtCashTendered.TextChanged -= txtCashTendered_TextChanged; txtCashTendered.TextChanged += txtCashTendered_TextChanged;
            btnClear.Click -= btnClear_Click_1; btnClear.Click += btnClear_Click_1;
            btnSave.Click -= btnSave_Click; btnSave.Click += btnSave_Click;
            btnPrintReceipt.Click -= btnPrintReceipt_Click; btnPrintReceipt.Click += btnPrintReceipt_Click;
            btnPrintSoa.Click -= btnPrintSoa_Click; btnPrintSoa.Click += btnPrintSoa_Click;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnRecordPayment.Click -= btnRecordPayment_Click; btnRecordPayment.Click += btnRecordPayment_Click;
            btnToVerify.Click -= btnToVerify_Click; btnToVerify.Click += btnToVerify_Click;
            btnReceipts.Click -= btnReceipts_Click; btnReceipts.Click += btnReceipts_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;

            ClearAll();
        }
        private void CahierRecordPayment_Load(object sender, EventArgs e)
        {
            
        }

       
        private void btnDashboard_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierEnrollmentDashboard());
        }
       

       

        private void txtSearchStudent_TextChanged(object sender, KeyEventArgs e)
        {
             if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;

            string k = txtSearchStudent.Text.Trim();
            if (k == "") { MessageBox.Show("Enter a name, Student ID, or LRN."); return; }

            DataTable t = Db.Query(@"
                SELECT EnrollmentId, StudentNo AS [Student No], FullName AS [Name], Grade, SectionName AS [Section],
                       AccountStatus AS [Status], Balance
                FROM dbo.vStudentAccounts
                WHERE SchoolYearId = @sy AND AssessmentId IS NOT NULL AND Status <> 'Rejected'
                  AND (StudentNo LIKE @k OR LRN LIKE @k OR FullName LIKE @k)
                ORDER BY FullName", Db.P("@sy", Db.SchoolYearId), Db.P("@k", "%" + k + "%"));

            if (t.Rows.Count == 0) { MessageBox.Show("No assessed student found."); return; }
            DataRow r = Ui.PickRow(t, "Select a student");
            if (r != null) LoadAccount(Convert.ToInt32(r["EnrollmentId"]));
        }
        public void LoadStudent(string studentNo)
        {
            int id = StudentInfo.FindEnrollmentId(studentNo);
            if (id == 0) { MessageBox.Show("Student " + studentNo + " has no enrollment for this school year."); return; }
            LoadAccount(id);
        }

        // Student account (kaliwang panel)
        private void LoadAccount(int id)
        {
            DataTable t = Db.Query("SELECT * FROM dbo.vStudentAccounts WHERE EnrollmentId = @id", Db.P("@id", id));
            if (t.Rows.Count == 0) return;
            DataRow r = t.Rows[0];
            if (r["AssessmentId"] == DBNull.Value)
            {
                MessageBox.Show("This student has not been assessed by the Registrar yet.");
                return;
            }

            enrollmentId = id;
            balance = Db.Dec(r["Balance"]);
            pending = Db.Dec(r["PendingAmount"]);
            totalPaid = Db.Dec(r["TotalPaid"]);

            lblNameVal.Text = Db.Str(r["FullName"]) + "  (" + r["StudentNo"] + ")";
            lblGradeSectionVal.Text = "Grade " + r["Grade"] + " — " + Db.Str(r["SectionName"]);
            lblPlanVal.Text = Db.Str(r["PaymentPlan"]);
            lblStatusVal.Text = Db.Str(r["Status"]) + " · " + Db.Str(r["AccountStatus"]);
            lblTotalAssessmentVal.Text = Db.Dec(r["TotalAssessment"]).ToString("N2");
            lblTotalPaidVal.Text = totalPaid.ToString("N2");
            lblBalanceVal.Text = balance.ToString("N2");
            lblDueNowVal.Text = Db.Dec(r["DueNow"]).ToString("N2");
            if (pending > 0) lblDueNowVal.Text += "  (for verification: " + pending.ToString("N2") + ")";

            LoadSchedule(Db.Int(r["AssessmentId"]));
            ClearPayment();
        }

        // Payment schedule: Upon enrollment + susunod na 3 hindi pa bayad na installment
        private void LoadSchedule(int assessmentId)
        {
            loading = true;
            DataTable s = Db.Query(@"SELECT InstallmentNo, Description, DueDate, AmountDue - AmountPaid AS Remaining
                                     FROM dbo.PaymentSchedule WHERE AssessmentId = @a ORDER BY InstallmentNo",
                                   Db.P("@a", assessmentId));

            // i-reset muna lahat
            SetUpon(null, 0);
            SetInstallment(1, null, "", DateTime.MinValue, 0);
            SetInstallment(2, null, "", DateTime.MinValue, 0);
            SetInstallment(3, null, "", DateTime.MinValue, 0);

            decimal p = pending;   // ibawas muna ang mga bayad na "for verification" para hindi madoble
            int slot = 1;
            foreach (DataRow x in s.Rows)
            {
                decimal rem = Db.Dec(x["Remaining"]);
                decimal take = Math.Min(rem, p);
                p -= take;
                rem -= take;

                int no = Db.Int(x["InstallmentNo"]);
                DateTime due = Convert.ToDateTime(x["DueDate"]);
                if (no == 0)
                {
                    SetUpon(due, rem);
                }
                else if (rem > 0 && slot <= 3)
                {
                    SetInstallment(slot, "ok", Db.Str(x["Description"]), due, rem);
                    slot++;
                }
            }
            loading = false;
        }

        private void SetUpon(DateTime? due, decimal remaining)
        {
            remUpon = remaining;
            bool canPay = due != null && remaining > 0;

            chkUponEnrollment.Checked = false;
            chkUponEnrollment.Enabled = true;                 // ★ BINAGO: hindi na i-disable (kapag disabled, laging gray ang font)
            chkUponEnrollment.AutoCheck = canPay;             // ★ BAGO: hindi ma-check kung wala pang babayaran
            chkUponEnrollment.ForeColor = Color.Black;        // ★ BAGO: itim na font
            chkUponEnrollment.Cursor = canPay ? Cursors.Hand : Cursors.Default;   // ★ BAGO

            chkUponEnrollment.Text = (due != null && remaining <= 0) ? "Upon enrollment (paid)" : "Upon enrollment";
            lblDueUponEnrollment.Text = due == null ? "—" : due.Value.ToString("MMM d, yyyy");
            lblAmountUponEnrollment.Text = remaining.ToString("N2");
        }

        private void SetInstallment(int slot, string ok, string desc, DateTime due, decimal remaining)
        {
            CheckBox chk = slot == 1 ? chkInstallment1 : slot == 2 ? chkInstallment2 : chkInstallment3;
            Label lblDue = slot == 1 ? lblDueInstallment1 : slot == 2 ? lblDueInstallment2 : lblDueInstallment3;
            Label lblAmt = slot == 1 ? lblAmountInstallment1 : slot == 2 ? lblAmountInstallment2 : lblAmountInstallment3;

            bool has = ok != null;
            chk.Checked = false;
            chk.Enabled = has;
            chk.Text = has ? desc : "—";                       // hal. "Installment 4"  (Full payment: wala)
            lblDue.Text = has ? due.ToString("MMM d, yyyy") : "—";
            lblAmt.Text = remaining.ToString("N2");

            if (slot == 1) { rem1 = remaining; desc1 = desc; }
            else if (slot == 2) { rem2 = remaining; desc2 = desc; }
            else { rem3 = remaining; desc3 = desc; }
        }

        // ---------------- Pag-check sa schedule → Amount to pay ----------------
        private void chkUponEnrollment_CheckedChanged(object sender, EventArgs e) { ComputeFromChecks(); }
        private void chkInstallment1_CheckedChanged(object sender, EventArgs e) { ComputeFromChecks(); }
        private void chkInstallment2_CheckedChanged(object sender, EventArgs e) { ComputeFromChecks(); }
        private void chkInstallment3_CheckedChanged(object sender, EventArgs e) { ComputeFromChecks(); }

        private void ComputeFromChecks()
        {
            if (loading) return;
            decimal sum = 0;
            if (chkUponEnrollment.Checked) sum += remUpon;
            if (chkInstallment1.Checked) sum += rem1;
            if (chkInstallment2.Checked) sum += rem2;
            if (chkInstallment3.Checked) sum += rem3;
            txtAmountToPay.Text = sum > 0 ? sum.ToString("N2") : "";
        }
        private void cmbMethod_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool cash = cmbMethod.Text == "Cash";
            txtCashTendered.Enabled = cash;
            if (!cash) txtCashTendered.Text = "";
            ComputeChange();
        }
        private void txtAmountToPay_TextChanged(object sender, EventArgs e) { ComputeChange(); }
        private void txtCashTendered_TextChanged(object sender, EventArgs e) { ComputeChange(); }

        private void ComputeChange()
        {
            decimal amount = Ui.ParseMoney(txtAmountToPay.Text);
            if (cmbMethod.Text == "Cash")
            {
                decimal tendered = Ui.ParseMoney(txtCashTendered.Text);
                txtChange.Text = (amount > 0 && tendered >= amount) ? (tendered - amount).ToString("N2") : "";
            }
            else
            {
                txtChange.Text = "0.00";
            }
            txtBalanceAfterPayment.Text = enrollmentId == 0 ? "" : Math.Max(0, balance - pending - amount).ToString("N2");
        }

        private void btnClear_Click_1(object sender, EventArgs e)
        {
            ClearPayment();
        }
        private void ClearPayment()
        {
            loading = true;
            chkUponEnrollment.Checked = false;
            chkInstallment1.Checked = false;
            chkInstallment2.Checked = false;
            chkInstallment3.Checked = false;
            loading = false;

            cmbMethod.SelectedIndex = 0;
            txtAmountToPay.Clear();
            txtCashTendered.Clear();
            txtChange.Clear();
            txtDate.Text = DateTime.Today.ToString("MMM d, yyyy");
            txtReceiptNo.Text = NextReceiptNo();
            ComputeChange();
        }

        private void ClearAll()
        {
            enrollmentId = 0; balance = 0; pending = 0; totalPaid = 0;
            lblNameVal.Text = "—"; lblGradeSectionVal.Text = "—"; lblPlanVal.Text = "—"; lblStatusVal.Text = "—";
            lblTotalAssessmentVal.Text = "0.00"; lblTotalPaidVal.Text = "0.00"; lblBalanceVal.Text = "0.00"; lblDueNowVal.Text = "0.00";
            loading = true;
            SetUpon(null, 0);
            SetInstallment(1, null, "", DateTime.MinValue, 0);
            SetInstallment(2, null, "", DateTime.MinValue, 0);
            SetInstallment(3, null, "", DateTime.MinValue, 0);
            loading = false;
            ClearPayment();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {

            if (enrollmentId == 0) { MessageBox.Show("Please search for a student first, or click Pay in Student Management."); return; }

            decimal amount = Ui.ParseMoney(txtAmountToPay.Text);
            decimal max = balance - pending;
            if (amount <= 0) { MessageBox.Show("Please enter the Amount to pay or check the items to pay in the Payment schedule."); return; }
            if (amount > max) { MessageBox.Show("Amount exceeds the balance. Maximum allowed: " + Ui.Peso(max)); return; }
            if (totalPaid + pending == 0 && amount < Billing.RegistrationFee)
            {
                MessageBox.Show("First payment: at least ₱1,000.00 (registration fee) is required to reserve the slot.");
                return;
            }

            string method = cmbMethod.Text;
            decimal tendered = amount, change = 0;
            string reference = null;
            if (method == "Cash")
            {
                tendered = Ui.ParseMoney(txtCashTendered.Text);
                if (tendered < amount) { MessageBox.Show("Cash tendered is not enough."); return; }
                change = tendered - amount;
            }
            else
            {
                reference = Ui.Prompt(method + " reference no.", "Enter the " + method + " reference / transaction no.:", "");
                if (string.IsNullOrWhiteSpace(reference)) { MessageBox.Show("A reference no. is required for " + method + "."); return; }
            }

            // Description ng binayaran (hal. "Installment 3, Installment 4")
            List<string> items = new List<string>();
            decimal checkedSum = 0;
            if (chkUponEnrollment.Checked) { items.Add(descUpon); checkedSum += remUpon; }
            if (chkInstallment1.Checked) { items.Add(desc1); checkedSum += rem1; }
            if (chkInstallment2.Checked) { items.Add(desc2); checkedSum += rem2; }
            if (chkInstallment3.Checked) { items.Add(desc3); checkedSum += rem3; }
            string description = items.Count == 0 ? "Payment on account" : string.Join(", ", items);
            if (items.Count > 0 && amount < checkedSum) description += " (partial)";
            if (totalPaid + pending == 0) description = "Registration fee — " + description;

            try
            {
                DataTable t = Db.Query(@"
                    INSERT INTO dbo.Payments (EnrollmentId, Description, Method, ReferenceNo, Amount, CashTendered,
                                              ChangeAmount, Status, RecordedBy)
                    OUTPUT INSERTED.PaymentId, INSERTED.ReceiptNo
                    VALUES (@id, @d, @m, @ref, @amt, @ten, @chg, 'For Verification', @by)",
                    Db.P("@id", enrollmentId), Db.P("@d", description), Db.P("@m", method), Db.P("@ref", reference),
                    Db.P("@amt", amount), Db.P("@ten", tendered), Db.P("@chg", change), Db.P("@by", Session.Display));

                lastPaymentId = Db.Int(t.Rows[0]["PaymentId"]);
                string receiptNo = Db.Str(t.Rows[0]["ReceiptNo"]);

                MessageBox.Show("Payment saved.\n\nOR No.: " + receiptNo + "\nAmount: " + Ui.Peso(amount) +
                 (method == "Cash" ? "\nChange: " + Ui.Peso(change) : "") +
                 "\n\nThis payment is now in Payments to Verify for verification.",
                                 "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadAccount(enrollmentId);
                txtReceiptNo.Text = receiptNo;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnPrintReceipt_Click(object sender, EventArgs e)
        {
            if (lastPaymentId == 0)
            {
                MessageBox.Show("No payment has been saved yet. Save a payment first, or reprint from Receipts.");
                return;
            }
            Printer.PrintLines("OFFICIAL RECEIPT", StudentInfo.ReceiptLines(lastPaymentId));
        }

        private void btnPrintSoa_Click(object sender, EventArgs e)
        {
            if (enrollmentId == 0) { MessageBox.Show("Please select a student first."); return; }
            Printer.PrintLines("STATEMENT OF ACCOUNT", StudentInfo.SoaLines(enrollmentId));
        }

        private void chkUponEnrollment_CheckedChanged_1(object sender, EventArgs e)
        {

        }

        private void btnRecordPayment_Click(object sender, EventArgs e)
        {

        }

        private void btnReceipts_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierReceipts());
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierReports());
        }

        private string NextReceiptNo()
        {
            try { return Db.Int(Db.Scalar("SELECT ISNULL(MAX(PaymentId), 0) + 1 FROM dbo.Payments")).ToString("000000"); }
            catch { return ""; }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e) { }
        private void lblPlanVal_Click(object sender, EventArgs e) { }




        // ---------- change ----------

      

      

   
        

        private void btnStudent_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierStudentManagemen());
        }

        private void btnToVerify_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new CashierToVerify());
        }

        
    }
}
    
