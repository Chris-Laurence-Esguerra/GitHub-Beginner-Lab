using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Enrollment_System.DB;

namespace Enrollment_System
{
    public partial class RegistarEnrollment : Form
    {
        private string loadedStudentNo = null;

        public RegistarEnrollment() : this(null) { }

        public RegistarEnrollment(string username)
        {
            InitializeComponent();
            Session.Remember(username);
            Nav.Setup(this);

            txtSchoolYear.ReadOnly = true;
            txtDateOfEnrollment.ReadOnly = true;
            txtEncodedBy.ReadOnly = true;
            txtStudentNo.ReadOnly = true;
            txtAge.ReadOnly = true;
            txtLRN.MaxLength = 12;
            txtContactNo.MaxLength = 11;
            txtGuardianContactNo.MaxLength = 11;

            Ui.Combo(cmbGradeLevel, "Grade 7", "Grade 8", "Grade 9", "Grade 10");
            Ui.Combo(cmbSex, "Male", "Female");
            Ui.Combo(cmbSchoolType, "Public", "Private");
            cmbEnrollmentType.DropDownStyle = ComboBoxStyle.DropDownList;

            // ikonekta ang events
            this.Load -= RegistarEnrollment_Load; this.Load += RegistarEnrollment_Load;
            cmbGradeLevel.SelectedIndexChanged -= cmbGradeLevel_SelectedIndexChanged; cmbGradeLevel.SelectedIndexChanged += cmbGradeLevel_SelectedIndexChanged;
            cmbEnrollmentType.SelectedIndexChanged -= cmbEnrollmentType_SelectedIndexChanged; cmbEnrollmentType.SelectedIndexChanged += cmbEnrollmentType_SelectedIndexChanged;
            dtpBirthdate.ValueChanged -= dtpBirthdate_ValueChanged; dtpBirthdate.ValueChanged += dtpBirthdate_ValueChanged;
            txtSearchStudent.KeyDown -= txtSearchStudent_TextChanged; txtSearchStudent.KeyDown += txtSearchStudent_TextChanged;
            btnClearForm.Click -= btnClearForm_Click; btnClearForm.Click += btnClearForm_Click;
            btnSave.Click -= btnSave_Click; btnSave.Click += btnSave_Click;
            btnDashboard.Click -= btnDashboard_Click; btnDashboard.Click += btnDashboard_Click;
            btnStudent.Click -= btnStudent_Click; btnStudent.Click += btnStudent_Click;
            btnEnrollment.Click -= btnEnrollment_Click; btnEnrollment.Click += btnEnrollment_Click;
            btnAssessment.Click -= btnAssessment_Click; btnAssessment.Click += btnAssessment_Click;
            btnReport.Click -= btnReport_Click; btnReport.Click += btnReport_Click;
        }

        private void label27_Click(object sender, EventArgs e)
        {
           
        }

        private void RegistarEnrollment_Load(object sender, EventArgs e)
        {
            ClearForm();
        }
        private int SelectedGrade()
        {
            return cmbGradeLevel.SelectedIndex < 0 ? 0 : cmbGradeLevel.SelectedIndex + 7;
        }

        private void cmbGradeLevel_SelectedIndexChanged(object sender, EventArgs e)
        {
            cmbEnrollmentType.Items.Clear();
            int grade = SelectedGrade();
            if (grade == 0) { txtStudentNo.Text = ""; return; }

            if (grade == 7)
                cmbEnrollmentType.Items.AddRange(new object[] { "New enrollment", "Transferee" });   // walang Returnee sa Grade 7
            else
                cmbEnrollmentType.Items.AddRange(new object[] { "New enrollment", "Returnee", "Transferee" });

            if (loadedStudentNo != null && cmbEnrollmentType.Items.Contains("Returnee"))
                cmbEnrollmentType.SelectedItem = "Returnee";
            else
                cmbEnrollmentType.SelectedIndex = 0;
        }

