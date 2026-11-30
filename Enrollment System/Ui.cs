using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Enrollment_System
{
    public static class Ui
    {
        // Mga column na hindi ipapakita sa grid at hindi ipi-print
        public static readonly string[] HiddenCols =
            { "EnrollmentId", "PaymentId", "AssessmentId", "SectionId", "SchoolYearId" };

        public static Control Find(Control root, string name)
        {
            Control[] r = root.Controls.Find(name, true);
            return r.Length > 0 ? r[0] : null;
        }

        // Ilalagay ang text sa unang control na makita sa listahan ng pangalan
        public static void SetText(Control root, string text, params string[] names)
        {
            foreach (string n in names)
            {
                Control c = Find(root, n);
                if (c != null) { c.Text = text; return; }
            }
        }

        public static void OnClick(Control root, string name, EventHandler handler)
        {
            Control c = Find(root, name);
            if (c != null) c.Click += handler;
        }

        public static void OnEnter(TextBox box, Action action)
        {
            box.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; action(); }
            };
        }

        public static string Peso(decimal d)
        {
            return "₱" + d.ToString("N2");
        }

        public static decimal ParseMoney(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0m;
            string clean = s.Replace("₱", "").Replace(",", "").Trim();
            decimal d;
            return decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out d) ? d : 0m;
        }

        public static void Combo(ComboBox cb, params string[] items)
        {
            cb.Items.Clear();
            cb.Items.AddRange(items);
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            if (items.Length > 0) cb.SelectedIndex = 0;
        }

        // ---------- DataGridView ----------
        public static void PrepareGrid(DataGridView g)
        {
            g.DataSource = null;
            g.Columns.Clear();
            g.AutoGenerateColumns = true;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.RowHeadersVisible = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
        }

        public static void AddButton(DataGridView g, string name, string text, string header)
        {
            if (g.Columns.Contains(name)) return;
            DataGridViewButtonColumn b = new DataGridViewButtonColumn();
            b.Name = name;
            b.HeaderText = header;
            b.Text = text;
            b.UseColumnTextForButtonValue = true;
            b.FlatStyle = FlatStyle.Popup;
            b.FillWeight = 45;
            g.Columns.Add(b);
        }

        public static void FormatGrid(DataGridView g)
        {
            foreach (string h in HiddenCols)
                if (g.Columns.Contains(h)) g.Columns[h].Visible = false;

            foreach (DataGridViewColumn c in g.Columns)
            {
                if (c.ValueType == typeof(decimal))
                {
                    c.DefaultCellStyle.Format = "N2";
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (c.ValueType == typeof(DateTime))
                {
                    c.DefaultCellStyle.Format = "MMM d, yyyy";
                }
            }

            // ang mga button (Actions) laging nasa dulo
            foreach (DataGridViewColumn c in g.Columns)
                if (c is DataGridViewButtonColumn) c.DisplayIndex = g.Columns.Count - 1;
        }

        // ---------- RowFilter helpers (DataView) ----------
        public static string Esc(string s)
        {
            return s.Replace("'", "''").Replace("[", "").Replace("]", "").Replace("*", "").Replace("%", "");
        }

        public static string LikeAny(string text, params string[] cols)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string t = Esc(text.Trim());
            return "(" + string.Join(" OR ",
                cols.Select(c => "Convert([" + c + "], 'System.String') LIKE '%" + t + "%'")) + ")";
        }

        public static string And(params string[] parts)
        {
            return string.Join(" AND ", parts.Where(p => !string.IsNullOrEmpty(p)));
        }

        // ---------- Graph bar (para sa dashboard) ----------
        public static Panel MakeBar(Label valueLabel)
        {
            Panel track = new Panel();
            track.Width = 140;
            track.Height = 12;
            track.BackColor = Color.Gainsboro;
            track.Left = Math.Max(0, valueLabel.Left - track.Width - 12);
            track.Top = valueLabel.Top + (valueLabel.Height - track.Height) / 2;
            valueLabel.Parent.Controls.Add(track);
            track.BringToFront();

            Panel fill = new Panel();
            fill.Height = track.Height;
            fill.Width = 0;
            fill.BackColor = Color.FromArgb(30, 111, 224);
            track.Controls.Add(fill);
            return fill;
        }

        public static void SetBar(Panel fill, int value, int max)
        {
            if (fill == null || fill.Parent == null) return;
            int w = max <= 0 ? 0 : (int)(fill.Parent.Width * Math.Min(1.0, (double)value / max));
            fill.Width = w;
        }

        // ---------- Dialogs ----------
        public static string Prompt(string title, string label, string defaultValue)
        {
            using (Form f = new Form())
            {
                f.Text = title;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MinimizeBox = false; f.MaximizeBox = false;
                f.ClientSize = new Size(400, 125);

                Label l = new Label { Text = label, Left = 15, Top = 15, Width = 370 };
                TextBox t = new TextBox { Left = 15, Top = 42, Width = 370, Text = defaultValue ?? "" };
                Button ok = new Button { Text = "OK", Left = 215, Top = 82, Width = 80, DialogResult = DialogResult.OK };
                Button cancel = new Button { Text = "Cancel", Left = 305, Top = 82, Width = 80, DialogResult = DialogResult.Cancel };
                f.Controls.AddRange(new Control[] { l, t, ok, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;

                return f.ShowDialog() == DialogResult.OK ? t.Text.Trim() : null;
            }
        }

        // Kapag maraming nahanap sa search, pipili sa listahan
        public static DataRow PickRow(DataTable t, string title)
        {
            if (t == null || t.Rows.Count == 0) return null;
            if (t.Rows.Count == 1) return t.Rows[0];

            using (Form f = new Form())
            {
                f.Text = title;
                f.StartPosition = FormStartPosition.CenterParent;
                f.ClientSize = new Size(640, 330);
                f.MinimizeBox = false;

                DataGridView g = new DataGridView();
                PrepareGrid(g);
                g.SetBounds(10, 10, 620, 270);
                g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                Button ok = new Button { Text = "Piliin", Left = 460, Top = 290, Width = 80, DialogResult = DialogResult.OK, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
                Button cancel = new Button { Text = "Cancel", Left = 550, Top = 290, Width = 80, DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
                f.Controls.AddRange(new Control[] { g, ok, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;

                g.DataSource = t;
                g.DataBindingComplete += (s, e) => FormatGrid(g);
                g.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) f.DialogResult = DialogResult.OK; };

                if (f.ShowDialog() != DialogResult.OK || g.CurrentRow == null) return null;
                return ((DataRowView)g.CurrentRow.DataBoundItem).Row;
            }
        }

        // Ipapakita ang info (View) na may Print button
        public static void ShowLines(string title, List<PrintLine> lines)
        {
            using (Form f = new Form())
            {
                f.Text = title;
                f.StartPosition = FormStartPosition.CenterParent;
                f.ClientSize = new Size(620, 560);
                f.MinimizeBox = false;

                DataGridView g = new DataGridView();
                g.SetBounds(10, 10, 600, 500);
                g.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                g.ReadOnly = true; g.AllowUserToAddRows = false; g.RowHeadersVisible = false;
                g.ColumnHeadersVisible = false; g.BackgroundColor = Color.White; g.BorderStyle = BorderStyle.None;
                g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                g.CellBorderStyle = DataGridViewCellBorderStyle.None;
                g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                g.DefaultCellStyle.SelectionBackColor = Color.White;
                g.DefaultCellStyle.SelectionForeColor = Color.Black;
                g.Columns.Add("L", "");
                g.Columns.Add("R", "");
                g.Columns[1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

                Font bold = new Font(g.Font, FontStyle.Bold);
                foreach (PrintLine ln in lines)
                {
                    if (ln.Kind == LineKind.Separator) continue;
                    int i = g.Rows.Add(ln.Left, ln.Right);
                    if (ln.Kind == LineKind.Header)
                    {
                        g.Rows[i].DefaultCellStyle.Font = bold;
                        g.Rows[i].DefaultCellStyle.BackColor = Color.FromArgb(220, 233, 250);
                        g.Rows[i].DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 233, 250);
                    }
                    else if (ln.Kind == LineKind.Bold)
                    {
                        g.Rows[i].DefaultCellStyle.Font = bold;
                    }
                    else if (ln.Kind == LineKind.Warning)
                    {
                        g.Rows[i].DefaultCellStyle.ForeColor = Color.Firebrick;
                        g.Rows[i].DefaultCellStyle.SelectionForeColor = Color.Firebrick;
                    }
                }

                Button print = new Button { Text = "Print", Left = 440, Top = 522, Width = 80, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
                Button close = new Button { Text = "Close", Left = 530, Top = 522, Width = 80, DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
                print.Click += (s, e) => Printer.PrintLines(title.ToUpper(), lines);
                f.Controls.AddRange(new Control[] { g, print, close });
                f.CancelButton = close;
                f.ShowDialog();
            }
        }
    }
}
