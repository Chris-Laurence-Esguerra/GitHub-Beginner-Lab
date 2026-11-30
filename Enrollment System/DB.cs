using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace Enrollment_System
{
    public static class DB
    {
        public static string ConnectionString =
           @"Data Source=ITTCHAN-PC\SQLEXPRESS;Initial Catalog=EnrollmentDB;Integrated Security=True";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }
        public static class Session
        {
            public static string Username = "";
            public static string FullName = "";
            public static string Role = "";

            public static string Display
            {
                get { return string.IsNullOrEmpty(FullName) ? Username : FullName; }
            }

            public static void Remember(string username)
            {
                if (!string.IsNullOrEmpty(username) && string.IsNullOrEmpty(Username))
                    Username = username;
            }

            public static void Clear()
            {
                Username = ""; FullName = ""; Role = "";
            }
        }

        // ---------------------------------------------------------------
        // Maliliit na helper para sa SQL
        // ---------------------------------------------------------------
        public static class Db
        {
            public static SqlParameter P(string name, object value)
            {
                return new SqlParameter(name, value ?? DBNull.Value);
            }

            public static DataTable Query(string sql, params SqlParameter[] ps)
            {
                using (SqlConnection con = DatabaseConnection.GetConnection())
                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.AddRange(ps);
                    DataTable t = new DataTable();
                    da.Fill(t);
                    return t;
                }
            }

            public static int Exec(string sql, params SqlParameter[] ps)
            {
                using (SqlConnection con = DatabaseConnection.GetConnection())
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddRange(ps);
                    con.Open();
                    return cmd.ExecuteNonQuery();
                }
            }

            public static object Scalar(string sql, params SqlParameter[] ps)
            {
                using (SqlConnection con = DatabaseConnection.GetConnection())
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddRange(ps);
                    con.Open();
                    return cmd.ExecuteScalar();
                }
            }

            // para sa may transaction
            public static SqlCommand Cmd(SqlConnection con, SqlTransaction tr, string sql, params SqlParameter[] ps)
            {
                SqlCommand cmd = new SqlCommand(sql, con, tr);
                cmd.Parameters.AddRange(ps);
                return cmd;
            }

            public static decimal Dec(object o)
            {
                return (o == null || o == DBNull.Value) ? 0m : Convert.ToDecimal(o);
            }

            public static int Int(object o)
            {
                return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);
            }

            public static string Str(object o)
            {
                return (o == null || o == DBNull.Value) ? "" : o.ToString();
            }

            public static string Hash(string text)
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                    return BitConverter.ToString(b).Replace("-", "");
                }
            }

            // ---------- Active school year ----------
            private static int syId;
            private static string syName = "";
            private static DateTime syStart = new DateTime(DateTime.Today.Year, 6, 1);

            public static int SchoolYearId { get { LoadSchoolYear(); return syId; } }
            public static string SchoolYearName { get { LoadSchoolYear(); return syName; } }
            public static DateTime SchoolYearStart { get { LoadSchoolYear(); return syStart; } }

            private static void LoadSchoolYear()
            {
                if (syId > 0) return;
                DataTable t = Query("SELECT TOP 1 SchoolYearId, Name, StartDate FROM dbo.SchoolYears ORDER BY IsActive DESC, StartDate DESC");
                if (t.Rows.Count == 0) return;
                syId = Int(t.Rows[0]["SchoolYearId"]);
                syName = Str(t.Rows[0]["Name"]);
                syStart = Convert.ToDateTime(t.Rows[0]["StartDate"]);
            }
        }
    }
}
