using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using SupermarketManagementSystem.Forms;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);

            string connectionString;
            try
            {
                connectionString = LoadConnectionString();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi cấu hình CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var unitOfWork = new MySqlUnitOfWork(connectionString);

            // Session
            ISessionContext session = new AppSessionContext();

            // Repositories (Data Access Layer)
            IEmployeeRepository employeeRepo = new EmployeeRepository(connectionString);
            ICategoryRepository categoryRepo = new CategoryRepository(connectionString, unitOfWork);
            ISupplierRepository supplierRepo = new SupplierRepository(connectionString, unitOfWork);
            IProductRepository productRepo = new ProductRepository(connectionString, unitOfWork);
            ICustomerRepository customerRepo = new CustomerRepository(connectionString, unitOfWork);
            IPromotionRepository promotionRepo = new PromotionRepository(connectionString, unitOfWork);
            IBillRepository billRepo = new BillRepository(connectionString, unitOfWork);
            IStockReceiptRepository stockReceiptRepo = new StockReceiptRepository(connectionString, unitOfWork);
            IStockAdjustmentRepository stockAdjustmentRepo = new StockAdjustmentRepository(connectionString, unitOfWork);

            // Observer publisher cho thay đổi tồn kho (Patterns/ObserverPattern.cs)
            StockChangePublisher stockPublisher = new StockChangePublisher();
            stockPublisher.Subscribe(new LowStockAlertObserver());
            stockPublisher.Subscribe(new WinFormsLowStockObserver());

            // Services (Business Logic Layer)
            AuthService authService = new AuthService(session, employeeRepo);
            SaleService saleService = new SaleService(
                session, unitOfWork, productRepo, customerRepo, promotionRepo, billRepo);
            CustomerService customerService = new CustomerService(session, customerRepo);
            PromotionService promotionService = new PromotionService(session, promotionRepo);
            ProductService productService = new ProductService(
                session, productRepo, categoryRepo, supplierRepo);
            InventoryService inventoryService = new InventoryService(
                session, unitOfWork, productRepo, supplierRepo, stockReceiptRepo, stockAdjustmentRepo, stockPublisher);
            EmployeeService employeeService = new EmployeeService(session, employeeRepo);
            ReportService reportService = new ReportService(
                session, billRepo, productRepo, categoryRepo);

            Application.Run(new FrmLogin(
                authService,
                activeSession => new FrmMainDashboard(
                    activeSession,
                    authService,
                    saleService,
                    customerService,
                    promotionService,
                    productService,
                    inventoryService,
                    employeeService,
                    reportService,
                    productRepo,
                    customerRepo,
                    promotionRepo,
                    billRepo,
                    employeeRepo,
                    supplierRepo,
                    stockReceiptRepo,
                    stockAdjustmentRepo)));
        }

        private static string LoadConnectionString()
        {
            string[] candidates =
            {
                Path.Combine(Directory.GetCurrentDirectory(), "dbconfig.local.json"),
                Path.Combine(AppContext.BaseDirectory, "dbconfig.local.json")
            };

            string? configPath = candidates.FirstOrDefault(File.Exists);
            if (configPath == null)
            {
                throw new FileNotFoundException(
                    "Không tìm thấy file 'dbconfig.local.json'.\n" +
                    "Hãy copy 'dbconfig.example.json' thành 'dbconfig.local.json' rồi điền mật khẩu MySQL trên máy bạn.");
            }

            using var doc = JsonDocument.Parse(File.ReadAllText(configPath));
            if (!doc.RootElement.TryGetProperty("ConnectionString", out var prop))
                throw new InvalidOperationException("Thiếu khóa 'ConnectionString' trong 'dbconfig.local.json'.");

            string? connStr = prop.GetString();
            if (string.IsNullOrWhiteSpace(connStr))
                throw new InvalidOperationException("'ConnectionString' trong 'dbconfig.local.json' đang trống.");

            return connStr;
        }
    }

    internal sealed class WinFormsLowStockObserver : IStockObserver
    {
        private readonly int _threshold;

        public WinFormsLowStockObserver(int threshold = Product.DefaultLowStockThreshold)
        {
            if (threshold < 0)
                throw new ArgumentException("Ngưỡng tồn kho không được âm.", nameof(threshold));

            _threshold = threshold;
        }

        public void OnStockChanged(StockChangedEvent stockEvent)
        {
            if (stockEvent == null || !stockEvent.IsActive)
                return;

            if (stockEvent.OldQuantity > _threshold && stockEvent.NewQuantity <= _threshold)
            {
                string message =
                    $"Sản phẩm: {stockEvent.ProductId} - {stockEvent.ProductName}\n" +
                    $"Tồn kho cũ: {stockEvent.OldQuantity} → Tồn kho mới: {stockEvent.NewQuantity}\n" +
                    $"Ngưỡng cảnh báo: {_threshold}";

                Form? owner = null;
                for (int i = Application.OpenForms.Count - 1; i >= 0; i--)
                {
                    var f = Application.OpenForms[i];
                    if (f != null && f.Visible && !f.IsDisposed && f.IsHandleCreated)
                    {
                        owner = f;
                        break;
                    }
                }

                if (owner != null)
                {
                    owner.BeginInvoke(() =>
                        MessageBox.Show(
                            owner,
                            message,
                            "Cảnh báo tồn kho thấp (BR08)",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning));
                }
            }
        }
    }
}