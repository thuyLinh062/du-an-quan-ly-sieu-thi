using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SupermarketManagementSystem.Forms
{
    public class UcInventory : UserControl
    {
        private readonly InventoryService _inventoryService;
        private readonly IProductRepository _productRepository;
        private readonly IStockAdjustmentRepository _stockAdjustmentRepository;
        private readonly IStockReceiptRepository _stockReceiptRepository;
        private readonly IEmployeeRepository _employeeRepository;

        private List<Product> _stockProducts = new();
        private List<StockAdjustment> _adjustments = new();
        private Dictionary<string, string> _productNames = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _employeeNames = new(StringComparer.OrdinalIgnoreCase);
        private Product? _selectedProduct;
        private bool _isRenderingStock;

        private sealed record ReasonOption(AdjustmentReason Reason, string Label)
        {
            public override string ToString() => Label;
        }

        // Tab 1: Tồn kho & Điều chỉnh
        private readonly TextBox _txtSearch = new() { Width = 220, PlaceholderText = "Tìm mã hoặc tên SP..." };
        private readonly CheckBox _chkOnlyLowStock = new() { Text = "Chỉ hiện sắp hết (≤ ngưỡng)", AutoSize = true };
        private readonly NumericUpDown _numThreshold = new() { Minimum = 0, Maximum = 10000, Value = Product.DefaultLowStockThreshold, Width = 70 };
        private readonly Button _btnRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvStock = CreateReadOnlyGrid();

        private readonly TextBox _txtAdjustId = new() { Dock = DockStyle.Fill };
        private readonly Label _lblSelectedProd = new() { AutoSize = true, Text = "(Chưa chọn sản phẩm ở bảng trái)", ForeColor = Color.FromArgb(30, 64, 175) };
        private readonly ComboBox _cmbReason = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _numQtyChange = new() { Minimum = -100000, Maximum = 100000, Value = -1, Dock = DockStyle.Fill };
        private readonly Label _lblAfterStock = new() { AutoSize = true, Text = "-" };
        private readonly TextBox _txtNote = new() { Dock = DockStyle.Fill, Multiline = true, Height = 70, ScrollBars = ScrollBars.Vertical };
        private readonly Label _lblReasonHint = new() { AutoSize = true, ForeColor = Color.DimGray };
        private readonly Button _btnSubmitAdjust = new()
        {
            Text = "XÁC NHẬN ĐIỀU CHỈNH",
            Dock = DockStyle.Fill,
            MinimumSize = new Size(0, 38),
            BackColor = Color.FromArgb(217, 119, 6),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        // Tab 2: Lịch sử điều chỉnh
        private readonly TextBox _txtHistSearch = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã phiếu, sản phẩm, nhân viên, ghi chú..." };
        private readonly Button _btnHistRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvHistory = CreateReadOnlyGrid();

        // Tab 3: Theo dõi hạn sử dụng
        private readonly Label _lblExpiryInfo = new() { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(0, 0, 0, 6) };
        private readonly DataGridView _dgvExpiry = CreateReadOnlyGrid();

        public UcInventory(
            InventoryService inventoryService,
            IProductRepository productRepository,
            IStockAdjustmentRepository stockAdjustmentRepository,
            IStockReceiptRepository stockReceiptRepository,
            IEmployeeRepository employeeRepository)
        {
            _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _stockAdjustmentRepository = stockAdjustmentRepository ?? throw new ArgumentNullException(nameof(stockAdjustmentRepository));
            _stockReceiptRepository = stockReceiptRepository ?? throw new ArgumentNullException(nameof(stockReceiptRepository));
            _employeeRepository = employeeRepository ?? throw new ArgumentNullException(nameof(employeeRepository));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            _cmbReason.Items.AddRange(new object[]
            {
                new ReasonOption(AdjustmentReason.Damaged, "Damaged - Hư hỏng (chỉ giảm < 0)"),
                new ReasonOption(AdjustmentReason.Expired, "Expired - Hết hạn (chỉ giảm < 0)"),
                new ReasonOption(AdjustmentReason.Lost, "Lost - Thất thoát / mất mát (chỉ giảm < 0)"),
                new ReasonOption(AdjustmentReason.Correction, "Correction - Kiểm kê / sửa sai (+ / -)")
            });
            _cmbReason.SelectedIndex = 3;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildStockTab());
            tabs.TabPages.Add(BuildHistoryTab());
            tabs.TabPages.Add(BuildExpiryTab());
            Controls.Add(tabs);

            ConfigureGrids();
            BindEvents();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) =>
            {
                ReloadAll();
                ResetAdjustmentId();
            };
        }

        private TabPage BuildStockTab()
        {
            var page = new TabPage("Tồn kho & Điều chỉnh") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            var leftGroup = new GroupBox { Text = "Danh sách tồn kho hiện tại", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var filterBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 8) };
            filterBar.Controls.Add(_txtSearch);
            filterBar.Controls.Add(_chkOnlyLowStock);
            filterBar.Controls.Add(new Label { Text = "Ngưỡng:", AutoSize = true, Padding = new Padding(6, 5, 2, 0) });
            filterBar.Controls.Add(_numThreshold);
            filterBar.Controls.Add(_btnRefresh);

            leftLayout.Controls.Add(filterBar, 0, 0);
            leftLayout.Controls.Add(_dgvStock, 0, 1);
            leftGroup.Controls.Add(leftLayout);

            var rightGroup = new GroupBox { Text = "Lập phiếu điều chỉnh / kiểm kê", Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10), Margin = new Padding(8, 0, 0, 0) };
            var form = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 8, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            _lblSelectedProd.Font = new Font(Font, FontStyle.Bold);
            _lblAfterStock.Font = new Font(Font, FontStyle.Bold);
            _btnSubmitAdjust.Font = new Font(Font, FontStyle.Bold);

            form.Controls.Add(MakeLabel("Mã phiếu:"), 0, 0); form.Controls.Add(_txtAdjustId, 1, 0);
            form.Controls.Add(MakeLabel("Sản phẩm:"), 0, 1); form.Controls.Add(_lblSelectedProd, 1, 1);
            form.Controls.Add(MakeLabel("Lý do:"), 0, 2); form.Controls.Add(_cmbReason, 1, 2);
            form.Controls.Add(MakeLabel("Thay đổi SL:"), 0, 3); form.Controls.Add(_numQtyChange, 1, 3);
            form.Controls.Add(MakeLabel("Tồn dự kiến:"), 0, 4); form.Controls.Add(_lblAfterStock, 1, 4);
            form.Controls.Add(MakeLabel("Ghi chú (*):"), 0, 5); form.Controls.Add(_txtNote, 1, 5);

            form.SetColumnSpan(_lblReasonHint, 2);
            _lblReasonHint.Text = "Bắt buộc nhập ghi chú và SL khác 0. Lý do Hư hỏng/Hết hạn/Thất thoát phải nhập số âm.";
            _lblReasonHint.Margin = new Padding(0, 4, 0, 8);
            form.Controls.Add(_lblReasonHint, 0, 6);

            form.SetColumnSpan(_btnSubmitAdjust, 2);
            form.Controls.Add(_btnSubmitAdjust, 0, 7);

            rightGroup.Controls.Add(form);
            root.Controls.Add(leftGroup, 0, 0);
            root.Controls.Add(rightGroup, 1, 0);
            page.Controls.Add(root);
            return page;
        }

        private TabPage BuildHistoryTab()
        {
            var page = new TabPage("Lịch sử điều chỉnh") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var bar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.Controls.Add(_txtHistSearch, 0, 0);
            bar.Controls.Add(_btnHistRefresh, 1, 0);

            layout.Controls.Add(bar, 0, 0);
            layout.Controls.Add(_dgvHistory, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        private TabPage BuildExpiryTab()
        {
            var page = new TabPage("Theo dõi hạn sử dụng") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            layout.Controls.Add(_lblExpiryInfo, 0, 0);
            layout.Controls.Add(_dgvExpiry, 0, 1);
            page.Controls.Add(layout);
            return page;
        }

        private static Label MakeLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 5, 8, 5)
        };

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
            _dgvStock.Columns.Add("ProductId", "Mã SP");
            _dgvStock.Columns.Add("Name", "Tên sản phẩm");
            _dgvStock.Columns.Add("StockQuantity", "Tồn hiện tại");
            _dgvStock.Columns.Add("Unit", "ĐVT");
            _dgvStock.Columns.Add("Status", "Trạng thái");
            _dgvStock.Columns["StockQuantity"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvHistory.Columns.Add("AdjustmentId", "Mã phiếu");
            _dgvHistory.Columns.Add("AdjustedAt", "Ngày điều chỉnh");
            _dgvHistory.Columns.Add("Product", "Sản phẩm");
            _dgvHistory.Columns.Add("Employee", "Nhân viên");
            _dgvHistory.Columns.Add("Reason", "Lý do");
            _dgvHistory.Columns.Add("QuantityChange", "Thay đổi");
            _dgvHistory.Columns.Add("Note", "Ghi chú");
            _dgvHistory.Columns["QuantityChange"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvExpiry.Columns.Add("ReceiptId", "Mã phiếu nhập");
            _dgvExpiry.Columns.Add("ImportDate", "Ngày nhập");
            _dgvExpiry.Columns.Add("Product", "Sản phẩm");
            _dgvExpiry.Columns.Add("Quantity", "SL nhập");
            _dgvExpiry.Columns.Add("ExpiryDate", "Hạn sử dụng");
            _dgvExpiry.Columns.Add("DaysLeft", "Còn lại (ngày)");
            _dgvExpiry.Columns.Add("Status", "Tình trạng");
        }

        private void BindEvents()
        {
            _txtSearch.TextChanged += (_, _) => RenderStock();
            _chkOnlyLowStock.CheckedChanged += (_, _) => ReloadStockOnly();
            _numThreshold.ValueChanged += (_, _) => ReloadStockOnly();
            _btnRefresh.Click += (_, _) => ReloadAll(_selectedProduct?.ProductId);
            _dgvStock.SelectionChanged += (_, _) => { if (!_isRenderingStock) SyncSelectedProduct(); };

            _numQtyChange.ValueChanged += (_, _) => UpdateAfterStockLabel();
            _btnSubmitAdjust.Click += (_, _) => SubmitAdjustment();

            _txtHistSearch.TextChanged += (_, _) => RenderHistory();
            _btnHistRefresh.Click += (_, _) => ReloadAll(_selectedProduct?.ProductId);
        }

        private void ReloadAll(string? selectProdId = null)
        {
            try
            {
                _productNames = _productRepository.GetAll().ToDictionary(p => p.ProductId, p => p.Name, StringComparer.OrdinalIgnoreCase);
                _employeeNames = _employeeRepository.GetAll().ToDictionary(e => e.Id, e => e.FullName, StringComparer.OrdinalIgnoreCase);
                _adjustments = _stockAdjustmentRepository.GetAll();

                ReloadStockOnly(selectProdId);
                RenderHistory();
                RenderExpiry();
            }
            catch (Exception ex)
            {
                ShowError("Không tải được dữ liệu kiểm kê:\n" + ex.Message);
            }
        }

        private void ReloadStockOnly(string? selectProdId = null)
        {
            _stockProducts = _inventoryService.GetStockList(_chkOnlyLowStock.Checked, (int)_numThreshold.Value);
            RenderStock(selectProdId);
        }

        private void RenderStock(string? selectProdId = null)
        {
            string kw = _txtSearch.Text.Trim();
            int threshold = (int)_numThreshold.Value;
            var filtered = string.IsNullOrEmpty(kw)
                ? _stockProducts
                : _stockProducts.Where(p =>
                    p.ProductId.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || p.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();

            _isRenderingStock = true;
            try
            {
                _dgvStock.Rows.Clear();
                DataGridViewRow? targetRow = null;
                foreach (var p in filtered)
                {
                    string status = !p.IsActive ? "Ngừng bán" : (p.IsLowStock(threshold) ? "Sắp hết" : "Bình thường");
                    int idx = _dgvStock.Rows.Add(p.ProductId, p.Name, p.StockQuantity, p.Unit, status);
                    var row = _dgvStock.Rows[idx];
                    row.Tag = p;

                    if (!p.IsActive) row.DefaultCellStyle.ForeColor = Color.Gray;
                    else if (p.IsLowStock(threshold)) row.DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);

                    if (selectProdId != null && string.Equals(p.ProductId, selectProdId, StringComparison.OrdinalIgnoreCase))
                        targetRow = row;
                }

                if (targetRow != null)
                {
                    targetRow.Selected = true;
                    _dgvStock.CurrentCell = targetRow.Cells[0];
                }
            }
            finally
            {
                _isRenderingStock = false;
            }

            SyncSelectedProduct();
        }

        private void SyncSelectedProduct()
        {
            if (_dgvStock.CurrentRow?.Tag is not Product p)
            {
                _selectedProduct = null;
                _lblSelectedProd.Text = "(Chưa chọn sản phẩm ở bảng trái)";
                UpdateAfterStockLabel();
                return;
            }

            _selectedProduct = p;
            _lblSelectedProd.Text = $"{p.ProductId} - {p.Name} (Hiện tồn: {p.StockQuantity} {p.Unit})";
            UpdateAfterStockLabel();
        }

        private void UpdateAfterStockLabel()
        {
            if (_selectedProduct == null)
            {
                _lblAfterStock.Text = "-";
                return;
            }
            int next = _selectedProduct.StockQuantity + (int)_numQtyChange.Value;
            _lblAfterStock.Text = next < 0 ? $"{next} (Không hợp lệ — âm!)" : $"{next} {_selectedProduct.Unit}";
            _lblAfterStock.ForeColor = next < 0 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(21, 128, 61);
        }

        private void ResetAdjustmentId() => _txtAdjustId.Text = $"DC-{DateTime.Now:yyyyMMdd-HHmmss}";

        private void SubmitAdjustment()
        {
            if (_selectedProduct == null)
            {
                ShowError("Vui lòng chọn sản phẩm cần điều chỉnh ở bảng bên trái.");
                return;
            }
            if (_cmbReason.SelectedItem is not ReasonOption reasonOpt)
            {
                ShowError("Vui lòng chọn lý do điều chỉnh.");
                return;
            }

            try
            {
                var saved = _inventoryService.AdjustStock(
                    _txtAdjustId.Text.Trim(),
                    _selectedProduct.ProductId,
                    (int)_numQtyChange.Value,
                    reasonOpt.Reason,
                    _txtNote.Text.Trim());

                MessageBox.Show(
                    $"Đã lưu phiếu điều chỉnh '{saved.AdjustmentId}' ({(saved.QuantityChange > 0 ? "+" : "")}{saved.QuantityChange}).",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                _txtNote.Clear();
                ResetAdjustmentId();
                ReloadAll(_selectedProduct.ProductId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void RenderHistory()
        {
            string kw = _txtHistSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(kw)
                ? _adjustments
                : _adjustments.Where(a =>
                    a.AdjustmentId.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || ResolveProduct(a.ProductId).Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || ResolveEmployee(a.EmployeeId).Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || a.Note.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();

            _dgvHistory.Rows.Clear();
            foreach (var a in filtered)
            {
                _dgvHistory.Rows.Add(
                    a.AdjustmentId,
                    a.AdjustedAt.ToString("dd/MM/yyyy HH:mm"),
                    ResolveProduct(a.ProductId),
                    ResolveEmployee(a.EmployeeId),
                    a.Reason.ToString(),
                    a.QuantityChange > 0 ? $"+{a.QuantityChange}" : a.QuantityChange.ToString(),
                    a.Note);
            }
        }

        private void RenderExpiry()
        {
            _dgvExpiry.Rows.Clear();
            var rows = _stockReceiptRepository.GetAll()
                .SelectMany(r => r.Details
                    .Where(d => d.ExpiryDate.HasValue)
                    .Select(d => new { r.ReceiptId, r.ImportDate, d.ProductId, d.Quantity, Expiry = d.ExpiryDate!.Value }))
                .OrderBy(x => x.Expiry)
                .ToList();

            if (rows.Count == 0)
            {
                _lblExpiryInfo.Text = "Hiện chưa có lô nhập nào có ngày Hạn sử dụng trong CSDL (cần cập nhật ExpiryDate ở StockReceipt/StockReceiptItem/InventoryService nếu muốn ghi nhận).";
                return;
            }

            DateTime today = DateTime.Today;
            _lblExpiryInfo.Text = $"Tìm thấy {rows.Count} lô hàng có ghi hạn sử dụng (đánh dấu đỏ: hết hạn, cam: còn ≤ 30 ngày).";
            foreach (var x in rows)
            {
                int daysLeft = (x.Expiry.Date - today).Days;
                string status = daysLeft < 0 ? "Đã hết hạn" : (daysLeft <= 30 ? "Cận hạn" : "Còn hạn");
                int idx = _dgvExpiry.Rows.Add(
                    x.ReceiptId,
                    x.ImportDate.ToString("dd/MM/yyyy"),
                    ResolveProduct(x.ProductId),
                    x.Quantity,
                    x.Expiry.ToString("dd/MM/yyyy"),
                    daysLeft,
                    status);

                if (daysLeft < 0) _dgvExpiry.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
                else if (daysLeft <= 30) _dgvExpiry.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);
            }
        }

        private string ResolveProduct(string id) => _productNames.TryGetValue(id, out var n) ? n : id;
        private string ResolveEmployee(string id) => _employeeNames.TryGetValue(id, out var n) ? n : id;

        private static void ShowError(string message) =>
            MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}