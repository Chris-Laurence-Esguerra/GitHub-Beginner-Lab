using System;
using System.Linq;
using System.Windows.Forms;
using static Enrollment_System.DB;

namespace Enrollment_System
{
    // Mga form na puwedeng padalhan ng student (hal. Record Payment, Assessment)
   

    // ---------------------------------------------------------------
    // Navigation ng sidebar (Dashboard, Student, Enrollment, ... Log out)
    // Hinahanap ang form ayon sa pangalan, kaya hindi magka-error
    // kahit iba ang pangalan ng form — ilista lang dito.
    // ---------------------------------------------------------------
    public static class Nav
    {
        private static bool closingByCode;

        // Tinatawag sa constructor ng bawat form (maliban sa Login)
        public static void Setup(Form f)
        {
            // pangalan ng user at school year sa header (kung may ganitong label)
            try
            {
                Ui.SetText(f, Session.Display, "lblUserName", "lblUsername", "lblUser", "lblFullName");
                Ui.SetText(f, "School year " + Db.SchoolYearName, "lblSchoolYear", "lblSY");
            }
            catch { }

            // Log out button (btnLogout)
            foreach (string b in new[] { "btnLogout", "btnLogOut", "btnLog_out" })
                Ui.OnClick(f, b, (s, e) => Logout(f));

            // pag pinindot ang X ng window → isasara ang buong program
            f.FormClosed += (s, e) => { if (!closingByCode) Application.Exit(); };
        }

        // Bubuksan ang bagong form at isasara ang kasalukuyan
        public static void Go(Form current, Form next)
        {
            next.StartPosition = FormStartPosition.Manual;
            next.Location = current.Location;
            next.WindowState = current.WindowState;
            next.Show();

            closingByCode = true;
            try { current.Close(); }
            finally { closingByCode = false; }
        }

        // Galing sa Login
        public static void OpenDashboard(Form login, string role)
        {
            Form f;
            if (role == "Cashier") f = new CashierEnrollmentDashboard();
            else f = new RegistrarEnrollmentDashboard();
            f.StartPosition = FormStartPosition.CenterScreen;
            f.Show();
            login.Hide();
        }

        public static void Logout(Form current)
        {
            if (MessageBox.Show("Mag-log out?", "Log out", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            Session.Clear();
            LogInForm login = Application.OpenForms.OfType<LogInForm>().FirstOrDefault();
            if (login == null) login = new LogInForm();
            login.ResetFields();
            login.StartPosition = FormStartPosition.CenterScreen;
            login.Show();

            closingByCode = true;
            try { current.Close(); }
            finally { closingByCode = false; }
        }
    }
}
