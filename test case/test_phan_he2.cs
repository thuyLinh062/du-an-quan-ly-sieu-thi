using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System;
using Xunit;

namespace SupermarketManagementSystem.Tests
{
    public class PhanHe2Tests
    {
        // TC01 - UC05: không cho trùng Barcode
        [Fact]
        public void TC01_AddProduct_TrungBarcode_BiTuChoi()
        {
            var f = new Fixture();

            Assert.Throws<BusinessRuleException>(() => f.Product.AddProduct(
                "SP02", "893001", "Nước ngọt", 7000, 10000, 10, "Lon", "DM01", "NCC01"));

            Assert.Single(f.Products.Items);
        }

        // TC02 - BR06: giá bán thấp hơn giá nhập
        [Fact]
        public void TC02_AddProduct_GiaBanThapHonGiaNhap_BiTuChoi()
        {
            var f = new Fixture();

            Assert.Throws<BusinessRuleException>(() => f.Product.AddProduct(
                "SP02", "893002", "Nước ngọt", 10000, 9000, 10, "Lon", "DM01", "NCC01"));

            Assert.Single(f.Products.Items);
        }

        // TC03 - UC06: nhập kho hợp lệ thì tăng tồn, lưu phiếu, Commit
        [Fact]
        public void TC03_NhapKho_HopLe_TangTonVaCommit()
        {
            var f = new Fixture();

            var receipt = f.Inventory.CreateStockReceipt("PN01", "NCC01",
                new[] { new StockReceiptItemInput("SP01", 10, 7000) });

            Assert.Equal(35, f.Sp01.StockQuantity);
            Assert.Equal(70000m, receipt.TotalCost);
            Assert.Single(f.Receipts.Items);
            Assert.True(f.Uow.Committed);
        }

        // TC04 - BR06, BR09: trùng sản phẩm trong phiếu thì Rollback, không lưu phiếu
        [Fact]
        public void TC04_NhapKho_TrungSanPham_Rollback()
        {
            var f = new Fixture();

            Assert.Throws<BusinessRuleException>(() => f.Inventory.CreateStockReceipt("PN02", "NCC01",
                new[]
                {
                    new StockReceiptItemInput("SP01", 5, 7000),
                    new StockReceiptItemInput("SP01", 5, 7000)
                }));

            Assert.True(f.Uow.RolledBack);
            Assert.False(f.Uow.Committed);
            Assert.Empty(f.Receipts.Items);
        }

        // TC05 - BR07: nhập giá mới thì phải cập nhật giá vốn
        [Fact]
        public void TC05_NhapKho_GiaNhapMoi_CapNhatGiaVon()
        {
            var f = new Fixture();

            f.Inventory.CreateStockReceipt("PN03", "NCC01",
                new[] { new StockReceiptItemInput("SP01", 10, 8000) });

            Assert.Equal(8000m, f.Sp01.ImportPrice);
        }

        // TC06 - BR11: điều chỉnh làm tồn âm
        [Fact]
        public void TC06_DieuChinhKho_LamTonAm_BiTuChoi()
        {
            var f = new Fixture();

            Assert.Throws<BusinessRuleException>(() => f.Inventory.AdjustStock(
                "DC01", "SP01", -26, AdjustmentReason.Lost, "Thất thoát"));

            Assert.Equal(25, f.Sp01.StockQuantity);
            Assert.Empty(f.Adjustments.Items);
            Assert.True(f.Uow.RolledBack);
        }

        // TC07 - BR12: Thu ngân không được điều chỉnh kho
        [Fact]
        public void TC07_DieuChinhKho_ThuNgan_BiTuChoi()
        {
            var f = new Fixture(EmployeeRole.Cashier);

            Assert.Throws<PermissionDeniedException>(() => f.Inventory.AdjustStock(
                "DC02", "SP01", -1, AdjustmentReason.Damaged, "Vỡ chai"));

            Assert.Equal(25, f.Sp01.StockQuantity);
        }

        // TC08 - Observer: tồn giảm qua ngưỡng thì Observer nhận sự kiện
        [Fact]
        public void TC08_Observer_NhanDuocSuKienThayDoiTon()
        {
            var f = new Fixture();

            f.Inventory.AdjustStock("DC03", "SP01", -10, AdjustmentReason.Damaged, "Vỡ chai");

            var entry = Assert.Single(f.History.History);
            Assert.Contains("25 -> 15", entry);
            Assert.True(f.Sp01.IsLowStock());
        }

