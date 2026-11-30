using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using static Enrollment_System.DB;

namespace Enrollment_System
{
    public partial class LogInForm : Form
    {
        private Button btnShowPassword;
       
        public LogInForm()
        {
            InitializeComponent();
            txtbPassword.Multiline = false;
            txtbPassword.AutoSize = false;               // para puwedeng baguhin ang taas
            txtbPassword.Size = txtbUsername.Size;       // kapareho ng Username box
            txtbPassword.PasswordChar = '\0';
            txtbPassword.UseSystemPasswordChar = true;
            AddEyeButton();

            // ikonekta ang events (may -= para hindi madoble kung naka-connect na sa Designer)
            btnLogin.Click -= btnLogin_Click; btnLogin.Click += btnLogin_Click;
            btnCancel.Click -= btnCancel_Click_1; btnCancel.Click += btnCancel_Click_1;
            lnklbForgotPassword.LinkClicked -= lnklbForgotPassword_LinkClicked; lnklbForgotPassword.LinkClicked += lnklbForgotPassword_LinkClicked;
            txtbPassword.KeyDown -= txtbPassword_KeyDown; txtbPassword.KeyDown += txtbPassword_KeyDown;
        }

        // ---------------- Eye button ----------------
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);

        private void AddEyeButton()
        {
            // itago ang lumang eye icon galing Designer (kung meron)
            Control[] old = Controls.Find("pictureBox3", true);
            if (old.Length > 0) old[0].Visible = false;

            btnShowPassword = new Button();
            btnShowPassword.Text = "👁";
            btnShowPassword.Font = new Font("Segoe UI Emoji", 9f);
            btnShowPassword.FlatStyle = FlatStyle.Flat;
            btnShowPassword.FlatAppearance.BorderSize = 0;
            btnShowPassword.FlatAppearance.MouseOverBackColor = txtbPassword.BackColor;
            btnShowPassword.FlatAppearance.MouseDownBackColor = txtbPassword.BackColor;
            btnShowPassword.BackColor = txtbPassword.BackColor;
            btnShowPassword.Cursor = Cursors.Hand;
            btnShowPassword.TabStop = false;
            btnShowPassword.Width = 30;
            btnShowPassword.Dock = DockStyle.Right;

            txtbPassword.Controls.Add(btnShowPassword);   // sa LOOB ng textbox

            // para hindi matakpan ng button ang tinatype
            SendMessage(txtbPassword.Handle, 0xD3, (IntPtr)2, (IntPtr)(btnShowPassword.Width << 16));

            btnShowPassword.Click -= pictureBox3_Click;
            btnShowPassword.Click += pictureBox3_Click;

        }
        private void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtbUsername.Text.Trim();
            string password = txtbPassword.Text;

            if (username == "" || password == "")
            {
                MessageBox.Show("Please enter both username and password.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DataTable t = Db.Query(
                    "SELECT Username, FullName, Role FROM dbo.Users WHERE Username = @u AND PasswordHash = @p",
                    Db.P("@u", username), Db.P("@p", Db.Hash(password)));

                if (t.Rows.Count == 0)
                {
                    MessageBox.Show("Invalid username or password. Please try again.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtbPassword.Clear();
                    txtbPassword.Focus();
                    return;
                }

                Session.Username = Db.Str(t.Rows[0]["Username"]);
                Session.FullName = Db.Str(t.Rows[0]["FullName"]);
                Session.Role = Db.Str(t.Rows[0]["Role"]);

                MessageBox.Show("Login successful! Welcome, " + Session.Display + " (" + Session.Role + ").",
                                "Access granted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Nav.OpenDashboard(this, Session.Role);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void txtbPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnLogin_Click(sender, e);
            }
        }


        private void btnCancel_Click_1(object sender, EventArgs e)
        {
            // I-clear ang mga input kapag pinindot ang cancel
            txtbUsername.Clear();
            txtbPassword.Clear();
            txtbUsername.Focus();
        }

        private void lnklbForgotPassword_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (CreateNewPasswordForm f = new CreateNewPasswordForm())
            {
                f.StartPosition = FormStartPosition.CenterScreen;
                Hide();
                f.ShowDialog();
                Show();
            }
        }

        private void LogInForm_Load(object sender, EventArgs e)
        {

        }

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {
            txtbPassword.UseSystemPasswordChar = !txtbPassword.UseSystemPasswordChar;
            btnShowPassword.Text = txtbPassword.UseSystemPasswordChar ? "👁" : "🙈";
            txtbPassword.Focus();
            txtbPassword.SelectionStart = txtbPassword.Text.Length;
        }
        public void ResetFields()
        {
            txtbPassword.Clear();
            txtbPassword.UseSystemPasswordChar = true;
            if (btnShowPassword != null) btnShowPassword.Text = "👁";
            txtbUsername.Focus();
        }
    }
}
