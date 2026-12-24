using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SupermarketManagementSystem.Forms
{
    public class UcProduct : UserControl
    {
        private readonly ISessionContext _session;
        private readonly ProductService _productService;
        private readonly ISupplierRepository _supplierRepository;

        private List<Product> _allProducts = new();
        private List<Category> _allCategories = new();
        private List<Supplier> _allSuppliers = new();
        private Product? _selectedProduct;
        private Category? _selectedCategory;
        private bool _isRenderingProducts;
        private bool _isRenderingCategories;

        // Tab Sản phẩm
        private readonly TextBox _txtProdSearch = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã SP, barcode hoặc tên sản phẩm..." };
        private readonly ComboBox _cmbFilterCategory = new() { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cmbFilterActive = new() { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button _btnProdRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvProducts = CreateReadOnlyGrid();
        private readonly Label _lblProdCount = new() { AutoSize = true, ForeColor = Color.FromArgb(30, 64, 175) };

        private readonly Label _lblProdRoleNote = new() { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(0, 0, 0, 6) };
        private readonly TextBox _txtProdId = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtBarcode = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtProdName = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtUnit = new() { Dock = DockStyle.Fill };
        private readonly NumericUpDown _numImportPrice = new() { Minimum = 0, Maximum = 1000000000m, DecimalPlaces = 0, ThousandsSeparator = true, Dock = DockStyle.Fill };
        private readonly NumericUpDown _numSellingPrice = new() { Minimum = 0, Maximum = 1000000000m, DecimalPlaces = 0, ThousandsSeparator = true, Dock = DockStyle.Fill };
        private readonly NumericUpDown _numInitStock = new() { Minimum = 0, Maximum = 1000000, DecimalPlaces = 0, ThousandsSeparator = true, Dock = DockStyle.Fill };
        private readonly ComboBox _cmbProdCategory = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _cmbProdSupplier = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label _lblProdStatus = new() { AutoSize = true, Text = "Đang bán" };

        private readonly Button _btnProdNew = new() { Text = "Làm mới / Thêm mới", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        private readonly Button _btnProdAdd = new() { Text = "Thêm sản phẩm", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(22, 163, 74), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        private readonly Button _btnProdUpdate = new() { Text = "Cập nhật", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };
        private readonly Button _btnProdEnable = new() { Text = "Bật bán", AutoSize = true, Padding = new Padding(8, 4, 8, 4), Enabled = false };
        private readonly Button _btnProdDisable = new() { Text = "Ngừng bán", AutoSize = true, Padding = new Padding(8, 4, 8, 4), Enabled = false };

        // Tab Danh mục
        private readonly TextBox _txtCatSearch = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm mã hoặc tên danh mục..." };
        private readonly Button _btnCatRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvCategories = CreateReadOnlyGrid();
        private readonly Label _lblCatCount = new() { AutoSize = true, ForeColor = Color.FromArgb(30, 64, 175) };

        private readonly TextBox _txtCatId = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtCatName = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtCatDesc = new() { Dock = DockStyle.Fill, Multiline = true, Height = 64, ScrollBars = ScrollBars.Vertical };
        private readonly CheckBox _chkCatActive = new() { Text = "Đang sử dụng", AutoSize = true, Checked = true };

        private readonly Button _btnCatNew = new() { Text = "Làm mới / Thêm mới", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        private readonly Button _btnCatAdd = new() { Text = "Thêm danh mục", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(22, 163, 74), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        private readonly Button _btnCatUpdate = new() { Text = "Cập nhật", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };
        private readonly Button _btnCatActivate = new() { Text = "Kích hoạt", AutoSize = true, Padding = new Padding(8, 4, 8, 4), Enabled = false };
        private readonly Button _btnCatDeactivate = new() { Text = "Ngừng dùng", AutoSize = true, Padding = new Padding(8, 4, 8, 4), Enabled = false };

        private sealed record ComboOption(string? Id, string Label)
        {
            public override string ToString() => Label;
        }

        public UcProduct(
            ISessionContext session,
            ProductService productService,
            ISupplierRepository supplierRepository)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _productService = productService ?? throw new ArgumentNullException(nameof(productService));
            _supplierRepository = supplierRepository ?? throw new ArgumentNullException(nameof(supplierRepository));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            _cmbFilterActive.Items.AddRange(new object[] { "Tất cả", "Đang bán", "Ngừng bán" });
            _cmbFilterActive.SelectedIndex = 0;

            var tabs = new TabControl { Dock = DockStyle.Fill };
            tabs.TabPages.Add(BuildProductsTab());
            tabs.TabPages.Add(BuildCategoriesTab());
            Controls.Add(tabs);

            ConfigureGrids();
            BindEvents();
            ApplyRolePermissions();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) =>
            {
                ReloadAllData();
                EnterProductAddMode();
                EnterCategoryAddMode();
            };
        }

        private TabPage BuildProductsTab()
        {
            var page = new TabPage("Sản phẩm") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));

            // Trái
            var leftGroup = new GroupBox { Text = "Danh sách sản phẩm", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var filterBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filterBar.Controls.Add(_txtProdSearch, 0, 0);
            filterBar.Controls.Add(_cmbFilterCategory, 1, 0);
            filterBar.Controls.Add(_cmbFilterActive, 2, 0);
            filterBar.Controls.Add(_btnProdRefresh, 3, 0);

            _lblProdCount.Font = new Font(Font, FontStyle.Bold);
            _lblProdCount.Margin = new Padding(0, 6, 0, 0);

            leftLayout.Controls.Add(filterBar, 0, 0);
            leftLayout.Controls.Add(_dgvProducts, 0, 1);
            leftLayout.Controls.Add(_lblProdCount, 0, 2);
            leftGroup.Controls.Add(leftLayout);

            // Phải
            var scrollHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8, 0, 0, 0) };
            var rightGroup = new GroupBox { Text = "Thông tin sản phẩm", Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10) };
            var form = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 12, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            form.SetColumnSpan(_lblProdRoleNote, 2);
            form.Controls.Add(_lblProdRoleNote, 0, 0);
            form.Controls.Add(MakeLabel("Mã SP:"), 0, 1); form.Controls.Add(_txtProdId, 1, 1);
            form.Controls.Add(MakeLabel("Barcode:"), 0, 2); form.Controls.Add(_txtBarcode, 1, 2);
            form.Controls.Add(MakeLabel("Tên SP:"), 0, 3); form.Controls.Add(_txtProdName, 1, 3);
            form.Controls.Add(MakeLabel("Đơn vị tính:"), 0, 4); form.Controls.Add(_txtUnit, 1, 4);
            form.Controls.Add(MakeLabel("Giá nhập (đ):"), 0, 5); form.Controls.Add(_numImportPrice, 1, 5);
            form.Controls.Add(MakeLabel("Giá bán (đ):"), 0, 6); form.Controls.Add(_numSellingPrice, 1, 6);
            form.Controls.Add(MakeLabel("Tồn đầu kỳ:"), 0, 7); form.Controls.Add(_numInitStock, 1, 7);
            form.Controls.Add(MakeLabel("Danh mục:"), 0, 8); form.Controls.Add(_cmbProdCategory, 1, 8);
            form.Controls.Add(MakeLabel("Nhà cung cấp:"), 0, 9); form.Controls.Add(_cmbProdSupplier, 1, 9);
            _lblProdStatus.Font = new Font(Font, FontStyle.Bold);
            form.Controls.Add(MakeLabel("Trạng thái:"), 0, 10); form.Controls.Add(_lblProdStatus, 1, 10);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 6, 0, 0) };
            actions.Controls.AddRange(new Control[] { _btnProdNew, _btnProdAdd, _btnProdUpdate, _btnProdEnable, _btnProdDisable });
            form.SetColumnSpan(actions, 2);
            form.Controls.Add(actions, 0, 11);

            rightGroup.Controls.Add(form);
            scrollHost.Controls.Add(rightGroup);

            root.Controls.Add(leftGroup, 0, 0);
            root.Controls.Add(scrollHost, 1, 0);
            page.Controls.Add(root);
            return page;
        }

        private TabPage BuildCategoriesTab()
        {
            var page = new TabPage("Danh mục") { Padding = new Padding(8), BackColor = Color.WhiteSmoke };
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));

            var leftGroup = new GroupBox { Text = "Danh sách danh mục", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var searchBar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true, Margin = new Padding(0, 0, 0, 8) };
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchBar.Controls.Add(_txtCatSearch, 0, 0);
            searchBar.Controls.Add(_btnCatRefresh, 1, 0);

            _lblCatCount.Font = new Font(Font, FontStyle.Bold);
            _lblCatCount.Margin = new Padding(0, 6, 0, 0);

            leftLayout.Controls.Add(searchBar, 0, 0);
            leftLayout.Controls.Add(_dgvCategories, 0, 1);
            leftLayout.Controls.Add(_lblCatCount, 0, 2);
            leftGroup.Controls.Add(leftLayout);

            var rightGroup = new GroupBox { Text = "Thông tin danh mục", Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10), Margin = new Padding(8, 0, 0, 0) };
            var form = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 5, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            form.Controls.Add(MakeLabel("Mã DM:"), 0, 0); form.Controls.Add(_txtCatId, 1, 0);
            form.Controls.Add(MakeLabel("Tên DM:"), 0, 1); form.Controls.Add(_txtCatName, 1, 1);
            form.Controls.Add(MakeLabel("Mô tả:"), 0, 2); form.Controls.Add(_txtCatDesc, 1, 2);
            form.SetColumnSpan(_chkCatActive, 2);
            form.Controls.Add(_chkCatActive, 0, 3);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 6, 0, 0) };
            actions.Controls.AddRange(new Control[] { _btnCatNew, _btnCatAdd, _btnCatUpdate, _btnCatActivate, _btnCatDeactivate });
            form.SetColumnSpan(actions, 2);
            form.Controls.Add(actions, 0, 4);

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
            _dgvProducts.Columns.Add("ProductId", "Mã SP");
            _dgvProducts.Columns.Add("Barcode", "Barcode");
            _dgvProducts.Columns.Add("Name", "Tên sản phẩm");
            _dgvProducts.Columns.Add("Category", "Danh mục");
            _dgvProducts.Columns.Add("ImportPrice", "Giá nhập");
            _dgvProducts.Columns.Add("SellingPrice", "Giá bán");
            _dgvProducts.Columns.Add("Stock", "Tồn");
            _dgvProducts.Columns.Add("Unit", "ĐVT");
            _dgvProducts.Columns.Add("Status", "Trạng thái");

            _dgvProducts.Columns["ProductId"]!.FillWeight = 55;
            _dgvProducts.Columns["Barcode"]!.FillWeight = 90;
            _dgvProducts.Columns["Name"]!.FillWeight = 155;
            _dgvProducts.Columns["Category"]!.FillWeight = 95;
            _dgvProducts.Columns["ImportPrice"]!.FillWeight = 75;
            _dgvProducts.Columns["SellingPrice"]!.FillWeight = 75;
            _dgvProducts.Columns["Stock"]!.FillWeight = 45;
            _dgvProducts.Columns["Unit"]!.FillWeight = 45;
            _dgvProducts.Columns["Status"]!.FillWeight = 80;

            foreach (string col in new[] { "ImportPrice", "SellingPrice" })
            {
                _dgvProducts.Columns[col]!.DefaultCellStyle.Format = "N0";
                _dgvProducts.Columns[col]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            _dgvProducts.Columns["Stock"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            _dgvCategories.Columns.Add("CategoryId", "Mã DM");
            _dgvCategories.Columns.Add("Name", "Tên danh mục");
            _dgvCategories.Columns.Add("Description", "Mô tả");
            _dgvCategories.Columns.Add("Status", "Trạng thái");
            _dgvCategories.Columns["CategoryId"]!.FillWeight = 65;
            _dgvCategories.Columns["Name"]!.FillWeight = 140;
            _dgvCategories.Columns["Description"]!.FillWeight = 190;
            _dgvCategories.Columns["Status"]!.FillWeight = 85;
        }

        private void BindEvents()
        {
            _txtProdSearch.TextChanged += (_, _) => LoadProducts(_selectedProduct?.ProductId);
            _cmbFilterCategory.SelectedIndexChanged += (_, _) => LoadProducts(_selectedProduct?.ProductId);
            _cmbFilterActive.SelectedIndexChanged += (_, _) => LoadProducts(_selectedProduct?.ProductId);
            _btnProdRefresh.Click += (_, _) => ReloadAllData(_selectedProduct?.ProductId, _selectedCategory?.CategoryId);
            _dgvProducts.SelectionChanged += (_, _) => { if (!_isRenderingProducts) SyncProductFromRow(); };

            _btnProdNew.Click += (_, _) => EnterProductAddMode();
            _btnProdAdd.Click += (_, _) => AddProduct();
            _btnProdUpdate.Click += (_, _) => UpdateProduct();
            _btnProdEnable.Click += (_, _) => SetProductActive(true);
            _btnProdDisable.Click += (_, _) => SetProductActive(false);

            _txtCatSearch.TextChanged += (_, _) => RenderCategories(_selectedCategory?.CategoryId);
            _btnCatRefresh.Click += (_, _) => ReloadAllData(_selectedProduct?.ProductId, _selectedCategory?.CategoryId);
            _dgvCategories.SelectionChanged += (_, _) => { if (!_isRenderingCategories) SyncCategoryFromRow(); };

            _btnCatNew.Click += (_, _) => EnterCategoryAddMode();
            _btnCatAdd.Click += (_, _) => AddCategory();
            _btnCatUpdate.Click += (_, _) => UpdateCategory();
            _btnCatActivate.Click += (_, _) => SetCategoryActive(true);
            _btnCatDeactivate.Click += (_, _) => SetCategoryActive(false);
        }

        private void ApplyRolePermissions()
        {
            bool isManager = _session.IsManagement;
            _lblProdRoleNote.Text = isManager
                ? "Quản lý: giá bán phải ≥ giá nhập (BR06); tồn kho sau khi tạo sẽ thay đổi qua Nhập kho / Kiểm kê / POS."
                : "Chế độ Nhân viên kho: chỉ tra cứu sản phẩm và danh mục (BR12).";

            _txtBarcode.ReadOnly = !isManager;
            _txtProdName.ReadOnly = !isManager;
            _txtUnit.ReadOnly = !isManager;
            _numImportPrice.Enabled = isManager;
            _numSellingPrice.Enabled = isManager;
            _numInitStock.Enabled = isManager;
            _cmbProdCategory.Enabled = isManager;
            _cmbProdSupplier.Enabled = isManager;
            _btnProdNew.Visible = isManager;
            _btnProdAdd.Visible = isManager;
            _btnProdUpdate.Visible = isManager;
            _btnProdEnable.Visible = isManager;
            _btnProdDisable.Visible = isManager;

            _txtCatName.ReadOnly = !isManager;
            _txtCatDesc.ReadOnly = !isManager;
            _chkCatActive.Enabled = isManager;
            _btnCatNew.Visible = isManager;
            _btnCatAdd.Visible = isManager;
            _btnCatUpdate.Visible = isManager;
            _btnCatActivate.Visible = isManager;
            _btnCatDeactivate.Visible = isManager;
        }

        private void ReloadAllData(string? selectProdId = null, string? selectCatId = null)
        {
            try
            {
                _allCategories = _productService.GetCategories(onlyActive: false);
                _allSuppliers = _supplierRepository.GetAll();
                PopulateComboBoxes();
                RenderCategories(selectCatId);
                LoadProducts(selectProdId);
            }
            catch (Exception ex)
            {
                ShowError("Không tải được dữ liệu sản phẩm/danh mục:\n" + ex.Message);
            }
        }

        private void PopulateComboBoxes()
        {
            string? prevFilterCat = (_cmbFilterCategory.SelectedItem as ComboOption)?.Id;
            string? prevProdCat = (_cmbProdCategory.SelectedItem as ComboOption)?.Id;
            string? prevProdSup = (_cmbProdSupplier.SelectedItem as ComboOption)?.Id;

            _cmbFilterCategory.Items.Clear();
            _cmbFilterCategory.Items.Add(new ComboOption(null, "(Tất cả danh mục)"));
            _cmbProdCategory.Items.Clear();

            foreach (var c in _allCategories)
            {
                string label = c.IsActive ? $"{c.CategoryId} - {c.Name}" : $"{c.CategoryId} - {c.Name} [Ngừng]";
                _cmbFilterCategory.Items.Add(new ComboOption(c.CategoryId, label));
                _cmbProdCategory.Items.Add(new ComboOption(c.CategoryId, label));
            }
            SelectComboById(_cmbFilterCategory, prevFilterCat, 0);
            SelectComboById(_cmbProdCategory, prevProdCat, _cmbProdCategory.Items.Count > 0 ? 0 : -1);

            _cmbProdSupplier.Items.Clear();
            foreach (var s in _allSuppliers)
            {
                _cmbProdSupplier.Items.Add(new ComboOption(s.SupplierId, $"{s.SupplierId} - {s.CompanyName}"));
            }
            SelectComboById(_cmbProdSupplier, prevProdSup, _cmbProdSupplier.Items.Count > 0 ? 0 : -1);
        }

        private void LoadProducts(string? selectProdId = null)
        {
            try
            {
                string? catId = (_cmbFilterCategory.SelectedItem as ComboOption)?.Id;
                bool? onlyActive = _cmbFilterActive.SelectedIndex switch
                {
                    1 => true,
                    2 => false,
                    _ => null
                };

                _allProducts = _productService.SearchProducts(_txtProdSearch.Text, catId, onlyActive);
                var catMap = _allCategories.ToDictionary(c => c.CategoryId, c => c.Name, StringComparer.OrdinalIgnoreCase);

                _isRenderingProducts = true;
                try
                {
                    _dgvProducts.Rows.Clear();
                    DataGridViewRow? targetRow = null;

                    foreach (var p in _allProducts)
                    {
                        string status = !p.IsActive ? "Ngừng bán" : (p.IsLowStock() ? "Sắp hết" : "Đang bán");
                        string catName = catMap.TryGetValue(p.CategoryId, out var cn) ? cn : p.CategoryId;
                        int idx = _dgvProducts.Rows.Add(
                            p.ProductId, p.Barcode, p.Name, catName,
                            p.ImportPrice, p.SellingPrice, p.StockQuantity, p.Unit, status);
                        var row = _dgvProducts.Rows[idx];
                        row.Tag = p;

                        if (!p.IsActive) row.DefaultCellStyle.ForeColor = Color.Gray;
                        else if (p.IsLowStock()) row.DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);

                        if (selectProdId != null && string.Equals(p.ProductId, selectProdId, StringComparison.OrdinalIgnoreCase))
                            targetRow = row;
                    }

                    _lblProdCount.Text = $"Hiển thị: {_allProducts.Count} sản phẩm";

                    if (targetRow != null)
                    {
                        targetRow.Selected = true;
                        _dgvProducts.CurrentCell = targetRow.Cells[0];
                    }
                    else
                    {
                        _dgvProducts.ClearSelection();
                    }
                }
                finally
                {
                    _isRenderingProducts = false;
                }

                if (selectProdId != null && _dgvProducts.CurrentRow?.Tag is Product)
                    SyncProductFromRow();
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void SyncProductFromRow()
        {
            if (_dgvProducts.CurrentRow?.Tag is not Product p) return;

            _selectedProduct = p;
            _txtProdId.Text = p.ProductId;
            _txtProdId.ReadOnly = true;
            _txtBarcode.Text = p.Barcode;
            _txtProdName.Text = p.Name;
            _txtUnit.Text = p.Unit;
            _numImportPrice.Value = Math.Clamp(p.ImportPrice, _numImportPrice.Minimum, _numImportPrice.Maximum);
            _numSellingPrice.Value = Math.Clamp(p.SellingPrice, _numSellingPrice.Minimum, _numSellingPrice.Maximum);
            _numInitStock.Value = Math.Clamp(p.StockQuantity, _numInitStock.Minimum, _numInitStock.Maximum);
            _numInitStock.Enabled = false;
            SelectComboById(_cmbProdCategory, p.CategoryId, 0);
            SelectComboById(_cmbProdSupplier, p.SupplierId, 0);
            _cmbProdSupplier.Enabled = false;
            _lblProdStatus.Text = p.IsActive ? "Đang bán" : "Ngừng kinh doanh";
            _lblProdStatus.ForeColor = p.IsActive ? Color.FromArgb(21, 128, 61) : Color.Gray;

            bool isManager = _session.IsManagement;
            _btnProdAdd.Enabled = false;
            _btnProdUpdate.Enabled = isManager;
            _btnProdEnable.Enabled = isManager && !p.IsActive;
            _btnProdDisable.Enabled = isManager && p.IsActive;
        }

        private void EnterProductAddMode()
        {
            _selectedProduct = null;
            _isRenderingProducts = true;
            _dgvProducts.ClearSelection();
            _isRenderingProducts = false;

            bool isManager = _session.IsManagement;
            _txtProdId.ReadOnly = !isManager;
            _txtProdId.Text = GenerateNextId(_allProducts.Select(p => p.ProductId), "SP");
            _txtBarcode.Clear();
            _txtProdName.Clear();
            _txtUnit.Clear();
            _numImportPrice.Value = 0;
            _numSellingPrice.Value = 0;
            _numInitStock.Value = 0;
            _numInitStock.Enabled = isManager;
            _cmbProdSupplier.Enabled = isManager;
            _lblProdStatus.Text = "Đang bán (mới)";
            _lblProdStatus.ForeColor = Color.FromArgb(30, 64, 175);

            _btnProdAdd.Enabled = isManager;
            _btnProdUpdate.Enabled = false;
            _btnProdEnable.Enabled = false;
            _btnProdDisable.Enabled = false;
        }

        private void AddProduct()
        {
            try
            {
                string? catId = (_cmbProdCategory.SelectedItem as ComboOption)?.Id;
                string? supId = (_cmbProdSupplier.SelectedItem as ComboOption)?.Id;
                if (string.IsNullOrWhiteSpace(catId) || string.IsNullOrWhiteSpace(supId))
                {
                    ShowError("Vui lòng chọn danh mục và nhà cung cấp.");
                    return;
                }

                string prodId = _txtProdId.Text.Trim();
                _productService.AddProduct(
                    prodId, _txtBarcode.Text, _txtProdName.Text,
                    _numImportPrice.Value, _numSellingPrice.Value,
                    (int)_numInitStock.Value, _txtUnit.Text, catId, supId, true);

                MessageBox.Show($"Đã thêm sản phẩm '{prodId}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ReloadAllData(prodId, _selectedCategory?.CategoryId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void UpdateProduct()
        {
            if (_selectedProduct == null) return;
            try
            {
                string? catId = (_cmbProdCategory.SelectedItem as ComboOption)?.Id;
                if (string.IsNullOrWhiteSpace(catId))
                {
                    ShowError("Vui lòng chọn danh mục.");
                    return;
                }

                _productService.UpdateProduct(
                    _selectedProduct.ProductId, _txtBarcode.Text, _txtProdName.Text,
                    _txtUnit.Text, _numImportPrice.Value, _numSellingPrice.Value, catId);

                MessageBox.Show($"Đã cập nhật sản phẩm '{_selectedProduct.ProductId}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadProducts(_selectedProduct.ProductId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void SetProductActive(bool active)
        {
            if (_selectedProduct == null) return;
            try
            {
                if (active) _productService.EnableProduct(_selectedProduct.ProductId);
                else _productService.DisableProduct(_selectedProduct.ProductId);

                MessageBox.Show(
                    $"Đã {(active ? "bật bán" : "ngừng bán")} '{_selectedProduct.ProductId}'.",
                    "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadProducts(_selectedProduct.ProductId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void RenderCategories(string? selectCatId = null)
        {
            string kw = _txtCatSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(kw)
                ? _allCategories
                : _allCategories.Where(c =>
                    c.CategoryId.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();

            _isRenderingCategories = true;
            try
            {
                _dgvCategories.Rows.Clear();
                DataGridViewRow? targetRow = null;
                foreach (var c in filtered)
                {
                    int idx = _dgvCategories.Rows.Add(c.CategoryId, c.Name, c.Description, c.IsActive ? "Đang dùng" : "Ngừng dùng");
                    var row = _dgvCategories.Rows[idx];
                    row.Tag = c;
                    if (!c.IsActive) row.DefaultCellStyle.ForeColor = Color.Gray;
                    if (selectCatId != null && string.Equals(c.CategoryId, selectCatId, StringComparison.OrdinalIgnoreCase))
                        targetRow = row;
                }

                _lblCatCount.Text = $"Hiển thị: {filtered.Count} / {_allCategories.Count} danh mục";
                if (targetRow != null)
                {
                    targetRow.Selected = true;
                    _dgvCategories.CurrentCell = targetRow.Cells[0];
                }
                else
                {
                    _dgvCategories.ClearSelection();
                }
            }
            finally
            {
                _isRenderingCategories = false;
            }

            if (selectCatId != null && _dgvCategories.CurrentRow?.Tag is Category)
                SyncCategoryFromRow();
        }

        private void SyncCategoryFromRow()
        {
            if (_dgvCategories.CurrentRow?.Tag is not Category c) return;

            _selectedCategory = c;
            _txtCatId.Text = c.CategoryId;
            _txtCatId.ReadOnly = true;
            _txtCatName.Text = c.Name;
            _txtCatDesc.Text = c.Description;
            _chkCatActive.Checked = c.IsActive;
            _chkCatActive.Enabled = false;

            bool isManager = _session.IsManagement;
            _btnCatAdd.Enabled = false;
            _btnCatUpdate.Enabled = isManager;
            _btnCatActivate.Enabled = isManager && !c.IsActive;
            _btnCatDeactivate.Enabled = isManager && c.IsActive;
        }

        private void EnterCategoryAddMode()
        {
            _selectedCategory = null;
            _isRenderingCategories = true;
            _dgvCategories.ClearSelection();
            _isRenderingCategories = false;

            bool isManager = _session.IsManagement;
            _txtCatId.ReadOnly = !isManager;
            _txtCatId.Text = GenerateNextId(_allCategories.Select(c => c.CategoryId), "DM");
            _txtCatName.Clear();
            _txtCatDesc.Clear();
            _chkCatActive.Checked = true;
            _chkCatActive.Enabled = isManager;

            _btnCatAdd.Enabled = isManager;
            _btnCatUpdate.Enabled = false;
            _btnCatActivate.Enabled = false;
            _btnCatDeactivate.Enabled = false;
        }

        private void AddCategory()
        {
            try
            {
                string id = _txtCatId.Text.Trim();
                _productService.AddCategory(id, _txtCatName.Text, _txtCatDesc.Text, _chkCatActive.Checked);
                MessageBox.Show($"Đã thêm danh mục '{id}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ReloadAllData(_selectedProduct?.ProductId, id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void UpdateCategory()
        {
            if (_selectedCategory == null) return;
            try
            {
                _productService.UpdateCategory(_selectedCategory.CategoryId, _txtCatName.Text, _txtCatDesc.Text);
                MessageBox.Show($"Đã cập nhật danh mục '{_selectedCategory.CategoryId}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ReloadAllData(_selectedProduct?.ProductId, _selectedCategory.CategoryId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void SetCategoryActive(bool active)
        {
            if (_selectedCategory == null) return;
            try
            {
                _productService.SetCategoryActive(_selectedCategory.CategoryId, active);
                MessageBox.Show(
                    $"Đã {(active ? "kích hoạt" : "ngừng dùng")} danh mục '{_selectedCategory.CategoryId}'.",
                    "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ReloadAllData(_selectedProduct?.ProductId, _selectedCategory.CategoryId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private static string GenerateNextId(IEnumerable<string> existingIds, string prefix)
        {
            int max = 0;
            foreach (var id in existingIds)
            {
                if (id.Length > prefix.Length
                    && id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(id.Substring(prefix.Length), out int num)
                    && num > max)
                {
                    max = num;
                }
            }
            return $"{prefix}{max + 1:D2}";
        }

        private static void SelectComboById(ComboBox cmb, string? id, int fallbackIndex)
        {
            if (id != null)
            {
                for (int i = 0; i < cmb.Items.Count; i++)
                {
                    if (cmb.Items[i] is ComboOption opt && string.Equals(opt.Id, id, StringComparison.OrdinalIgnoreCase))
                    {
                        cmb.SelectedIndex = i;
                        return;
                    }
                }
            }
            if (fallbackIndex >= 0 && fallbackIndex < cmb.Items.Count)
                cmb.SelectedIndex = fallbackIndex;
        }

        private static void ShowError(string message) =>
            MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}