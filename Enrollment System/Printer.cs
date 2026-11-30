using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Enrollment_System
{
    public enum LineKind { Normal, Bold, Header, Separator, Warning }

    // Isang linya ng printout: text sa kaliwa, value sa kanan
    public class PrintLine
    {
        public string Left;
        public string Right;
        public LineKind Kind;

        public PrintLine(string left, string right, LineKind kind)
        {
            Left = left ?? ""; Right = right ?? ""; Kind = kind;
        }

        public static PrintLine N(string left, string right) { return new PrintLine(left, right, LineKind.Normal); }
        public static PrintLine B(string left, string right) { return new PrintLine(left, right, LineKind.Bold); }
        public static PrintLine H(string text) { return new PrintLine(text, "", LineKind.Header); }
        public static PrintLine W(string left, string right) { return new PrintLine(left, right, LineKind.Warning); }
        public static PrintLine Sep() { return new PrintLine("", "", LineKind.Separator); }
    }

    // Pag-print (may Print Preview) at Export to Excel (.csv)
    public static class Printer
    {
        public static string SchoolName = "PRIVATE GRADE SCHOOL / HIGH SCHOOL";
        public static string SchoolAddress = "123 School Ave., Quezon City";

        public static void PrintLines(string title, List<PrintLine> lines)
        {
            Font fTitle = new Font("Segoe UI", 13, FontStyle.Bold);
            Font fSchool = new Font("Segoe UI", 11, FontStyle.Bold);
            Font fNormal = new Font("Segoe UI", 9.5f);
            Font fBold = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            int index = 0;

            PrintDocument doc = new PrintDocument();
            doc.DocumentName = title;
            doc.BeginPrint += (s, e) => { index = 0; };
            doc.PrintPage += (s, e) =>
            {
                Graphics g = e.Graphics;
                Rectangle m = e.MarginBounds;
                float y = DrawHeader(g, m, title, fSchool, fTitle, fNormal);
                float lh = fNormal.GetHeight(g) + 3;
                StringFormat right = new StringFormat { Alignment = StringAlignment.Far };

                while (index < lines.Count)
                {
                    PrintLine ln = lines[index];
                    float h = ln.Kind == LineKind.Header ? lh + 8 : lh;
                    if (y + h > m.Bottom) { e.HasMorePages = true; return; }

                    if (ln.Kind == LineKind.Separator)
                    {
                        g.DrawLine(Pens.Gray, m.Left, y + lh / 2, m.Right, y + lh / 2);
                    }
                    else if (ln.Kind == LineKind.Header)
                    {
                        y += 6;
                        g.FillRectangle(new SolidBrush(Color.FromArgb(225, 233, 245)), m.Left, y, m.Width, lh);
                        g.DrawString(ln.Left, fBold, Brushes.Black, m.Left + 4, y);
                    }
                    else
                    {
                        Font f = ln.Kind == LineKind.Bold ? fBold : fNormal;
                        Brush b = ln.Kind == LineKind.Warning ? Brushes.Firebrick : Brushes.Black;
                        g.DrawString(ln.Left, f, b, new RectangleF(m.Left + 4, y, m.Width * 0.62f, lh));
                        g.DrawString(ln.Right, f, b, new RectangleF(m.Left, y, m.Width - 4, lh), right);
                    }
                    y += h;
                    index++;
                }
                e.HasMorePages = false;
            };

            Preview(doc);
            fTitle.Dispose(); fSchool.Dispose(); fNormal.Dispose(); fBold.Dispose();
        }

        // Pag-print ng table (reports / listahan)
        public static void PrintTable(string title, string subtitle, DataTable table, List<PrintLine> footer)
        {
            List<DataColumn> cols = table.Columns.Cast<DataColumn>()
                .Where(c => !Ui.HiddenCols.Contains(c.ColumnName)).ToList();

            Font fTitle = new Font("Segoe UI", 13, FontStyle.Bold);
            Font fSchool = new Font("Segoe UI", 11, FontStyle.Bold);
            Font fNormal = new Font("Segoe UI", 8.5f);
            Font fBold = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            int row = 0;
            bool footerDone = false;

            PrintDocument doc = new PrintDocument();
            doc.DocumentName = title;
            doc.DefaultPageSettings.Landscape = cols.Count > 6;
            doc.BeginPrint += (s, e) => { row = 0; footerDone = false; };
            doc.PrintPage += (s, e) =>
            {
                Graphics g = e.Graphics;
                Rectangle m = e.MarginBounds;
                float y = DrawHeader(g, m, title, fSchool, fTitle, fNormal);
                if (!string.IsNullOrEmpty(subtitle))
                {
                    g.DrawString(subtitle, fNormal, Brushes.Black, m.Left, y);
                    y += fNormal.GetHeight(g) + 6;
                }

                float lh = fNormal.GetHeight(g) + 4;
                float colW = (float)m.Width / Math.Max(1, cols.Count);

                // header ng table
                g.FillRectangle(new SolidBrush(Color.FromArgb(225, 233, 245)), m.Left, y, m.Width, lh);
                for (int c = 0; c < cols.Count; c++)
                    g.DrawString(cols[c].ColumnName, fBold, Brushes.Black, new RectangleF(m.Left + c * colW + 2, y + 1, colW - 4, lh));
                y += lh;

                while (row < table.Rows.Count)
                {
                    if (y + lh > m.Bottom) { e.HasMorePages = true; return; }
                    for (int c = 0; c < cols.Count; c++)
                    {
                        object v = table.Rows[row][cols[c]];
                        string text;
                        if (v is decimal) text = ((decimal)v).ToString("N2");
                        else if (v is DateTime) text = ((DateTime)v).ToString("MMM d, yyyy");
                        else text = Db.Str(v);
                        g.DrawString(text, fNormal, Brushes.Black, new RectangleF(m.Left + c * colW + 2, y + 1, colW - 4, lh));
                    }
                    g.DrawLine(Pens.Gainsboro, m.Left, y + lh, m.Right, y + lh);
                    y += lh;
                    row++;
                }

                if (!footerDone && footer != null)
                {
                    if (y + lh * (footer.Count + 1) > m.Bottom) { e.HasMorePages = true; return; }
                    y += 6;
                    StringFormat right = new StringFormat { Alignment = StringAlignment.Far };
                    foreach (PrintLine ln in footer)
                    {
                        Font f = ln.Kind == LineKind.Normal ? fNormal : fBold;
                        g.DrawString(ln.Left, f, Brushes.Black, m.Left, y);
                        g.DrawString(ln.Right, f, Brushes.Black, new RectangleF(m.Left, y, m.Width, lh), right);
                        y += lh;
                    }
                    footerDone = true;
                }
                e.HasMorePages = false;
            };

            Preview(doc);
            fTitle.Dispose(); fSchool.Dispose(); fNormal.Dispose(); fBold.Dispose();
        }

        private static float DrawHeader(Graphics g, Rectangle m, string title, Font fSchool, Font fTitle, Font fNormal)
        {
            StringFormat center = new StringFormat { Alignment = StringAlignment.Center };
            float y = m.Top;
            g.DrawString(SchoolName, fSchool, Brushes.Black, new RectangleF(m.Left, y, m.Width, 30), center);
            y += fSchool.GetHeight(g);
            g.DrawString(SchoolAddress + "  ·  SY " + Db.SchoolYearName, fNormal, Brushes.Black, new RectangleF(m.Left, y, m.Width, 20), center);
            y += fNormal.GetHeight(g) + 8;
            g.DrawString(title, fTitle, Brushes.Black, new RectangleF(m.Left, y, m.Width, 30), center);
            y += fTitle.GetHeight(g) + 2;
            g.DrawString("Printed: " + DateTime.Now.ToString("MMM d, yyyy h:mm tt") + "  ·  " + Session.Display,
                         fNormal, Brushes.Gray, new RectangleF(m.Left, y, m.Width, 20), center);
            y += fNormal.GetHeight(g) + 10;
            return y;
        }

        private static void Preview(PrintDocument doc)
        {
            using (PrintPreviewDialog dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Width = 950;
                dlg.Height = 720;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.ShowDialog();
            }
        }

        // Export sa Excel (.csv — bubukas sa Excel)
        public static void ExportCsv(DataTable table, string fileName)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Excel CSV (*.csv)|*.csv";
                sfd.FileName = fileName;
                if (sfd.ShowDialog() != DialogResult.OK) return;

                List<DataColumn> cols = table.Columns.Cast<DataColumn>()
                    .Where(c => !Ui.HiddenCols.Contains(c.ColumnName)).ToList();
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(string.Join(",", cols.Select(c => Csv(c.ColumnName))));
                foreach (DataRow r in table.Rows)
                {
                    sb.AppendLine(string.Join(",", cols.Select(c =>
                    {
                        object v = r[c];
                        if (v is DateTime) return Csv(((DateTime)v).ToString("yyyy-MM-dd"));
                        if (v is decimal) return ((decimal)v).ToString("0.00");
                        return Csv(Db.Str(v));
                    })));
                }
                File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("Na-export: " + sfd.FileName, "Export to Excel");
            }
        }

        private static string Csv(string s)
        {
            if (s.Contains(",") || s.Contains("\"") || s.Contains("\n"))
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }
}