using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SupermarketManagementSystem.Forms
{
    public class UcReport : UserControl
    {
        private readonly ReportService _reportService;

        private readonly DateTimePicker _dtpFrom = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = DateTime.Today.AddDays(-29) };
        private readonly DateTimePicker _dtpTo = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = DateTime.Today };
        private readonly NumericUpDown _numTopN = new() { Minimum = 1, Maximum = 100, Value = 10, Width = 65 };
        private readonly NumericUpDown _numLowThreshold = new() { Minimum = 0, Maximum = 10000, Value = Product.DefaultLowStockThreshold, Width = 65 };
        private readonly Button _btnLoad = new()
        {
            Text = "Xem báo cáo",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        private readonly Label _lblKpiBills = new() { AutoSize = true, Text = "Hóa đơn: 0" };
        private readonly Label _lblKpiRevenue = new() { AutoSize = true, Text = "Tổng doanh thu: 0 đ", ForeColor = Color.FromArgb(21, 128, 61) };
        private readonly Label _lblKpiAvg = new() { AutoSize = true, Text = "TB / hóa đơn: 0 đ" };
        private readonly Label _lblKpiPoints = new() { AutoSize = true, Text = "Điểm đã dùng: 0" };
        private readonly Label _lblKpiLowStock = new() { AutoSize = true, Text = "SP sắp hết: 0", ForeColor = Color.FromArgb(185, 28, 28) };

        private readonly DataGridView _dgvRevenue = CreateReadOnlyGrid();
        private readonly DataGridView _dgvTopProducts = CreateReadOnlyGrid();
        private readonly DataGridView _dgvCategoryRevenue = CreateReadOnlyGrid();
        private readonly DataGridView _dgvLowStock = CreateReadOnlyGrid();

        public UcReport(ReportService reportService)
        {
            _reportService = reportService ?? throw new ArgumentNullException(nameof(reportService));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            BuildLayout();
            ConfigureGrids();
            _btnLoad.Click += (_, _) => LoadReports();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) => LoadReports();
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var filterGroup = new GroupBox { Text = "Bộ lọc báo cáo (chỉ Quản lý — BR14)", Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(10), Margin = new Padding(0, 0, 0, 8) };
            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            bar.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Padding = new Padding(0, 5, 2, 0) });
            bar.Controls.Add(_dtpFrom);
            bar.Controls.Add(new Label { Text = "Đến ngày:", AutoSize = true, Padding = new Padding(8, 5, 2, 0) });
            bar.Controls.Add(_dtpTo);
            bar.Controls.Add(new Label { Text = "Top SP:", AutoSize = true, Padding = new Padding(8, 5, 2, 0) });
            bar.Controls.Add(_numTopN);
            bar.Controls.Add(new Label { Text = "Ngưỡng sắp hết:", AutoSize = true, Padding = new Padding(8, 5, 2, 0) });
            bar.Controls.Add(_numLowThreshold);
            bar.Controls.Add(_btnLoad);
            filterGroup.Controls.Add(bar);

            var kpiBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Padding = new Padding(4, 2, 4, 8) };
            var kpiFont = new Font(Font.FontFamily, Font.Size + 1f, FontStyle.Bold);
            foreach (var lbl in new[] { _lblKpiBills, _lblKpiRevenue, _lblKpiAvg, _lblKpiPoints, _lblKpiLowStock })
            {
                lbl.Font = kpiFont;
                lbl.Margin = new Padding(0, 0, 22, 4);
                kpiBar.Controls.Add(lbl);
            }

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(WrapInTab("Doanh thu theo ngày", _dgvRevenue));
            tabs.TabPages.Add(WrapInTab("Top sản phẩm bán chạy", _dgvTopProducts));
            tabs.TabPages.Add(WrapInTab("Doanh thu theo danh mục", _dgvCategoryRevenue));
            tabs.TabPages.Add(WrapInTab("Cảnh báo tồn kho thấp", _dgvLowStock));

            root.Controls.Add(filterGroup, 0, 0);
            root.Controls.Add(kpiBar, 0, 1);
            root.Controls.Add(tabs, 0, 2);
            Controls.Add(root);
        }

        private static TabPage WrapInTab(string title, DataGridView grid)
        {
            var page = new TabPage(title) { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            page.Controls.Add(grid);
            return page;
        }

        private static DataGridView CreateReadOnlyGrid() => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = Color.White
        };

        private void ConfigureGrids()
        {
            _dgvRevenue.Columns.Add("ReportDate", "Ngày");
            _dgvRevenue.Columns.Add("TotalBills", "Số hóa đơn");
            _dgvRevenue.Columns.Add("TotalRevenue", "Doanh thu");
            _dgvRevenue.Columns.Add("TotalPointsUsed", "Điểm đã dùng");
            _dgvRevenue.Columns.Add("UniqueCustomers", "Khách thành viên");
            _dgvRevenue.Columns.Add("AverageBillValue", "TB / hóa đơn");
            foreach (string col in new[] { "TotalRevenue", "AverageBillValue" })
            {
                _dgvRevenue.Columns[col]!.DefaultCellStyle.Format = "N0";
                _dgvRevenue.Columns[col]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            _dgvTopProducts.Columns.Add("ProductId", "Mã SP");
            _dgvTopProducts.Columns.Add("ProductName", "Tên sản phẩm");
            _dgvTopProducts.Columns.Add("QuantitySold", "SL đã bán");
            _dgvTopProducts.Columns.Add("Revenue", "Doanh thu");
            _dgvTopProducts.Columns["Revenue"]!.DefaultCellStyle.Format = "N0";
            _dgvTopProducts.Columns["Revenue"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvCategoryRevenue.Columns.Add("CategoryId", "Mã DM");
            _dgvCategoryRevenue.Columns.Add("CategoryName", "Tên danh mục");
            _dgvCategoryRevenue.Columns.Add("Revenue", "Doanh thu");
            _dgvCategoryRevenue.Columns["Revenue"]!.DefaultCellStyle.Format = "N0";
            _dgvCategoryRevenue.Columns["Revenue"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvLowStock.Columns.Add("ProductId", "Mã SP");
            _dgvLowStock.Columns.Add("Barcode", "Barcode");
            _dgvLowStock.Columns.Add("Name", "Tên sản phẩm");
            _dgvLowStock.Columns.Add("StockQuantity", "Tồn kho");
            _dgvLowStock.Columns.Add("Unit", "ĐVT");
            _dgvLowStock.Columns.Add("SellingPrice", "Giá bán");
            _dgvLowStock.Columns["SellingPrice"]!.DefaultCellStyle.Format = "N0";
            _dgvLowStock.Columns["SellingPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void LoadReports()
        {
            try
            {
                DateTime start = _dtpFrom.Value.Date;
                DateTime end = _dtpTo.Value.Date;
                int topN = (int)_numTopN.Value;
                int threshold = (int)_numLowThreshold.Value;

                var daily = _reportService.GetRevenueByDateRange(start, end);
                var topProducts = _reportService.GetTopSellingProducts(start, end, topN);
                var byCategory = _reportService.GetRevenueByCategory(start, end);
                var lowStock = _reportService.GetLowStockProducts(threshold);

                _dgvRevenue.Rows.Clear();
                foreach (var r in daily)
                    _dgvRevenue.Rows.Add(r.ReportDate.ToString("dd/MM/yyyy"), r.TotalBills, r.TotalRevenue, r.TotalPointsUsed, r.UniqueCustomers, r.AverageBillValue);

                _dgvTopProducts.Rows.Clear();
                foreach (var p in topProducts)
                    _dgvTopProducts.Rows.Add(p.ProductId, p.ProductName, p.QuantitySold, p.Revenue);

                _dgvCategoryRevenue.Rows.Clear();
                foreach (var c in byCategory)
                    _dgvCategoryRevenue.Rows.Add(c.CategoryId, c.CategoryName, c.Revenue);

                _dgvLowStock.Rows.Clear();
                foreach (var p in lowStock)
                {
                    int idx = _dgvLowStock.Rows.Add(p.ProductId, p.Barcode, p.Name, p.StockQuantity, p.Unit, p.SellingPrice);
                    _dgvLowStock.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);
                }

                int totalBills = daily.Sum(x => x.TotalBills);
                decimal totalRevenue = daily.Sum(x => x.TotalRevenue);
                int totalPoints = daily.Sum(x => x.TotalPointsUsed);
                decimal avgBill = totalBills == 0 ? 0m : totalRevenue / totalBills;

                _lblKpiBills.Text = $"Hóa đơn: {totalBills:N0}";
                _lblKpiRevenue.Text = $"Tổng doanh thu: {totalRevenue:N0} đ";
                _lblKpiAvg.Text = $"TB / hóa đơn: {avgBill:N0} đ";
                _lblKpiPoints.Text = $"Điểm đã dùng: {totalPoints:N0}";
                _lblKpiLowStock.Text = $"SP sắp hết: {lowStock.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}