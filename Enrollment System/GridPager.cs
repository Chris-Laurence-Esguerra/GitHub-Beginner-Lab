using System;
using System.Data;
using System.Windows.Forms;

namespace Enrollment_System
{
    public class GridPager
    {
        private readonly DataGridView grid;
        private readonly Control pageLabel;
        private DataView view;
        private int page;
        public int PageSize;

        public GridPager(Form form, DataGridView g, int pageSize)
        {
            grid = g;
            PageSize = pageSize;
            Ui.PrepareGrid(g);

            Ui.OnClick(form, "btnNextPage", (s, e) => { if ((page + 1) * PageSize < Count) { page++; Bind(); } });
            Ui.OnClick(form, "btnPrevPage", (s, e) => { if (page > 0) { page--; Bind(); } });

            pageLabel = Ui.Find(form, "lblPage") ?? Ui.Find(form, "lblPageNo") ?? Ui.Find(form, "lblPageNumber")
                     ?? Ui.Find(form, "btnPageNumber") ?? Ui.Find(form, "btnPage");
        }

        public int Count { get { return view == null ? 0 : view.Count; } }

        public void SetData(DataTable table)
        {
            string filter = view != null ? view.RowFilter : "";
            view = new DataView(table);
            try { view.RowFilter = filter; } catch { view.RowFilter = ""; }
            page = 0;
            Bind();
        }

        public void SetFilter(string filter)
        {
            if (view == null) return;
            try { view.RowFilter = filter ?? ""; }
            catch (Exception ex) { MessageBox.Show("Filter error: " + ex.Message); view.RowFilter = ""; }
            page = 0;
            Bind();
        }

        // Lahat ng rows na pasok sa filter (para sa Print / Export)
        public DataTable FilteredTable()
        {
            return view == null ? new DataTable() : view.ToTable();
        }

        public DataRow RowAt(int gridRowIndex)
        {
            DataTable t = grid.DataSource as DataTable;
            if (t == null || gridRowIndex < 0 || gridRowIndex >= t.Rows.Count) return null;
            return t.Rows[gridRowIndex];
        }

        public DataRow CurrentRow()
        {
            return grid.CurrentRow == null ? null : RowAt(grid.CurrentRow.Index);
        }

        private void Bind()
        {
            if (view == null) return;
            int pages = Math.Max(1, (int)Math.Ceiling(view.Count / (double)PageSize));
            if (page >= pages) page = pages - 1;

            DataTable pageTable = view.Table.Clone();
            int start = page * PageSize;
            int end = Math.Min(start + PageSize, view.Count);
            for (int i = start; i < end; i++) pageTable.ImportRow(view[i].Row);

            grid.DataSource = pageTable;
            Ui.FormatGrid(grid);
            if (pageLabel != null) pageLabel.Text = (page + 1).ToString();
        }
    }
}