        private void cmbEnrollmentType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbEnrollmentType.SelectedIndex < 0) return;
            if (cmbEnrollmentType.Text == "Returnee")
            {
                txtStudentNo.Text = loadedStudentNo ?? "(search for the existing record)";
            }
            else
            {
                loadedStudentNo = null;                     // hindi na Returnee → bagong student
                txtStudentNo.Text = NextStudentNo(null, null);
            }
        }

        private void dtpBirthdate_ValueChanged(object sender, EventArgs e)
        {
            DateTime b = dtpBirthdate.Value.Date;
            int age = DateTime.Today.Year - b.Year;
            if (b > DateTime.Today.AddYears(-age)) age--;
            txtAge.Text = age < 0 ? "0" : age.ToString();
        }
        private string NextStudentNo(SqlConnection con, SqlTransaction tr)
        {
            string year = Db.SchoolYearName.Length >= 4 ? Db.SchoolYearName.Substring(0, 4) : DateTime.Today.Year.ToString();
            string prefix = year + "-";
            string sql = "SELECT ISNULL(MAX(CAST(RIGHT(StudentNo, 4) AS INT)), 0) + 1 FROM dbo.Students WHERE StudentNo LIKE @p";
            object o;
            if (con == null) o = Db.Scalar(sql, Db.P("@p", prefix + "%"));
            else o = Db.Cmd(con, tr, sql, Db.P("@p", prefix + "%")).ExecuteScalar();
            return prefix + Db.Int(o).ToString("0000");
        }

        private void btnClearForm_Click(object sender, EventArgs e)
        {
            ClearForm();
        }
        private void ClearForm()
        {
            loadedStudentNo = null;
            txtSchoolYear.Text = Db.SchoolYearName;
            txtDateOfEnrollment.Text = DateTime.Today.ToString("MMM d, yyyy");
            txtEncodedBy.Text = Session.Display;

            cmbGradeLevel.SelectedIndex = -1;
            cmbEnrollmentType.Items.Clear();
            txtStudentNo.Clear();

            txtLRN.Clear(); txtLastName.Clear(); txtFirstName.Clear(); txtMiddleName.Clear();
            txtContactNo.Clear(); txtAddress.Clear(); txtPreviousSchool.Clear(); txtSchoolID.Clear();
            txtSchoolAddress.Clear(); txtGuardianName.Clear(); txtRelationship.Clear(); txtGuardianContactNo.Clear();
            txtSearchStudent.Clear();

            dtpBirthdate.Value = DateTime.Today.AddYears(-12);
            dtpBirthdate_ValueChanged(null, EventArgs.Empty);
            cmbSex.SelectedIndex = -1;
            cmbSchoolType.SelectedIndex = -1;
            cmbGradeLevel.Focus();
        }

        private void txtSearchStudent_TextChanged(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;

            string k = txtSearchStudent.Text.Trim();
            if (k == "") { MessageBox.Show("Ilagay ang pangalan, Student ID o LRN."); return; }

            DataTable t = Db.Query(@"
                SELECT TOP 30 s.StudentNo AS [Student No], s.LRN,
                       s.LastName + ', ' + s.FirstName AS [Name],
                       (SELECT TOP 1 'Grade ' + CAST(e.Grade AS VARCHAR(2)) + ' (' + sy.Name + ')'
                        FROM dbo.Enrollments e JOIN dbo.SchoolYears sy ON sy.SchoolYearId = e.SchoolYearId
                        WHERE e.StudentNo = s.StudentNo ORDER BY sy.StartDate DESC) AS [Last enrollment]
                FROM dbo.Students s
                WHERE s.StudentNo LIKE @k OR s.LRN LIKE @k OR s.LastName LIKE @k OR s.FirstName LIKE @k
                ORDER BY s.LastName, s.FirstName", Db.P("@k", "%" + k + "%"));

            if (t.Rows.Count == 0) { MessageBox.Show("Walang nahanap na student."); return; }
            DataRow pick = Ui.PickRow(t, "Piliin ang student");
            if (pick != null) LoadExistingStudent(Db.Str(pick["Student No"]));
        }
        private void LoadExistingStudent(string studentNo)
        {
            DataTable t = Db.Query(@"
                SELECT s.*, last.Grade AS LastGrade, last.SchoolYearId AS LastSY
                FROM dbo.Students s
                OUTER APPLY (SELECT TOP 1 e.Grade, e.SchoolYearId FROM dbo.Enrollments e
                             JOIN dbo.SchoolYears sy ON sy.SchoolYearId = e.SchoolYearId
                             WHERE e.StudentNo = s.StudentNo ORDER BY sy.StartDate DESC) last
                WHERE s.StudentNo = @s", Db.P("@s", studentNo));
            if (t.Rows.Count == 0) return;
            DataRow r = t.Rows[0];

            if (Db.Int(r["LastSY"]) == Db.SchoolYearId)
            {
                MessageBox.Show(r["FirstName"] + " is already enrolled for SY " + Db.SchoolYearName +
                                ".\nPlease check Student Management.", "Enrollment", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int nextGrade = Db.Int(r["LastGrade"]) + 1;
            if (nextGrade > 10)
            {
                MessageBox.Show("This student has already completed Grade 10 and can no longer be enrolled as a Returnee.");
                return;
            }
            if (nextGrade < 8) nextGrade = 8;          // walang Returnee sa Grade 7

            loadedStudentNo = studentNo;
            txtLRN.Text = Db.Str(r["LRN"]);
            txtLastName.Text = Db.Str(r["LastName"]);
            txtFirstName.Text = Db.Str(r["FirstName"]);
            txtMiddleName.Text = Db.Str(r["MiddleName"]);
            dtpBirthdate.Value = Convert.ToDateTime(r["BirthDate"]);
            cmbSex.SelectedItem = Db.Str(r["Sex"]);
            txtContactNo.Text = Db.Str(r["ContactNo"]);
            txtAddress.Text = Db.Str(r["Address"]);
            txtGuardianName.Text = Db.Str(r["GuardianName"]);
            txtRelationship.Text = Db.Str(r["GuardianRelationship"]);
            txtGuardianContactNo.Text = Db.Str(r["GuardianContactNo"]);
            txtPreviousSchool.Text = "(This school) " + Printer.SchoolName;
            txtSchoolID.Text = "";
            txtSchoolAddress.Text = Printer.SchoolAddress;
            cmbSchoolType.SelectedItem = "Private";

            if (cmbGradeLevel.SelectedIndex == nextGrade - 7)
                cmbGradeLevel_SelectedIndexChanged(null, EventArgs.Empty);
            else
                cmbGradeLevel.SelectedIndex = nextGrade - 7;      // → Returnee ang type
            txtStudentNo.Text = loadedStudentNo;

            MessageBox.Show("Existing record loaded (" + studentNo + ").\nThe existing Student No. will be used — no new ID will be generated.",
                            "Returnee", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private string CheckInput()
        {
            string type = cmbEnrollmentType.Text;
            if (SelectedGrade() == 0) return "Please select a Grade level.";
            if (type == "") return "Please select an Enrollment type.";
            if (type == "Returnee" && loadedStudentNo == null) return "Returnee: search for the existing record first using the Search box (press Enter).";
            if (!Regex.IsMatch(txtLRN.Text.Trim(), @"^\d{12}$")) return "LRN must be exactly 12 digits.";
            if (txtLastName.Text.Trim() == "") return "Please enter the Last name.";
            if (txtFirstName.Text.Trim() == "") return "Please enter the First name.";
            if (cmbSex.SelectedIndex < 0) return "Please select Sex.";
            int age = Db.Int(txtAge.Text);
            if (age < 9 || age > 25) return "Birthdate seems incorrect (age: " + age + ").";
            if (!Regex.IsMatch(txtContactNo.Text.Trim(), @"^09\d{9}$")) return "Contact no. must be 11 digits and start with 09.";
            if (txtAddress.Text.Trim() == "") return "Please enter the Address.";
            if (type != "Returnee")
            {
                if (txtPreviousSchool.Text.Trim() == "") return "Please enter the Previous school.";
                if (txtSchoolAddress.Text.Trim() == "") return "Please enter the School address.";
                if (cmbSchoolType.SelectedIndex < 0) return "Please select the School type.";
            }
            if (txtGuardianName.Text.Trim() == "") return "Please enter the Guardian name.";
            if (txtRelationship.Text.Trim() == "") return "Please enter the Relationship.";
            if (!Regex.IsMatch(txtGuardianContactNo.Text.Trim(), @"^09\d{9}$")) return "Guardian contact no. must be 11 digits and start with 09.";

            if (loadedStudentNo == null)
            {
                object dup = Db.Scalar("SELECT StudentNo FROM dbo.Students WHERE LRN = @l", Db.P("@l", txtLRN.Text.Trim()));
                if (dup != null)
                    return "This LRN is already registered (Student No. " + dup + ").\nSearch for the student and select Returnee.";
            }
            return null;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string error = CheckInput();
            if (error != null)
            {
                MessageBox.Show(error, "Missing / invalid input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string studentNo = loadedStudentNo;
            int enrollmentId = 0;

            try
            {
                using (SqlConnection con = AppConnection.GetConnection())
                {
                    con.Open();
                    using (SqlTransaction tr = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Students (bago = INSERT, Returnee = UPDATE)
                            string sqlStudent;
                            if (studentNo == null)
                            {
                                studentNo = NextStudentNo(con, tr);
                                sqlStudent = @"INSERT INTO dbo.Students (StudentNo, LRN, LastName, FirstName, MiddleName, BirthDate, Sex,
                                                      ContactNo, Address, GuardianName, GuardianRelationship, GuardianContactNo)
                                               VALUES (@no, @lrn, @ln, @fn, @mn, @bd, @sex, @cn, @addr, @gn, @gr, @gc)";
                            }
                            else
                            {
                                sqlStudent = @"UPDATE dbo.Students SET LastName = @ln, FirstName = @fn, MiddleName = @mn, BirthDate = @bd,
                                                      Sex = @sex, ContactNo = @cn, Address = @addr, GuardianName = @gn,
                                                      GuardianRelationship = @gr, GuardianContactNo = @gc
                                               WHERE StudentNo = @no AND LRN = @lrn";
                            }
                            Db.Cmd(con, tr, sqlStudent,
                                Db.P("@no", studentNo), Db.P("@lrn", txtLRN.Text.Trim()), Db.P("@ln", txtLastName.Text.Trim()),
                                Db.P("@fn", txtFirstName.Text.Trim()), Db.P("@mn", txtMiddleName.Text.Trim()),
                                Db.P("@bd", dtpBirthdate.Value.Date), Db.P("@sex", cmbSex.Text),
                                Db.P("@cn", txtContactNo.Text.Trim()), Db.P("@addr", txtAddress.Text.Trim()),
                                Db.P("@gn", txtGuardianName.Text.Trim()), Db.P("@gr", txtRelationship.Text.Trim()),
                                Db.P("@gc", txtGuardianContactNo.Text.Trim())).ExecuteNonQuery();

                            // 2. Enrollments (Status = Pending)
                            enrollmentId = Convert.ToInt32(Db.Cmd(con, tr, @"
                                INSERT INTO dbo.Enrollments (StudentNo, SchoolYearId, Grade, EnrollmentType, PreviousSchool,
                                       SchoolID, SchoolAddress, SchoolType, Status, DateEnrolled, EncodedBy)
                                VALUES (@no, @sy, @g, @type, @ps, @sid, @sa, @st, 'Pending', CAST(GETDATE() AS DATE), @by);
                                SELECT CAST(SCOPE_IDENTITY() AS INT);",
                                Db.P("@no", studentNo), Db.P("@sy", Db.SchoolYearId), Db.P("@g", SelectedGrade()),
                                Db.P("@type", cmbEnrollmentType.Text), Db.P("@ps", txtPreviousSchool.Text.Trim()),
                                Db.P("@sid", txtSchoolID.Text.Trim()), Db.P("@sa", txtSchoolAddress.Text.Trim()),
                                Db.P("@st", cmbSchoolType.Text), Db.P("@by", Session.Display)).ExecuteScalar());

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

            MessageBox.Show("Enrollment saved!\nStudent No.: " + studentNo + "\nStatus: Pending (for assessment)",
                            "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // Lalabas ang form na in-input (may Print button)
            Ui.ShowLines("Enrollment Form", StudentInfo.EnrollmentLines(enrollmentId));

            if (MessageBox.Show("Proceed to Assessment for this student?", "Assessment",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                RegistrarAssessment f = new RegistrarAssessment();
                Nav.Go(this, f);
                f.LoadStudent(studentNo);
                return;
            }
            ClearForm();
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

        }

        private void btnAssessment_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegistrarAssessment());
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            Nav.Go(this, new RegisrtrarReports());
        }
    }
}