        // TC09 - UC07: không được hạ quyền Quản lý cuối cùng
        [Fact]
        public void TC09_HaQuyen_QuanLyCuoiCung_BiTuChoi()
        {
            var f = new Fixture();
            var m = f.User;

            Assert.Throws<BusinessRuleException>(() => f.Employee.UpdateEmployee(
                m.Id, m.FullName, m.PhoneNumber, m.Address, m.Birthday, m.Gender,
                m.Identification, EmployeeRole.Cashier, m.BaseSalary));

            Assert.Equal(EmployeeRole.Manager, m.Role);
        }

        // TC10 - BR14: chỉ tính hóa đơn đã trả, gồm cả ngày kết thúc
        [Fact]
        public void TC10_DoanhThu_ChiTinhHoaDonDaTra_GomNgayCuoi()
        {
            var f = new Fixture();
            var end = new DateTime(2026, 12, 20);
            f.Bills.Items.Add(NewBill(end.AddHours(23), paid: true));   // tính
            f.Bills.Items.Add(NewBill(end.AddHours(10), paid: false));  // chưa trả
            f.Bills.Items.Add(NewBill(end.AddDays(1), paid: true));     // ngoài kỳ

            var report = Assert.Single(f.Report.GetRevenueByDateRange(end, end));

            Assert.Equal(1, report.TotalBills);
            Assert.Equal(20000m, report.TotalRevenue);
        }

        private static Bill NewBill(DateTime at, bool paid)
        {
            var bill = new Bill("NV01", createdAt: at);
            bill.LoadItem(new BillItem("SP01", "Nước suối", 2, 10000));
            if (paid) bill.MarkAsPaid();
            return bill;
        }

        // TC11 - hạn sử dụng phải được lưu vào phiếu nhập
        [Fact]
        public void TC11_NhapKho_HanSuDung_DuocLuu()
        {
            var receipt = new StockReceipt("PN04", "NCC01", "NV01");
            var expiry = DateTime.Today.AddDays(10);

            receipt.AddItem("SP01", 5, 7000, expiry);

            Assert.Equal<DateTime?>(expiry, receipt.Details[0].ExpiryDate);
        }

        // ---------- Dữ liệu mẫu và repository giả ----------
        private class Fixture
        {
            public Employee User;
            public Product Sp01 = new Product("SP01", "893001", "Nước suối", 7000, 10000, 25, "Chai", "DM01", "NCC01");
            public FakeProducts Products = new FakeProducts();
            public FakeReceipts Receipts = new FakeReceipts();
            public FakeAdjustments Adjustments = new FakeAdjustments();
            public FakeBills Bills = new FakeBills();
            public FakeUow Uow = new FakeUow();
            public StockHistoryObserver History = new StockHistoryObserver();
            public ProductService Product;
            public InventoryService Inventory;
            public EmployeeService Employee;
            public ReportService Report;

            public Fixture(EmployeeRole role = EmployeeRole.Manager)
            {
                User = new Employee("NV01", "Người dùng test", "0901234567", "Hà Nội",
                    new DateTime(1995, 5, 15), GenderType.Male, "001095000001", role, 15000000);
                var session = new AppSessionContext();
                session.Initialize(User);

                Products.Items.Add(Sp01);
                var categories = new FakeCategories();
                var suppliers = new FakeSuppliers();
                var publisher = new StockChangePublisher();
                publisher.Subscribe(History);

                Product = new ProductService(session, Products, categories, suppliers);
                Inventory = new InventoryService(session, Uow, Products, suppliers, Receipts, Adjustments, publisher);
                Employee = new EmployeeService(session, new FakeEmployees(User));
                Report = new ReportService(session, Bills, Products, categories);
            }
        }

        private class FakeProducts : IProductRepository
        {
            public List<Product> Items = new List<Product>();
            public Product? GetById(string id) => Items.FirstOrDefault(p => p.ProductId == id);
            public Product? GetByBarcode(string code) => Items.FirstOrDefault(p => p.Barcode == code);
            public List<Product> GetAll() => Items.ToList();
            public void Add(Product p) => Items.Add(p);
            public void Update(Product p) { }
        }

