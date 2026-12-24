using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem.Forms
{
    public class UcSale : UserControl
    {
        private readonly SaleService _saleService;
        private readonly IProductRepository _productRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IPromotionRepository _promotionRepository;

        private List<Product> _allProducts = new();
        private readonly List<CartItem> _cart = new();
        private Customer? _selectedCustomer;
        private Bill? _currentDraftBill;

        // Cột trái: sản phẩm & tìm kiếm
        private readonly TextBox _txtSearch = new() { Dock = DockStyle.Fill, PlaceholderText = "Tìm theo mã SP, barcode hoặc tên..." };
        private readonly NumericUpDown _numQty = new() { Minimum = 1, Maximum = 10000, Value = 1, Width = 75, TextAlign = HorizontalAlignment.Right };
        private readonly Button _btnAddToCart = new() { Text = "Thêm vào giỏ", AutoSize = true, Padding = new Padding(10, 4, 10, 4) };
        private readonly Button _btnRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        private readonly DataGridView _dgvProducts = CreateReadOnlyGrid();

        // Cột phải: giỏ hàng & thanh toán
        private readonly DataGridView _dgvCart = CreateReadOnlyGrid();
        private readonly Button _btnRemoveItem = new() { Text = "Xóa dòng chọn", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly Button _btnClearCart = new() { Text = "Xóa giỏ", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };

        private readonly TextBox _txtCustomerPhone = new() { Dock = DockStyle.Fill, PlaceholderText = "Nhập SĐT khách hàng..." };
        private readonly Button _btnFindCustomer = new() { Text = "Tìm", AutoSize = true };
        private readonly Button _btnClearCustomer = new() { Text = "Bỏ", AutoSize = true };
        private readonly Label _lblCustomerInfo = new() { AutoSize = true, ForeColor = Color.FromArgb(30, 64, 175), Text = "Khách vãng lai" };

        private readonly ComboBox _cmbPromo = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _numUsedPoints = new() { Minimum = 0, Maximum = 1000000, Value = 0, Dock = DockStyle.Fill, ThousandsSeparator = true };
        private readonly Button _btnApplyDiscount = new() { Text = "Áp dụng", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };

        private readonly Label _lblSubTotal = new() { AutoSize = true, Text = "0 đ" };
        private readonly Label _lblDiscount = new() { AutoSize = true, Text = "0 đ" };
        private readonly Label _lblPointDiscount = new() { AutoSize = true, Text = "0 đ" };
        private readonly Label _lblFinalAmount = new() { AutoSize = true, Text = "0 đ", ForeColor = Color.FromArgb(185, 28, 28) };

        private readonly ComboBox _cmbPayment = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _numAmountPaid = new() { Minimum = 0, Maximum = 1000000000m, DecimalPlaces = 0, ThousandsSeparator = true, Dock = DockStyle.Fill };
        private readonly Button _btnExactAmount = new() { Text = "Đủ tiền", AutoSize = true };
        private readonly Label _lblChange = new() { AutoSize = true, Text = "0 đ", ForeColor = Color.FromArgb(21, 128, 61) };

        private readonly Button _btnCheckout = new()
        {
            Text = "THANH TOÁN",
            Dock = DockStyle.Fill,
            MinimumSize = new Size(0, 42),
            BackColor = Color.FromArgb(22, 163, 74),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        private sealed record PromoOption(string? PromotionId, string Label)
        {
            public override string ToString() => Label;
        }

        private sealed record PaymentOption(PaymentType Method, string Label)
        {
            public override string ToString() => Label;
        }

        public UcSale(
            SaleService saleService,
            IProductRepository productRepository,
            ICustomerRepository customerRepository,
            IPromotionRepository promotionRepository)
        {
            _saleService = saleService ?? throw new ArgumentNullException(nameof(saleService));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _customerRepository = customerRepository ?? throw new ArgumentNullException(nameof(customerRepository));
            _promotionRepository = promotionRepository ?? throw new ArgumentNullException(nameof(promotionRepository));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            BuildLayout();
            ConfigureGrids();
            PopulatePaymentOptions();
            BindEvents();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) =>
            {
                LoadProducts();
                LoadPromotions();
                RecalculateBill(showError: false);
            };
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            root.Controls.Add(BuildLeftPanel(), 0, 0);
            root.Controls.Add(BuildRightPanel(), 1, 0);
            Controls.Add(root);
        }

        private Control BuildLeftPanel()
        {
            var group = new GroupBox
            {
                Text = "Danh sách sản phẩm",
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var searchBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchBar.Controls.Add(_txtSearch, 0, 0);
            searchBar.Controls.Add(_btnRefresh, 1, 0);

            var addBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0, 8, 0, 0)
            };
            addBar.Controls.Add(new Label { Text = "Số lượng:", AutoSize = true, Padding = new Padding(0, 5, 4, 0) });
            addBar.Controls.Add(_numQty);
            addBar.Controls.Add(_btnAddToCart);

            layout.Controls.Add(searchBar, 0, 0);
            layout.Controls.Add(_dgvProducts, 0, 1);
            layout.Controls.Add(addBar, 0, 2);

            group.Controls.Add(layout);
            return group;
        }

        private Control BuildRightPanel()
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(8, 0, 0, 0)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 46F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 54F));

            // Giỏ hàng
            var cartGroup = new GroupBox { Text = "Giỏ hàng", Dock = DockStyle.Fill, Padding = new Padding(8) };
            var cartLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            cartLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            cartLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var cartActions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
            cartActions.Controls.Add(_btnRemoveItem);
            cartActions.Controls.Add(_btnClearCart);

            cartLayout.Controls.Add(_dgvCart, 0, 0);
            cartLayout.Controls.Add(cartActions, 0, 1);
            cartGroup.Controls.Add(cartLayout);

            // Thanh toán
            var payGroup = new GroupBox { Text = "Khách hàng & Thanh toán", Dock = DockStyle.Fill, Padding = new Padding(10), AutoSize = true };
            var payLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 10,
                AutoScroll = true
            };
            payLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            payLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            payLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            for (int i = 0; i < 9; i++)
                payLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            payLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var boldFont = new Font(Font, FontStyle.Bold);
            _lblFinalAmount.Font = new Font(Font.FontFamily, Font.Size + 2f, FontStyle.Bold);
            _lblChange.Font = boldFont;
            _btnCheckout.Font = boldFont;

            var custBtns = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            custBtns.Controls.Add(_btnFindCustomer);
            custBtns.Controls.Add(_btnClearCustomer);

            var amountPaidRight = new Panel { AutoSize = true, Margin = new Padding(0) };
            amountPaidRight.Controls.Add(_btnExactAmount);

            payLayout.Controls.Add(MakeFieldLabel("SĐT khách:"), 0, 0);
            payLayout.Controls.Add(_txtCustomerPhone, 1, 0);
            payLayout.Controls.Add(custBtns, 2, 0);

            payLayout.SetColumnSpan(_lblCustomerInfo, 3);
            _lblCustomerInfo.Margin = new Padding(0, 2, 0, 8);
            payLayout.Controls.Add(_lblCustomerInfo, 0, 1);

            payLayout.Controls.Add(MakeFieldLabel("Khuyến mãi:"), 0, 2);
            payLayout.Controls.Add(_cmbPromo, 1, 2);
            payLayout.SetColumnSpan(_cmbPromo, 2);

            payLayout.Controls.Add(MakeFieldLabel("Điểm dùng:"), 0, 3);
            payLayout.Controls.Add(_numUsedPoints, 1, 3);
            payLayout.Controls.Add(_btnApplyDiscount, 2, 3);

            payLayout.Controls.Add(MakeFieldLabel("Tạm tính:"), 0, 4);
            payLayout.Controls.Add(_lblSubTotal, 1, 4);
            payLayout.SetColumnSpan(_lblSubTotal, 2);

            payLayout.Controls.Add(MakeFieldLabel("Giảm KM:"), 0, 5);
            payLayout.Controls.Add(_lblDiscount, 1, 5);
            payLayout.SetColumnSpan(_lblDiscount, 2);

            payLayout.Controls.Add(MakeFieldLabel("Giảm điểm:"), 0, 6);
            payLayout.Controls.Add(_lblPointDiscount, 1, 6);
            payLayout.SetColumnSpan(_lblPointDiscount, 2);

            payLayout.Controls.Add(MakeFieldLabel("Thanh toán:"), 0, 7);
            payLayout.Controls.Add(_lblFinalAmount, 1, 7);
            payLayout.SetColumnSpan(_lblFinalAmount, 2);

            payLayout.Controls.Add(MakeFieldLabel("Phương thức:"), 0, 8);
            payLayout.Controls.Add(_cmbPayment, 1, 8);
            payLayout.SetColumnSpan(_cmbPayment, 2);

            payLayout.Controls.Add(MakeFieldLabel("Khách đưa:"), 0, 9);
            payLayout.Controls.Add(_numAmountPaid, 1, 9);
            payLayout.Controls.Add(amountPaidRight, 2, 9);

            // Hàng tiền thừa + nút thanh toán ở footer riêng
            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                ColumnCount = 2,
                RowCount = 2,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0)
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.Controls.Add(MakeFieldLabel("Tiền thừa:"), 0, 0);
            footer.Controls.Add(_lblChange, 1, 0);
            footer.SetColumnSpan(_btnCheckout, 2);
            footer.Controls.Add(_btnCheckout, 0, 1);

            payGroup.Controls.Add(payLayout);
            payGroup.Controls.Add(footer);

            layout.Controls.Add(cartGroup, 0, 0);
            layout.Controls.Add(payGroup, 0, 1);
            return layout;
        }

        private static Label MakeFieldLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 4, 8, 4)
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
            _dgvProducts.Columns.Add("SellingPrice", "Giá bán");
            _dgvProducts.Columns.Add("StockQuantity", "Tồn");
            _dgvProducts.Columns.Add("Unit", "ĐVT");
            _dgvProducts.Columns.Add("Status", "Trạng thái");
            _dgvProducts.Columns["ProductId"]!.FillWeight = 60;
            _dgvProducts.Columns["Barcode"]!.FillWeight = 95;
            _dgvProducts.Columns["Name"]!.FillWeight = 160;
            _dgvProducts.Columns["SellingPrice"]!.DefaultCellStyle.Format = "N0";
            _dgvProducts.Columns["SellingPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _dgvProducts.Columns["StockQuantity"]!.FillWeight = 50;
            _dgvProducts.Columns["Unit"]!.FillWeight = 50;
            _dgvProducts.Columns["Status"]!.FillWeight = 75;

            _dgvCart.Columns.Add("ProductId", "Mã SP");
            _dgvCart.Columns.Add("Name", "Tên sản phẩm");
            _dgvCart.Columns.Add("Qty", "SL");
            _dgvCart.Columns.Add("UnitPrice", "Đơn giá");
            _dgvCart.Columns.Add("LineTotal", "Thành tiền");
            _dgvCart.Columns["ProductId"]!.FillWeight = 55;
            _dgvCart.Columns["Name"]!.FillWeight = 150;
            _dgvCart.Columns["Qty"]!.FillWeight = 40;
            _dgvCart.Columns["UnitPrice"]!.DefaultCellStyle.Format = "N0";
            _dgvCart.Columns["UnitPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _dgvCart.Columns["LineTotal"]!.DefaultCellStyle.Format = "N0";
            _dgvCart.Columns["LineTotal"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void PopulatePaymentOptions()
        {
            _cmbPayment.Items.Clear();
            _cmbPayment.Items.Add(new PaymentOption(PaymentType.Cash, "Tiền mặt (Cash)"));
            _cmbPayment.Items.Add(new PaymentOption(PaymentType.QRTransfer, "Chuyển khoản QR (QRTransfer)"));
            _cmbPayment.Items.Add(new PaymentOption(PaymentType.Card, "Thẻ (Card)"));
            _cmbPayment.SelectedIndex = 0;
        }

        private void BindEvents()
        {
            _txtSearch.TextChanged += (_, _) => RenderProducts();
            _txtSearch.KeyDown += TxtSearch_KeyDown;
            _btnRefresh.Click += (_, _) => { LoadProducts(); LoadPromotions(); };
            _btnAddToCart.Click += (_, _) => AddSelectedProductToCart();
            _dgvProducts.CellDoubleClick += (_, _) => AddSelectedProductToCart();

            _btnRemoveItem.Click += (_, _) => RemoveSelectedCartItem();
            _btnClearCart.Click += (_, _) => ClearCartOnly();

            _btnFindCustomer.Click += (_, _) => FindCustomer();
            _txtCustomerPhone.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    FindCustomer();
                }
            };
            _btnClearCustomer.Click += (_, _) => ClearCustomer();

            _btnApplyDiscount.Click += (_, _) => RecalculateBill(showError: true);
            _cmbPromo.SelectedIndexChanged += (_, _) => RecalculateBill(showError: false);
            _cmbPayment.SelectedIndexChanged += (_, _) => UpdatePaymentInputState();
            _numAmountPaid.ValueChanged += (_, _) => UpdateChangeLabel();
            _btnExactAmount.Click += (_, _) => SetExactAmountPaid();

            _btnCheckout.Click += (_, _) => PerformCheckout();
        }

        private void LoadProducts()
        {
            try
            {
                _allProducts = _productRepository.GetAll();
                RenderProducts();
            }
            catch (Exception ex)
            {
                ShowError("Không tải được danh sách sản phẩm:\n" + ex.Message);
            }
        }

        private void RenderProducts()
        {
            string keyword = _txtSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(keyword)
                ? _allProducts
                : _allProducts.Where(p =>
                    p.ProductId.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || p.Barcode.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();

            _dgvProducts.Rows.Clear();
            foreach (var p in filtered)
            {
                string status = !p.IsActive
                    ? "Ngừng bán"
                    : p.IsLowStock() ? "Sắp hết" : "Đang bán";

                int idx = _dgvProducts.Rows.Add(
                    p.ProductId, p.Barcode, p.Name, p.SellingPrice, p.StockQuantity, p.Unit, status);
                var row = _dgvProducts.Rows[idx];
                row.Tag = p;

                if (!p.IsActive)
                    row.DefaultCellStyle.ForeColor = Color.Gray;
                else if (p.IsLowStock())
                    row.DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237);
            }
        }

        private void LoadPromotions()
        {
            try
            {
                string? prevId = (_cmbPromo.SelectedItem as PromoOption)?.PromotionId;
                _cmbPromo.Items.Clear();
                _cmbPromo.Items.Add(new PromoOption(null, "(Không áp dụng)"));

                var promos = _promotionRepository.GetAll();
                int restoreIndex = 0;
                for (int i = 0; i < promos.Count; i++)
                {
                    var pr = promos[i];
                    string tag = !pr.IsActive ? " [Tắt]" : (DateTime.Now > pr.EndDate ? " [Hết hạn]" : "");
                    string label = $"{pr.PromotionId} - Giảm {pr.DiscountPercent}% (từ {pr.MinOrderAmount:N0} đ){tag}";
                    _cmbPromo.Items.Add(new PromoOption(pr.PromotionId, label));
                    if (pr.PromotionId == prevId)
                        restoreIndex = i + 1;
                }

                _cmbPromo.SelectedIndex = restoreIndex;
            }
            catch (Exception ex)
            {
                ShowError("Không tải được khuyến mãi:\n" + ex.Message);
            }
        }

        private void TxtSearch_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;

            string kw = _txtSearch.Text.Trim();
            if (string.IsNullOrEmpty(kw)) return;

            var exact = _allProducts.FirstOrDefault(p =>
                string.Equals(p.Barcode, kw, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.ProductId, kw, StringComparison.OrdinalIgnoreCase));

            if (exact != null)
            {
                AddProductToCart(exact);
                _txtSearch.Clear();
            }
        }

        private void AddSelectedProductToCart()
        {
            if (_dgvProducts.CurrentRow?.Tag is not Product product)
                return;

            AddProductToCart(product);
        }

        private void AddProductToCart(Product product)
        {
            try
            {
                int qty = (int)_numQty.Value;
                _saleService.AddItemToCart(_cart, product.ProductId, qty);
                RenderCart();
                RecalculateBill(showError: false);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void RemoveSelectedCartItem()
        {
            if (_dgvCart.CurrentRow?.Tag is not CartItem item)
                return;

            _saleService.RemoveItemFromCart(_cart, item.Product.ProductId);
            RenderCart();
            RecalculateBill(showError: false);
        }

        private void ClearCartOnly()
        {
            _cart.Clear();
            RenderCart();
            RecalculateBill(showError: false);
        }

        private void RenderCart()
        {
            _dgvCart.Rows.Clear();
            foreach (var item in _cart)
            {
                decimal lineTotal = item.SelectedQuantity * item.Product.SellingPrice;
                int idx = _dgvCart.Rows.Add(
                    item.Product.ProductId,
                    item.Product.Name,
                    item.SelectedQuantity,
                    item.Product.SellingPrice,
                    lineTotal);
                _dgvCart.Rows[idx].Tag = item;
            }
        }

        private void FindCustomer()
        {
            try
            {
                string phone = _txtCustomerPhone.Text.Trim();
                if (string.IsNullOrWhiteSpace(phone))
                {
                    ShowError("Vui lòng nhập số điện thoại khách hàng.");
                    return;
                }

                Customer? customer = _customerRepository.GetByPhoneNumber(phone);
                if (customer == null)
                {
                    ShowError($"Không tìm thấy khách hàng có SĐT '{phone}'.");
                    return;
                }

                _selectedCustomer = customer;
                _lblCustomerInfo.Text = $"{customer.FullName} | Hạng: {customer.Tier} | Điểm: {customer.ShoppingPoints}";
                _numUsedPoints.Value = 0;
                RecalculateBill(showError: false);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ClearCustomer()
        {
            _selectedCustomer = null;
            _txtCustomerPhone.Clear();
            _lblCustomerInfo.Text = "Khách vãng lai";
            _numUsedPoints.Value = 0;
            RecalculateBill(showError: false);
        }

        private Bill? RecalculateBill(bool showError)
        {
            if (_cart.Count == 0)
            {
                _currentDraftBill = null;
                _lblSubTotal.Text = "0 đ";
                _lblDiscount.Text = "0 đ";
                _lblPointDiscount.Text = "0 đ";
                _lblFinalAmount.Text = "0 đ";
                UpdatePaymentInputState();
                UpdateChangeLabel();
                return null;
            }

            try
            {
                Bill bill = _saleService.BuildBill(_cart, _selectedCustomer?.Id);
                string? promoCode = (_cmbPromo.SelectedItem as PromoOption)?.PromotionId;
                int usedPoints = (int)_numUsedPoints.Value;

                if (!string.IsNullOrWhiteSpace(promoCode) || usedPoints > 0)
                {
                    bill = _saleService.ApplyDiscountAndPoints(bill, promoCode, usedPoints);
                }

                _currentDraftBill = bill;
                _lblSubTotal.Text = $"{bill.SubTotal:N0} đ";
                _lblDiscount.Text = $"{bill.DiscountAmount:N0} đ";
                _lblPointDiscount.Text = $"{bill.PointDiscount:N0} đ";
                _lblFinalAmount.Text = $"{bill.FinalAmount:N0} đ";

                UpdatePaymentInputState();
                UpdateChangeLabel();
                return bill;
            }
            catch (Exception ex)
            {
                if (showError)
                    ShowError(ex.Message);
                else
                {
                    // Khi đổi giỏ hàng tự động, tạm tính chưa áp KM/điểm lỗi để hiển thị rõ số gốc
                    try
                    {
                        Bill raw = _saleService.BuildBill(_cart, _selectedCustomer?.Id);
                        _currentDraftBill = raw;
                        _lblSubTotal.Text = $"{raw.SubTotal:N0} đ";
                        _lblDiscount.Text = "0 đ (chưa áp)";
                        _lblPointDiscount.Text = "0 đ";
                        _lblFinalAmount.Text = $"{raw.FinalAmount:N0} đ";
                        UpdatePaymentInputState();
                        UpdateChangeLabel();
                    }
                    catch
                    {
                        _currentDraftBill = null;
                    }
                }
                return null;
            }
        }

        private PaymentType SelectedPaymentMethod =>
            (_cmbPayment.SelectedItem as PaymentOption)?.Method ?? PaymentType.Cash;

        private void UpdatePaymentInputState()
        {
            bool isCash = SelectedPaymentMethod == PaymentType.Cash;
            _numAmountPaid.Enabled = isCash;
            _btnExactAmount.Enabled = isCash;

            if (!isCash)
            {
                SetExactAmountPaid();
            }
            else
            {
                UpdateChangeLabel();
            }
        }

        private void SetExactAmountPaid()
        {
            decimal target = _currentDraftBill?.FinalAmount ?? 0m;
            _numAmountPaid.Value = Math.Clamp(target, _numAmountPaid.Minimum, _numAmountPaid.Maximum);
            UpdateChangeLabel();
        }

        private void UpdateChangeLabel()
        {
            decimal finalAmount = _currentDraftBill?.FinalAmount ?? 0m;
            decimal diff = _numAmountPaid.Value - finalAmount;
            _lblChange.Text = diff >= 0 ? $"{diff:N0} đ" : $"Thiếu {Math.Abs(diff):N0} đ";
            _lblChange.ForeColor = diff >= 0 ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28);
        }

        private void PerformCheckout()
        {
            if (_cart.Count == 0)
            {
                ShowError("Giỏ hàng đang trống.");
                return;
            }

            try
            {
                Bill? bill = RecalculateBill(showError: true);
                if (bill == null) return;

                PaymentType method = SelectedPaymentMethod;
                decimal amountPaid = method == PaymentType.Cash ? _numAmountPaid.Value : bill.FinalAmount;

                if (amountPaid < bill.FinalAmount)
                {
                    ShowError($"Tiền khách đưa chưa đủ. Cần thanh toán {bill.FinalAmount:N0} đ.");
                    return;
                }

                string paymentId = $"PAY-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
                var payment = new Payment(paymentId, 0, amountPaid, bill.FinalAmount, method);

                Bill savedBill = _saleService.Checkout(bill, payment);

                string customerSummary = string.Empty;
                if (!string.IsNullOrWhiteSpace(savedBill.CustomerId))
                {
                    Customer? updatedCust = _customerRepository.GetById(savedBill.CustomerId);
                    if (updatedCust != null)
                    {
                        customerSummary =
                            $"\nKhách hàng: {updatedCust.FullName}" +
                            $"\nĐiểm mới: {updatedCust.ShoppingPoints} | Hạng: {updatedCust.Tier}";
                    }
                }

                MessageBox.Show(
                    $"Thanh toán thành công!\n" +
                    $"Mã hóa đơn: #{savedBill.BillId}\n" +
                    $"Mã giao dịch: {payment.PaymentId}\n" +
                    $"Tạm tính: {savedBill.SubTotal:N0} đ\n" +
                    $"Giảm KM: {savedBill.DiscountAmount:N0} đ\n" +
                    $"Giảm điểm: {savedBill.PointDiscount:N0} đ\n" +
                    $"Thành tiền: {savedBill.FinalAmount:N0} đ\n" +
                    $"Khách đưa: {payment.AmountPaid:N0} đ\n" +
                    $"Tiền thừa: {payment.ChangeAmount:N0} đ" +
                    customerSummary,
                    "Hoàn tất thanh toán",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                // Reset đơn mới & tải lại tồn kho
                _cart.Clear();
                RenderCart();
                ClearCustomer();
                _cmbPromo.SelectedIndex = 0;
                _cmbPayment.SelectedIndex = 0;
                _numAmountPaid.Value = 0;
                _numQty.Value = 1;
                LoadProducts();
                LoadPromotions();
                RecalculateBill(showError: false);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private static void ShowError(string message) =>
            MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}