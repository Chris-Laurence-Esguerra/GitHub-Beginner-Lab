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
    public partial class CashierReports : Form
    {
        private GridPager pager;

        private DataTable schoolYears;
        private const string SearchPlaceholder = "Search name, Student ID., LRN";

        public CashierReports() : this(null) { }
        public CashierReports(string username)
        {
            InitializeComponent(); 
            Session.Remember(username);
            Nav.Setup(this);

            pager = new GridPager(this, dataGridView1Reportsmanagement, 10);
            Ui.Combo(cmbFilterStatus, "All status", "Paid", "For Verification", "Rejected");
            cmbFilterStatus.SelectedItem = "Paid";              // collection = mga verified na bayad
            dtpDailyCollectionReport.Value = DateTime.Today;
            LoadSchoolYears();

            txtSearchStudent.Text = SearchPlaceholder;
            txtSearchStudent.ForeColor = Color.Gray;


            // ikonekta ang events
            this.Load -= CashierReports_Load; this.Load += CashierReports_Load;
            dtpDailyCollectionReport.ValueChanged -= dtpDailyCollectionReport_ValueChanged; dtpDailyCollectionReport.ValueChanged += dtpDailyCollectionReport_ValueChanged;
            cmbSchoolYear.SelectedIndexChanged -= cmbSchoolYear_SelectedIndexChanged; cmbSchoolYear.SelectedIndexChanged += cmbSchoolYear_SelectedIndexChanged;
            cmbFilterStatus.SelectedIndexChanged -= cmbFilterStatus_SelectedIndexChanged; cmbFilterStatus.SelectedIndexChanged += cmbFilterStatus_SelectedIndexChanged;
            txtSearchStudent.TextChanged -= txtSearchStudent_TextChanged; txtSearchStudent.TextChanged += txtSearchStudent_TextChanged;
            btnPrint.Click -= btnPrint_Click; btnPrint.Click += btnPrint_Click;
            btnExportExcel.Click -= btnExportExcel_Click; btnExportExcel.Click += btnExportExcel_Click;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnRecordPayment.Click -= btnRecordPayment_Click; btnRecordPayment.Click += btnRecordPayment_Click;
            btnToVerify.Click -= btnToVerify_Click; btnToVerify.Click += btnToVerify_Click;
            btnReceipts.Click -= btnReceipts_Click; btnReceipts.Click += btnReceipts_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }

        private void CashierReports_Load(object sender, EventArgs e)
        {
            LoadReport();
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

        // Daily Collection Report ng napiling petsa
        private void LoadReport()
        {
            try
            {
                DataTable t = Db.Query(@"
                    SELECT p.PaymentId, p.ReceiptNo AS [OR No], v.StudentNo AS [Student No], v.FullName AS [Student],
                           p.Description, p.Method, p.Amount, p.Status, p.RecordedBy AS [Cashier]
                    FROM dbo.Payments p
                    JOIN dbo.vEnrollmentList v ON v.EnrollmentId = p.EnrollmentId
                    WHERE CAST(p.RecordedAt AS DATE) = @d AND v.SchoolYearId = @sy
                    ORDER BY p.PaymentId",
                    Db.P("@d", dtpDailyCollectionReport.Value.Date), Db.P("@sy", SelectedSchoolYearId()));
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
            string status = cmbFilterStatus.SelectedIndex > 0 ? "Status = '" + cmbFilterStatus.Text + "'" : "";

            string k = txtSearchStudent.Text;
            if (k == SearchPlaceholder) k = "";   // ★ BAGO: placeholder lang ito → ipakita agad lahat
            string search = Ui.LikeAny(k, "OR No", "Student No", "Student", "Description", "Method");   // ★ BINAGO: k na ang ginagamit

            pager.SetFilter(Ui.And(status, search));
            Ui.SetText(this, Ui.Peso(Total(pager.FilteredTable(), null)), "lblTotalVal", "lblTotalCollectionVal");
        }

        private decimal Total(DataTable t, string method)
        {
            decimal sum = 0;
            foreach (DataRow r in t.Rows)
                if (method == null || Db.Str(r["Method"]) == method) sum += Db.Dec(r["Amount"]);
            return sum;
        }

        private void dtpDailyCollectionReport_ValueChanged(object sender, EventArgs e) { LoadReport(); }
        private void cmbSchoolYear_SelectedIndexChanged(object sender, EventArgs e) { LoadReport(); }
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

        private void btnPrint_Click(object sender, EventArgs e)
        {
            DataTable t = pager.FilteredTable();
            if (t.Rows.Count == 0) { MessageBox.Show("No collections found for the selected date."); return; }

            List<PrintLine> footer = new List<PrintLine>();
            footer.Add(PrintLine.N("Cash", Total(t, "Cash").ToString("N2")));
            footer.Add(PrintLine.N("GCash", Total(t, "GCash").ToString("N2")));
            footer.Add(PrintLine.N("Bank Transfer", Total(t, "Bank Transfer").ToString("N2")));
            footer.Add(PrintLine.B("TOTAL COLLECTION", Ui.Peso(Total(t, null))));

            string subtitle = "Date: " + dtpDailyCollectionReport.Value.ToString("MMMM d, yyyy") + "   ·   " +
                              cmbSchoolYear.Text + "   ·   Status: " + cmbFilterStatus.Text;
            Printer.PrintTable("DAILY COLLECTION REPORT", subtitle, t, footer);
        }

        private void btnExportExcel_Click(object sender, EventArgs e)
        {
            Printer.ExportCsv(pager.FilteredTable(),
                "DailyCollection_" + dtpDailyCollectionReport.Value.ToString("yyyy-MM-dd") + ".csv");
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
            Nav.Go(this, new CashierReceipts());
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            LoadReport();
        }
    }
}