        private class FakeCategories : ICategoryRepository
        {
            private readonly Category _c = new Category("DM01", "Đồ uống");
            public Category? GetById(string id) => id == _c.CategoryId ? _c : null;
            public List<Category> GetAll() => new List<Category> { _c };
            public void Add(Category c) { }
            public void Update(Category c) { }
        }

        private class FakeSuppliers : ISupplierRepository
        {
            private readonly Supplier _s = new Supplier("NCC01", "Công ty A", "0240000000", "A", "Hà Nội");
            public Supplier? GetById(string id) => id == _s.SupplierId ? _s : null;
            public List<Supplier> GetAll() => new List<Supplier> { _s };
            public void Add(Supplier s) { }
            public void Update(Supplier s) { }
        }

        private class FakeReceipts : IStockReceiptRepository
        {
            public List<StockReceipt> Items = new List<StockReceipt>();
            public void Add(StockReceipt r) => Items.Add(r);
            public List<StockReceipt> GetAll() => Items;
        }

        private class FakeAdjustments : IStockAdjustmentRepository
        {
            public List<StockAdjustment> Items = new List<StockAdjustment>();
            public void Add(StockAdjustment a) => Items.Add(a);
            public List<StockAdjustment> GetAll() => Items;
        }

        private class FakeEmployees : IEmployeeRepository
        {
            private readonly List<Employee> _items;
            public FakeEmployees(Employee e) => _items = new List<Employee> { e };
            public Employee? GetById(string id) => _items.FirstOrDefault(e => e.Id == id);
            public Employee? GetByIdentification(string v) => _items.FirstOrDefault(e => e.Identification == v);
            public Employee? GetByPhoneNumber(string v) => _items.FirstOrDefault(e => e.PhoneNumber == v);
            public List<Employee> GetAll() => _items.ToList();
            public void Add(Employee e) => _items.Add(e);
            public void Update(Employee e) { }
        }

        private class FakeBills : IBillRepository
        {
            public List<Bill> Items = new List<Bill>();
            public void InsertBillAndPayment(Bill b, Payment p) => Items.Add(b);
            public List<Bill> GetByDateRange(DateTime from, DateTime to) => Items.ToList();
            public List<Bill> GetAll() => Items.ToList();
        }

        private class FakeUow : IUnitOfWork
        {
            public bool Committed, RolledBack;
            public void BeginTransaction() { }
            public void Commit() => Committed = true;
            public void Rollback() => RolledBack = true;
            public void Dispose() { }
        }
    }
}

namespace Xunit
{
    public class FactAttribute : Attribute { }

    public static class Assert
    {
        private static Exception Fail(string m) => new Exception(m);

        public static void Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { return; }
            throw Fail($"Không ném ra {typeof(T).Name}");
        }

        public static void Equal<T>(T expected, T actual)
        {
            if (!object.Equals(expected, actual)) throw Fail($"Mong đợi {expected}, thực tế {actual}");
        }

        public static void True(bool value) { if (!value) throw Fail("Mong đợi true"); }
        public static void False(bool value) { if (value) throw Fail("Mong đợi false"); }

        public static T Single<T>(IEnumerable<T> items)
        {
            var list = items.ToList();
            if (list.Count != 1) throw Fail($"Mong đợi 1 phần tử, có {list.Count}");
            return list[0];
        }

        public static void Empty<T>(IEnumerable<T> items) { if (items.Any()) throw Fail("Mong đợi rỗng"); }

        public static void Contains(string part, string text)
        {
            if (!text.Contains(part)) throw Fail($"Không chứa '{part}'");
        }
    }
}

public static class TestRunner
{
    public static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var type = typeof(SupermarketManagementSystem.Tests.PhanHe2Tests);
        var tests = type.GetMethods()
            .Where(m => m.IsDefined(typeof(Xunit.FactAttribute), false))
            .OrderBy(m => m.Name)
            .ToList();
        int failed = 0;

        foreach (var test in tests)
        {
            try
            {
                test.Invoke(Activator.CreateInstance(type), null);
                Console.WriteLine($"PASS  {test.Name}");
            }
            catch (TargetInvocationException ex)
            {
                failed++;
                Console.WriteLine($"FAIL  {test.Name}: {ex.InnerException?.Message}");
            }
        }

        Console.WriteLine($"\nĐạt {tests.Count - failed}/{tests.Count}");
        return failed == 0 ? 0 : 1;
    }
}