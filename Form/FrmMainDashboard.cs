using System;
using System.Drawing;
using System.Windows.Forms;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem.Forms
{
    public class FrmMainDashboard : Form
    {
        private static readonly Color MenuNormalColor = Color.FromArgb(51, 65, 85);
        private static readonly Color MenuActiveColor = Color.FromArgb(37, 99, 235);

        private readonly ISessionContext _session;
        private readonly AuthService _authService;
        private readonly SaleService _saleService;
        private readonly CustomerService _customerService;
        private readonly PromotionService _promotionService;
        private readonly ProductService _productService;
        private readonly InventoryService _inventoryService;
        private readonly EmployeeService _employeeService;
        private readonly ReportService _reportService;

        private readonly IProductRepository _productRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IPromotionRepository _promotionRepository;
        private readonly IBillRepository _billRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly ISupplierRepository _supplierRepository;
        private readonly IStockReceiptRepository _stockReceiptRepository;
        private readonly IStockAdjustmentRepository _stockAdjustmentRepository;

        private readonly Panel _sidebar = new() { Dock = DockStyle.Left, Width = 225, BackColor = Color.FromArgb(30, 41, 59) };
        private readonly Panel _contentPanel = new() { Dock = DockStyle.Fill, BackColor = Color.WhiteSmoke };

        private readonly Button _btnSale = CreateMenuButton("Bán hàng (POS)");
        private readonly Button _btnBillHistory = CreateMenuButton("Lịch sử hóa đơn");
        private readonly Button _btnCustomer = CreateMenuButton("Khách hàng");
        private readonly Button _btnPromotion = CreateMenuButton("Khuyến mãi");
        private readonly Button _btnProduct = CreateMenuButton("Sản phẩm & Danh mục");
        private readonly Button _btnImport = CreateMenuButton("Nhập kho");
        private readonly Button _btnInventory = CreateMenuButton("Kiểm kê tồn kho");
        private readonly Button _btnEmployee = CreateMenuButton("Nhân viên");
        private readonly Button _btnReport = CreateMenuButton("Báo cáo doanh thu");
        private readonly Button _btnLogout = CreateMenuButton("Đăng xuất");

        private readonly Button[] _navButtons;

        public FrmMainDashboard(
            ISessionContext session,
            AuthService authService,
            SaleService saleService,
            CustomerService customerService,
            PromotionService promotionService,
            ProductService productService,
            InventoryService inventoryService,
            EmployeeService employeeService,
            ReportService reportService,
            IProductRepository productRepository,
            ICustomerRepository customerRepository,
            IPromotionRepository promotionRepository,
            IBillRepository billRepository,
            IEmployeeRepository employeeRepository,
            ISupplierRepository supplierRepository,
            IStockReceiptRepository stockReceiptRepository,
            IStockAdjustmentRepository stockAdjustmentRepository)
        {
            _session = session;
            _authService = authService;
            _saleService = saleService;
            _customerService = customerService;
            _promotionService = promotionService;
            _productService = productService;
            _inventoryService = inventoryService;
            _employeeService = employeeService;
            _reportService = reportService;

            _productRepository = productRepository;
            _customerRepository = customerRepository;
            _promotionRepository = promotionRepository;
            _billRepository = billRepository;
            _employeeRepository = employeeRepository;
            _supplierRepository = supplierRepository;
            _stockReceiptRepository = stockReceiptRepository;
            _stockAdjustmentRepository = stockAdjustmentRepository;

            _navButtons = new[]
            {
                _btnSale, _btnBillHistory, _btnCustomer, _btnPromotion,
                _btnProduct, _btnImport, _btnInventory, _btnEmployee, _btnReport
            };

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;

            Text = $"Siêu thị Mini - {session.CurrentUser?.FullName} ({session.CurrentUser?.Role})";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1024, 650);

            var menuStack = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(10, 15, 10, 10)
            };

            menuStack.Controls.AddRange(new Control[]
            {
                _btnSale, _btnBillHistory, _btnCustomer, _btnPromotion,
                _btnProduct, _btnImport, _btnInventory, _btnEmployee, _btnReport, _btnLogout
            });

            _sidebar.Controls.Add(menuStack);
            Controls.Add(_contentPanel);
            Controls.Add(_sidebar);

            _btnSale.Click += (_, _) => OpenSaleScreen();
            _btnBillHistory.Click += (_, _) => OpenBillHistoryScreen();
            _btnCustomer.Click += (_, _) => OpenCustomerScreen();
            _btnPromotion.Click += (_, _) => OpenPromotionScreen();
            _btnProduct.Click += (_, _) => OpenProductScreen();
            _btnImport.Click += (_, _) => OpenImportScreen();
            _btnInventory.Click += (_, _) => OpenInventoryScreen();
            _btnEmployee.Click += (_, _) => OpenEmployeeScreen();
            _btnReport.Click += (_, _) => OpenReportScreen();
            _btnLogout.Click += (_, _) => { _authService.Logout(); Close(); };

            ApplyRolePermissions();

            ResumeLayout(false);
            PerformLayout();

            if (_session.CanSell)
                OpenSaleScreen();
            else if (_session.CanManageInventory)
                OpenProductScreen();
        }

        private void OpenSaleScreen()
        {
            SetActiveMenu(_btnSale);
            ShowUserControl(new UcSale(
                _saleService,
                _productRepository,
                _customerRepository,
                _promotionRepository));
        }

        private void OpenBillHistoryScreen()
        {
            SetActiveMenu(_btnBillHistory);
            ShowUserControl(new UcBillHistory(
                _billRepository,
                _customerRepository,
                _employeeRepository));
        }

        private void OpenCustomerScreen()
        {
            SetActiveMenu(_btnCustomer);
            ShowUserControl(new UcCustomer(_session, _customerService));
        }

        private void OpenPromotionScreen()
        {
            SetActiveMenu(_btnPromotion);
            ShowUserControl(new UcPromotion(_session, _promotionService));
        }

        private void OpenProductScreen()
        {
            SetActiveMenu(_btnProduct);
            ShowUserControl(new UcProduct(
                _session,
                _productService,
                _supplierRepository));
        }

        private void OpenImportScreen()
        {
            SetActiveMenu(_btnImport);
            ShowUserControl(new UcImport(
                _inventoryService,
                _productRepository,
                _stockReceiptRepository,
                _employeeRepository));
        }

        private void OpenInventoryScreen()
        {
            SetActiveMenu(_btnInventory);
            ShowUserControl(new UcInventory(
                _inventoryService,
                _productRepository,
                _stockAdjustmentRepository,
                _stockReceiptRepository,
                _employeeRepository));
        }

        private void OpenEmployeeScreen()
        {
            SetActiveMenu(_btnEmployee);
            ShowUserControl(new UcEmployee(_employeeService));
        }

        private void OpenReportScreen()
        {
            SetActiveMenu(_btnReport);
            ShowUserControl(new UcReport(_reportService));
        }

        private void SetActiveMenu(Button activeButton)
        {
            foreach (var btn in _navButtons)
            {
                btn.BackColor = btn == activeButton ? MenuActiveColor : MenuNormalColor;
            }
        }

        private static Button CreateMenuButton(string text) => new()
        {
            Text = text,
            Width = 195,
            Height = 40,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = MenuNormalColor,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 0, 0, 8)
        };

        private void ApplyRolePermissions()
        {
            _btnSale.Visible = _session.CanSell;
            _btnBillHistory.Visible = _session.CanSell;
            _btnCustomer.Visible = _session.CanSell;
            _btnPromotion.Visible = _session.CanSell;
            _btnProduct.Visible = _session.CanManageInventory;
            _btnImport.Visible = _session.CanManageInventory;
            _btnInventory.Visible = _session.CanManageInventory;
            _btnEmployee.Visible = _session.IsManagement;
            _btnReport.Visible = _session.IsManagement;
        }

        public void ShowUserControl(UserControl uc)
        {
            while (_contentPanel.Controls.Count > 0)
            {
                Control old = _contentPanel.Controls[0];
                _contentPanel.Controls.RemoveAt(0);
                old.Dispose();
            }
            uc.Dock = DockStyle.Fill;
            _contentPanel.Controls.Add(uc);
        }
    }
}