using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SupermarketManagementSystem.Forms
{
    public class UcImport : UserControl
    {
        private readonly InventoryService _inventoryService;
        private readonly IProductRepository _productRepository;
        private readonly IStockReceiptRepository _stockReceiptRepository;
        private readonly IEmployeeRepository _employeeRepository;

        private List<Product> _allProducts = new();
        private List<Supplier> _allSuppliers = new();
        private List<StockReceipt> _allReceipts = new();
        private Dictionary<string, string> _employeeNames = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _productNames = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _supplierNames = new(StringComparer.OrdinalIgnoreCase);

        private readonly List<DraftLine> _draftLines = new();
        private Supplier? _selectedSupplier;
        private bool _isRenderingReceipts;
        private bool _isRenderingSuppliers;

        private sealed class DraftLine
        {
            public string ProductId { get; init; } = string.Empty;
            public string ProductName { get; init; } = string.Empty;
            public int Quantity { get; init; }
            public decimal ImportUnitPrice { get; init; }
            public decimal LineTotal => Quantity * ImportUnitPrice;
        }

        private sealed record ComboOption(string Id, string Label)
        {
            public override string ToString() => Label;
        }

        // Tab 1: Lập phiếu nhập
        private readonly TextBox _txtReceiptId = new() { Dock = DockStyle.Fill };
        private readonly ComboBox _cmbReceiptSupplier = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly DateTimePicker _dtpImportDate = new() { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
        private readonly TextBox _txtReceiptNote = new() { Dock = DockStyle.Fill };

        private readonly ComboBox _cmbAddProduct = new() { Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _numAddQty = new() { Minimum = 1, Maximum = 100000, Value = 10, Width = 80 };
        private readonly NumericUpDown _numAddPrice = new() { Minimum = 0, Maximum = 1000000000m, DecimalPlaces = 0, ThousandsSeparator = true, Width = 120 };
        private readonly Button _btnAddLine = new() { Text = "Thêm vào phiếu", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly Button _btnRemoveLine = new() { Text = "Xóa dòng chọn", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly Button _btnClearLines = new() { Text = "Xóa hết", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvDraft = CreateReadOnlyGrid();
        private readonly Label _lblDraftTotal = new() { AutoSize = true, Text = "Tổng chi phí: 0 đ", ForeColor = Color.FromArgb(185, 28, 28) };
        private readonly Button _btnSaveReceipt = new()
        {
            Text = "LƯU PHIẾU NHẬP KHO",
            AutoSize = true,
            MinimumSize = new Size(200, 38),
            BackColor = Color.FromArgb(22, 163, 74),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        // Tab 2: Lịch sử phiếu nhập
        private readonly TextBox _txtReceiptSearch = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã phiếu, NCC, nhân viên, ghi chú..." };
        private readonly Button _btnReceiptRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvReceipts = CreateReadOnlyGrid();
        private readonly Label _lblReceiptDetailHeader = new() { AutoSize = true, Text = "Chọn một phiếu nhập để xem chi tiết.", Margin = new Padding(0, 0, 0, 6) };
        private readonly DataGridView _dgvReceiptItems = CreateReadOnlyGrid();

        // Tab 3: Nhà cung cấp
        private readonly TextBox _txtSupSearch = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã NCC, tên công ty, hotline..." };
        private readonly Button _btnSupRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvSuppliers = CreateReadOnlyGrid();
        private readonly TextBox _txtSupId = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtSupName = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtSupHotline = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtSupContact = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtSupAddress = new() { Dock = DockStyle.Fill };
        private readonly Button _btnSupNew = new() { Text = "Làm mới / Thêm mới", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        private readonly Button _btnSupAdd = new() { Text = "Thêm NCC", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(22, 163, 74), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        private readonly Button _btnSupUpdate = new() { Text = "Cập nhật NCC", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };

        public UcImport(
            InventoryService inventoryService,
            IProductRepository productRepository,
            IStockReceiptRepository stockReceiptRepository,
            IEmployeeRepository employeeRepository)
        {
            _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _stockReceiptRepository = stockReceiptRepository ?? throw new ArgumentNullException(nameof(stockReceiptRepository));
            _employeeRepository = employeeRepository ?? throw new ArgumentNullException(nameof(employeeRepository));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildCreateReceiptTab());
            tabs.TabPages.Add(BuildReceiptHistoryTab());
            tabs.TabPages.Add(BuildSuppliersTab());
            Controls.Add(tabs);

            ConfigureGrids();
            BindEvents();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) =>
            {
                ReloadAll();
                ResetReceiptForm();
                EnterSupplierAddMode();
            };
        }

        private TabPage BuildCreateReceiptTab()
        {
            var page = new TabPage("Lập phiếu nhập kho") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var headerGroup = new GroupBox { Text = "Thông tin phiếu nhập", Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(10), Margin = new Padding(0, 0, 0, 8) };
            var headerForm = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2, AutoSize = true };
            headerForm.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            headerForm.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            headerForm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            headerForm.Controls.Add(MakeLabel("Mã phiếu:"), 0, 0); headerForm.Controls.Add(_txtReceiptId, 1, 0);
            headerForm.Controls.Add(MakeLabel("Nhà cung cấp:"), 2, 0); headerForm.Controls.Add(_cmbReceiptSupplier, 3, 0);
            headerForm.Controls.Add(MakeLabel("Ngày nhập:"), 0, 1); headerForm.Controls.Add(_dtpImportDate, 1, 1);
            headerForm.Controls.Add(MakeLabel("Ghi chú:"), 2, 1); headerForm.Controls.Add(_txtReceiptNote, 3, 1);
            headerGroup.Controls.Add(headerForm);

            var addGroup = new GroupBox { Text = "Thêm mặt hàng vào phiếu nhập", Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(10), Margin = new Padding(0, 0, 0, 8) };
            var addBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            addBar.Controls.Add(new Label { Text = "Sản phẩm:", AutoSize = true, Padding = new Padding(0, 5, 2, 0) });
            addBar.Controls.Add(_cmbAddProduct);
            addBar.Controls.Add(new Label { Text = "SL:", AutoSize = true, Padding = new Padding(8, 5, 2, 0) });
            addBar.Controls.Add(_numAddQty);
            addBar.Controls.Add(new Label { Text = "Giá nhập (đ):", AutoSize = true, Padding = new Padding(8, 5, 2, 0) });
            addBar.Controls.Add(_numAddPrice);
            addBar.Controls.Add(_btnAddLine);
            addGroup.Controls.Add(addBar);

            var gridGroup = new GroupBox { Text = "Chi tiết mặt hàng nhập", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var gridLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            gridLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            gridLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var lineBtns = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            lineBtns.Controls.Add(_btnRemoveLine);
            lineBtns.Controls.Add(_btnClearLines);

            _lblDraftTotal.Font = new Font(Font.FontFamily, Font.Size + 2f, FontStyle.Bold);
            _lblDraftTotal.Anchor = AnchorStyles.Right;
            _lblDraftTotal.Padding = new Padding(0, 6, 12, 0);
            _btnSaveReceipt.Font = new Font(Font, FontStyle.Bold);

            footer.Controls.Add(lineBtns, 0, 0);
            footer.Controls.Add(_lblDraftTotal, 1, 0);
            footer.Controls.Add(_btnSaveReceipt, 2, 0);

            gridLayout.Controls.Add(_dgvDraft, 0, 0);
            gridLayout.Controls.Add(footer, 0, 1);
            gridGroup.Controls.Add(gridLayout);

            root.Controls.Add(headerGroup, 0, 0);
            root.Controls.Add(addGroup, 0, 1);
            root.Controls.Add(gridGroup, 0, 2);
            page.Controls.Add(root);
            return page;
        }

        private TabPage BuildReceiptHistoryTab()
        {
            var page = new TabPage("Lịch sử phiếu nhập") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

            var searchBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchBar.Controls.Add(_txtReceiptSearch, 0, 0);
            searchBar.Controls.Add(_btnReceiptRefresh, 1, 0);

            var topGroup = new GroupBox { Text = "Danh sách phiếu nhập kho", Dock = DockStyle.Fill, Padding = new Padding(10), Margin = new Padding(0, 0, 0, 8) };
            topGroup.Controls.Add(_dgvReceipts);

            var detailGroup = new GroupBox { Text = "Chi tiết phiếu nhập", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var detailLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            detailLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _lblReceiptDetailHeader.Font = new Font(Font, FontStyle.Bold);
            detailLayout.Controls.Add(_lblReceiptDetailHeader, 0, 0);
            detailLayout.Controls.Add(_dgvReceiptItems, 0, 1);
            detailGroup.Controls.Add(detailLayout);

            root.Controls.Add(searchBar, 0, 0);
            root.Controls.Add(topGroup, 0, 1);
            root.Controls.Add(detailGroup, 0, 2);
            page.Controls.Add(root);
            return page;
        }

        private TabPage BuildSuppliersTab()
        {
            var page = new TabPage("Nhà cung cấp") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            var leftGroup = new GroupBox { Text = "Danh sách nhà cung cấp", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var searchBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchBar.Controls.Add(_txtSupSearch, 0, 0);
            searchBar.Controls.Add(_btnSupRefresh, 1, 0);

            leftLayout.Controls.Add(searchBar, 0, 0);
            leftLayout.Controls.Add(_dgvSuppliers, 0, 1);
            leftGroup.Controls.Add(leftLayout);

            var rightGroup = new GroupBox { Text = "Thông tin nhà cung cấp", Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10), Margin = new Padding(8, 0, 0, 0) };
            var form = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 6, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            form.Controls.Add(MakeLabel("Mã NCC:"), 0, 0); form.Controls.Add(_txtSupId, 1, 0);
            form.Controls.Add(MakeLabel("Tên công ty:"), 0, 1); form.Controls.Add(_txtSupName, 1, 1);
            form.Controls.Add(MakeLabel("Hotline:"), 0, 2); form.Controls.Add(_txtSupHotline, 1, 2);
            form.Controls.Add(MakeLabel("Người liên hệ:"), 0, 3); form.Controls.Add(_txtSupContact, 1, 3);
            form.Controls.Add(MakeLabel("Địa chỉ:"), 0, 4); form.Controls.Add(_txtSupAddress, 1, 4);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 6, 0, 0) };
            actions.Controls.AddRange(new Control[] { _btnSupNew, _btnSupAdd, _btnSupUpdate });
            form.SetColumnSpan(actions, 2);
            form.Controls.Add(actions, 0, 5);
            rightGroup.Controls.Add(form);

            root.Controls.Add(leftGroup, 0, 0);
            root.Controls.Add(rightGroup, 1, 0);
            page.Controls.Add(root);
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
            _dgvDraft.Columns.Add("ProductId", "Mã SP");
            _dgvDraft.Columns.Add("ProductName", "Tên sản phẩm");
            _dgvDraft.Columns.Add("Quantity", "Số lượng");
            _dgvDraft.Columns.Add("ImportUnitPrice", "Đơn giá nhập");
            _dgvDraft.Columns.Add("LineTotal", "Thành tiền");
            _dgvDraft.Columns["ImportUnitPrice"]!.DefaultCellStyle.Format = "N0";
            _dgvDraft.Columns["ImportUnitPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _dgvDraft.Columns["LineTotal"]!.DefaultCellStyle.Format = "N0";
            _dgvDraft.Columns["LineTotal"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvReceipts.Columns.Add("ReceiptId", "Mã phiếu");
            _dgvReceipts.Columns.Add("ImportDate", "Ngày nhập");
            _dgvReceipts.Columns.Add("Supplier", "Nhà cung cấp");
            _dgvReceipts.Columns.Add("Employee", "Nhân viên");
            _dgvReceipts.Columns.Add("TotalCost", "Tổng tiền");
            _dgvReceipts.Columns.Add("Note", "Ghi chú");
            _dgvReceipts.Columns["TotalCost"]!.DefaultCellStyle.Format = "N0";
            _dgvReceipts.Columns["TotalCost"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvReceiptItems.Columns.Add("ProductId", "Mã SP");
            _dgvReceiptItems.Columns.Add("ProductName", "Tên sản phẩm");
            _dgvReceiptItems.Columns.Add("Quantity", "SL");
            _dgvReceiptItems.Columns.Add("ImportUnitPrice", "Đơn giá nhập");
            _dgvReceiptItems.Columns.Add("LineTotal", "Thành tiền");
            _dgvReceiptItems.Columns.Add("ExpiryDate", "Hạn sử dụng");
            _dgvReceiptItems.Columns["ImportUnitPrice"]!.DefaultCellStyle.Format = "N0";
            _dgvReceiptItems.Columns["ImportUnitPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _dgvReceiptItems.Columns["LineTotal"]!.DefaultCellStyle.Format = "N0";
            _dgvReceiptItems.Columns["LineTotal"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvSuppliers.Columns.Add("SupplierId", "Mã NCC");
            _dgvSuppliers.Columns.Add("CompanyName", "Tên công ty");
            _dgvSuppliers.Columns.Add("Hotline", "Hotline");
            _dgvSuppliers.Columns.Add("ContactPerson", "Liên hệ");
            _dgvSuppliers.Columns.Add("Address", "Địa chỉ");
        }

        private void BindEvents()
        {
            _cmbAddProduct.SelectedIndexChanged += (_, _) =>
            {
                if (_cmbAddProduct.SelectedItem is ComboOption opt)
                {
                    var prod = _allProducts.FirstOrDefault(p => p.ProductId == opt.Id);
                    if (prod != null)
                        _numAddPrice.Value = Math.Clamp(prod.ImportPrice, _numAddPrice.Minimum, _numAddPrice.Maximum);
                }
            };

            _btnAddLine.Click += (_, _) => AddDraftLine();
            _btnRemoveLine.Click += (_, _) => RemoveSelectedDraftLine();
            _btnClearLines.Click += (_, _) => { _draftLines.Clear(); RenderDraftLines(); };
            _btnSaveReceipt.Click += (_, _) => SaveStockReceipt();

            _txtReceiptSearch.TextChanged += (_, _) => RenderReceipts();
            _btnReceiptRefresh.Click += (_, _) => ReloadAll();
            _dgvReceipts.SelectionChanged += (_, _) => { if (!_isRenderingReceipts) RenderReceiptItems(); };

            _txtSupSearch.TextChanged += (_, _) => RenderSuppliers(_selectedSupplier?.SupplierId);
            _btnSupRefresh.Click += (_, _) => ReloadAll(_selectedSupplier?.SupplierId);
            _dgvSuppliers.SelectionChanged += (_, _) => { if (!_isRenderingSuppliers) SyncSupplierFromRow(); };
            _btnSupNew.Click += (_, _) => EnterSupplierAddMode();
            _btnSupAdd.Click += (_, _) => AddSupplier();
            _btnSupUpdate.Click += (_, _) => UpdateSupplier();
        }

        private void ReloadAll(string? selectSupId = null)
        {
            try
            {
                _allProducts = _productRepository.GetAll();
                _allSuppliers = _inventoryService.GetSuppliers();
                _allReceipts = _stockReceiptRepository.GetAll();

                _employeeNames = _employeeRepository.GetAll().ToDictionary(e => e.Id, e => e.FullName, StringComparer.OrdinalIgnoreCase);
                _productNames = _allProducts.ToDictionary(p => p.ProductId, p => p.Name, StringComparer.OrdinalIgnoreCase);
                _supplierNames = _allSuppliers.ToDictionary(s => s.SupplierId, s => s.CompanyName, StringComparer.OrdinalIgnoreCase);

                _cmbAddProduct.Items.Clear();
                foreach (var p in _allProducts)
                    _cmbAddProduct.Items.Add(new ComboOption(p.ProductId, $"{p.ProductId} - {p.Name} (Tồn: {p.StockQuantity})"));
                if (_cmbAddProduct.Items.Count > 0) _cmbAddProduct.SelectedIndex = 0;

                _cmbReceiptSupplier.Items.Clear();
                foreach (var s in _allSuppliers.Where(x => x.IsActive))
                    _cmbReceiptSupplier.Items.Add(new ComboOption(s.SupplierId, $"{s.SupplierId} - {s.CompanyName}"));
                if (_cmbReceiptSupplier.Items.Count > 0) _cmbReceiptSupplier.SelectedIndex = 0;

                RenderReceipts();
                RenderSuppliers(selectSupId);
            }
            catch (Exception ex)
            {
                ShowError("Không tải được dữ liệu nhập kho:\n" + ex.Message);
            }
        }

        private void ResetReceiptForm()
        {
            _txtReceiptId.Text = $"PN-{DateTime.Now:yyyyMMdd-HHmmss}";
            _dtpImportDate.Value = DateTime.Today;
            _txtReceiptNote.Clear();
            _draftLines.Clear();
            RenderDraftLines();
        }

        private void AddDraftLine()
        {
            if (_cmbAddProduct.SelectedItem is not ComboOption opt)
            {
                ShowError("Vui lòng chọn sản phẩm.");
                return;
            }
            if (_draftLines.Any(d => string.Equals(d.ProductId, opt.Id, StringComparison.OrdinalIgnoreCase)))
            {
                ShowError($"Sản phẩm '{opt.Id}' đã có trong phiếu nhập.");
                return;
            }

            var prod = _allProducts.FirstOrDefault(p => p.ProductId == opt.Id);
            if (prod == null) return;

            decimal price = _numAddPrice.Value;
            if (price > prod.SellingPrice)
            {
                var confirm = MessageBox.Show(
                    $"Cảnh báo (BR07): Giá nhập ({price:N0} đ) đang cao hơn giá bán hiện tại ({prod.SellingPrice:N0} đ) của '{prod.Name}'.\nBạn vẫn muốn thêm vào phiếu nhập?",
                    "Cảnh báo giá nhập",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (confirm != DialogResult.Yes) return;
            }

            _draftLines.Add(new DraftLine
            {
                ProductId = prod.ProductId,
                ProductName = prod.Name,
                Quantity = (int)_numAddQty.Value,
                ImportUnitPrice = price
            });
            RenderDraftLines();
        }

        private void RemoveSelectedDraftLine()
        {
            if (_dgvDraft.CurrentRow?.Tag is not DraftLine line) return;
            _draftLines.Remove(line);
            RenderDraftLines();
        }

        private void RenderDraftLines()
        {
            _dgvDraft.Rows.Clear();
            foreach (var d in _draftLines)
            {
                int idx = _dgvDraft.Rows.Add(d.ProductId, d.ProductName, d.Quantity, d.ImportUnitPrice, d.LineTotal);
                _dgvDraft.Rows[idx].Tag = d;
            }
            _lblDraftTotal.Text = $"Tổng chi phí: {_draftLines.Sum(x => x.LineTotal):N0} đ";
        }

        private void SaveStockReceipt()
        {
            if (_cmbReceiptSupplier.SelectedItem is not ComboOption supOpt)
            {
                ShowError("Vui lòng chọn nhà cung cấp.");
                return;
            }
            if (_draftLines.Count == 0)
            {
                ShowError("Phiếu nhập kho chưa có mặt hàng nào.");
                return;
            }

            try
            {
                var inputs = _draftLines.Select(d => new StockReceiptItemInput(d.ProductId, d.Quantity, d.ImportUnitPrice)).ToList();
                var saved = _inventoryService.CreateStockReceipt(
                    _txtReceiptId.Text.Trim(),
                    supOpt.Id,
                    inputs,
                    _txtReceiptNote.Text.Trim(),
                    _dtpImportDate.Value.Date);

                MessageBox.Show(
                    $"Đã lưu phiếu nhập '{saved.ReceiptId}' thành công!\nTổng chi phí: {saved.TotalCost:N0} đ",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                ReloadAll();
                ResetReceiptForm();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void RenderReceipts()
        {
            string kw = _txtReceiptSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(kw)
                ? _allReceipts
                : _allReceipts.Where(r =>
                    r.ReceiptId.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || ResolveSupplier(r.SupplierId).Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || ResolveEmployee(r.EmployeeId).Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || r.Note.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();

            _isRenderingReceipts = true;
            try
            {
                _dgvReceipts.Rows.Clear();
                foreach (var r in filtered)
                {
                    int idx = _dgvReceipts.Rows.Add(
                        r.ReceiptId,
                        r.ImportDate.ToString("dd/MM/yyyy HH:mm"),
                        ResolveSupplier(r.SupplierId),
                        ResolveEmployee(r.EmployeeId),
                        r.TotalCost,
                        r.Note);
                    _dgvReceipts.Rows[idx].Tag = r;
                }
            }
            finally
            {
                _isRenderingReceipts = false;
            }

            RenderReceiptItems();
        }

        private void RenderReceiptItems()
        {
            _dgvReceiptItems.Rows.Clear();
            if (_dgvReceipts.CurrentRow?.Tag is not StockReceipt r)
            {
                _lblReceiptDetailHeader.Text = "Chọn một phiếu nhập để xem chi tiết.";
                return;
            }

            _lblReceiptDetailHeader.Text =
                $"Phiếu {r.ReceiptId} | NCC: {ResolveSupplier(r.SupplierId)} | NV: {ResolveEmployee(r.EmployeeId)} | Tổng: {r.TotalCost:N0} đ";

            foreach (var item in r.Details)
            {
                _dgvReceiptItems.Rows.Add(
                    item.ProductId,
                    ResolveProduct(item.ProductId),
                    item.Quantity,
                    item.ImportUnitPrice,
                    item.LineTotal,
                    item.ExpiryDate.HasValue ? item.ExpiryDate.Value.ToString("dd/MM/yyyy") : "(Chưa ghi)");
            }
        }

        private void RenderSuppliers(string? selectSupId = null)
        {
            string kw = _txtSupSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(kw)
                ? _allSuppliers
                : _allSuppliers.Where(s =>
                    s.SupplierId.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || s.CompanyName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || s.Hotline.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();

            _isRenderingSuppliers = true;
            try
            {
                _dgvSuppliers.Rows.Clear();
                DataGridViewRow? targetRow = null;
                foreach (var s in filtered)
                {
                    int idx = _dgvSuppliers.Rows.Add(s.SupplierId, s.CompanyName, s.Hotline, s.ContactPerson, s.Address);
                    var row = _dgvSuppliers.Rows[idx];
                    row.Tag = s;
                    if (selectSupId != null && string.Equals(s.SupplierId, selectSupId, StringComparison.OrdinalIgnoreCase))
                        targetRow = row;
                }
                if (targetRow != null)
                {
                    targetRow.Selected = true;
                    _dgvSuppliers.CurrentCell = targetRow.Cells[0];
                }
                else
                {
                    _dgvSuppliers.ClearSelection();
                }
            }
            finally
            {
                _isRenderingSuppliers = false;
            }

            if (selectSupId != null && _dgvSuppliers.CurrentRow?.Tag is Supplier)
                SyncSupplierFromRow();
        }

        private void SyncSupplierFromRow()
        {
            if (_dgvSuppliers.CurrentRow?.Tag is not Supplier s) return;
            _selectedSupplier = s;
            _txtSupId.Text = s.SupplierId;
            _txtSupId.ReadOnly = true;
            _txtSupName.Text = s.CompanyName;
            _txtSupHotline.Text = s.Hotline;
            _txtSupContact.Text = s.ContactPerson;
            _txtSupAddress.Text = s.Address;
            _btnSupAdd.Enabled = false;
            _btnSupUpdate.Enabled = true;
        }

        private void EnterSupplierAddMode()
        {
            _selectedSupplier = null;
            _isRenderingSuppliers = true;
            _dgvSuppliers.ClearSelection();
            _isRenderingSuppliers = false;

            int max = 0;
            foreach (var s in _allSuppliers)
            {
                if (s.SupplierId.Length > 3
                    && s.SupplierId.StartsWith("NCC", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(s.SupplierId.Substring(3), out int num)
                    && num > max)
                {
                    max = num;
                }
            }

            _txtSupId.ReadOnly = false;
            _txtSupId.Text = $"NCC{max + 1:D2}";
            _txtSupName.Clear();
            _txtSupHotline.Clear();
            _txtSupContact.Clear();
            _txtSupAddress.Clear();
            _btnSupAdd.Enabled = true;
            _btnSupUpdate.Enabled = false;
        }

        private void AddSupplier()
        {
            try
            {
                string id = _txtSupId.Text.Trim();
                _inventoryService.AddSupplier(id, _txtSupName.Text, _txtSupHotline.Text, _txtSupContact.Text, _txtSupAddress.Text);
                MessageBox.Show($"Đã thêm nhà cung cấp '{id}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ReloadAll(id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void UpdateSupplier()
        {
            if (_selectedSupplier == null) return;
            try
            {
                _inventoryService.UpdateSupplier(_selectedSupplier.SupplierId, _txtSupName.Text, _txtSupHotline.Text, _txtSupContact.Text, _txtSupAddress.Text);
                MessageBox.Show($"Đã cập nhật nhà cung cấp '{_selectedSupplier.SupplierId}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ReloadAll(_selectedSupplier.SupplierId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private string ResolveSupplier(string id) => _supplierNames.TryGetValue(id, out var n) ? n : id;
        private string ResolveEmployee(string id) => _employeeNames.TryGetValue(id, out var n) ? n : id;
        private string ResolveProduct(string id) => _productNames.TryGetValue(id, out var n) ? n : id;

        private static void ShowError(string message) =>
            MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}