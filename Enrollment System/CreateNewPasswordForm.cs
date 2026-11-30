using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using static Enrollment_System.DB;

namespace Enrollment_System
{
    public partial class CreateNewPasswordForm : Form
    {
        public CreateNewPasswordForm()
        {
            InitializeComponent();
            txtbNewPassword.UseSystemPasswordChar = true;
            txtbConfirmPassword.UseSystemPasswordChar = true;

            btnCreatePassword.Click -= btnCreatePassword_Click; btnCreatePassword.Click += btnCreatePassword_Click;
            btnCancel.Click -= btnCancel_Click; btnCancel.Click += btnCancel_Click;
        }

        private void btnCreatePassword_Click(object sender, EventArgs e)
        {
            string username = txtbUsername.Text.Trim();
            string newPassword = txtbNewPassword.Text;
            string confirmPassword = txtbConfirmPassword.Text;

            if (username == "" || newPassword == "" || confirmPassword == "")
            {
                MessageBox.Show("Please fill in all fields.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (newPassword.Length < 6)
            {
                MessageBox.Show("Dapat 6 characters pataas ang password.", "Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (newPassword != confirmPassword)
            {
                MessageBox.Show("Passwords do not match! Please check and try again.", "Password Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtbNewPassword.Clear();
                txtbConfirmPassword.Clear();
                txtbNewPassword.Focus();
                return;
            }

            try
            {
                int rows = Db.Exec("UPDATE dbo.Users SET PasswordHash = @p WHERE Username = @u",
                                   Db.P("@p", Db.Hash(newPassword)), Db.P("@u", username));
                if (rows == 0)
                {
                    MessageBox.Show("Username not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                MessageBox.Show("Password successfully updated! Mag-sign in gamit ang bagong password.", "Success",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();   // babalik sa Sign In
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void CreateNewPasswordForm_Load(object sender, EventArgs e)
        {

        }
    }
}
