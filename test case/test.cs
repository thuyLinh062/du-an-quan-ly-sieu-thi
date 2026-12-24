using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using SupermarketManagementSystem;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem.Tests
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class FactAttribute : Attribute { }

    internal static class Program
    {
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

            int fail1 = RunSuite("PHÂN HỆ 1 (UC01–UC04)", () => new PhanHe1Tests());
            Console.WriteLine();
            int fail2 = RunSuite("PHÂN HỆ 2 (UC05–UC07)", () => new PhanHe2Tests());

            int totalFailed = fail1 + fail2;
            Console.WriteLine("\n==========================================================");
            WriteColored(
                totalFailed == 0 ? "TỔNG KẾT CHUNG: TẤT CẢ ĐẠT" : $"TỔNG KẾT CHUNG: CÓ {totalFailed} LỖI",
                totalFailed == 0 ? ConsoleColor.Green : ConsoleColor.Red);
            return totalFailed == 0 ? 0 : 1;
        }

        private static int RunSuite(string title, Func<object> factory)
        {
            Console.WriteLine($"===== CHẠY BỘ KIỂM THỬ ĐƠN VỊ - {title} =====\n");

            var testInstance = factory();
            var testMethods = testInstance.GetType()
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.GetCustomAttribute<FactAttribute>() != null)
                .OrderBy(m => m.Name)
                .ToList();

            int passed = 0;
            int failed = 0;

            foreach (var method in testMethods)
            {
                try
                {
                    method.Invoke(testInstance, null);
                    passed++;
                    WriteColored($"[PASS] {method.Name}", ConsoleColor.Green);
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    var inner = ex.InnerException ?? ex;
                    WriteColored($"[FAIL] {method.Name}", ConsoleColor.Red);
                    Console.WriteLine($"       -> {inner.GetType().Name}: {inner.Message}");
                }
                catch (Exception ex)
                {
                    failed++;
                    WriteColored($"[FAIL] {method.Name}", ConsoleColor.Red);
                    Console.WriteLine($"       -> {ex.GetType().Name}: {ex.Message}");
                }
            }

            Console.WriteLine("\n----------------------------------------------------------");
            var summaryColor = failed == 0 ? ConsoleColor.Green : ConsoleColor.Yellow;
            WriteColored($"Tổng kết {title}: Đạt {passed}/{testMethods.Count} ca kiểm thử (Lỗi: {failed})", summaryColor);
            return failed;
        }

        private static void WriteColored(string text, ConsoleColor color)
        {
            var prev = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.WriteLine(text);
            Console.ForegroundColor = prev;
        }
    }

    internal static class Assert
    {
        public static void True(bool condition, string message = "Điều kiện mong đợi là true.")
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        public static void False(bool condition, string message = "Điều kiện mong đợi là false.")
        {
            if (condition) throw new InvalidOperationException(message);
        }

        public static void Equal<T>(T expected, T actual, string message = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException(
                    $"{(string.IsNullOrEmpty(message) ? "" : message + " | ")}Mong đợi: {expected}, Thực tế: {actual}");
        }

        public static void Null(object? obj, string message = "Mong đợi giá trị null.")
        {
            if (obj != null) throw new InvalidOperationException(message);
        }

        public static void NotNull(object? obj, string message = "Mong đợi giá trị khác null.")
        {
            if (obj == null) throw new InvalidOperationException(message);
        }

        public static T Single<T>(IEnumerable<T> items, string message = "")
        {
            var list = items.ToList();
            if (list.Count != 1)
                throw new InvalidOperationException(
                    $"{(string.IsNullOrEmpty(message) ? "" : message + " | ")}Mong đợi 1 phần tử, thực tế: {list.Count}");
            return list[0];
        }

        public static void Empty<T>(IEnumerable<T> items, string message = "Mong đợi tập rỗng.")
        {
            if (items.Any()) throw new InvalidOperationException(message);
        }

        public static void Contains(string expectedSubstring, string actual, string message = "")
        {
            if (!actual.Contains(expectedSubstring, StringComparison.Ordinal))
                throw new InvalidOperationException(
                    $"{(string.IsNullOrEmpty(message) ? "" : message + " | ")}Không chứa '{expectedSubstring}' trong '{actual}'");
        }

        public static TEx Throws<TEx>(Action action, string message = "") where TEx : Exception
        {
            try
            {
                action();
            }
            catch (TEx ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"{(string.IsNullOrEmpty(message) ? "" : message + " | ")}Mong đợi {typeof(TEx).Name}, nhưng ném {ex.GetType().Name}: {ex.Message}");
            }

            throw new InvalidOperationException(
                $"{(string.IsNullOrEmpty(message) ? "" : message + " | ")}Mong đợi ném {typeof(TEx).Name}, nhưng không có ngoại lệ.");
        }
    }

    // ====================================================================
    // PHÂN HỆ 1: UC01–UC04 (TC01–TC17)
    // ====================================================================
    public class PhanHe1Tests
    {
        private static Employee MakeManager() => new(
            "NV01", "Nguyễn Quản Lý", "0900000001", "Hà Nội",
            new DateTime(1995, 1, 1), GenderType.Male, "001095000001",
            EmployeeRole.Manager, 15_000_000m, true);

        private static Employee MakeCashier(bool isWorking = true) => new(
            "NV02", "Trần Thu Ngân", "0900000002", "Hà Nội",
            new DateTime(2002, 2, 2), GenderType.Female, "001202000002",
            EmployeeRole.Cashier, 8_000_000m, isWorking);

        private static Employee MakeWarehouseStaff() => new(
            "NV03", "Lê Thủ Kho", "0900000003", "Hà Nội",
            new DateTime(2000, 3, 3), GenderType.Male, "001200000003",
            EmployeeRole.WarehouseStaff, 9_000_000m, true);

        private static Product MakeProduct(string id, string name, decimal sellPrice, int stock, bool isActive = true) => new(
            id, $"893000000{id}", name,
            sellPrice * 0.7m, sellPrice, stock, "Hộp", "DM01", "NCC01", isActive);

        private static Customer MakeCustomer(string id, string phone, int points = 0, decimal totalSpent = 0m) => new(
            id, $"Khách {id}", phone, "Hà Nội", points, totalSpent);

        private static Promotion MakePromo(
            string id, double discountPercent, decimal minOrder,
            DateTime start, DateTime end, bool isActive = true) => new(
            id, $"KM {id}", discountPercent, minOrder, start, end, isActive);

        private static TestEnv CreateEnv(Employee? loggedInUser = null)
        {
            var env = new TestEnv();
            env.EmployeeRepo.Seed(MakeManager(), MakeCashier(true), MakeWarehouseStaff());
            if (loggedInUser != null)
                env.Session.Initialize(loggedInUser);
            return env;
        }

        [Fact]
        public void TC01_Login_ThongTinHopLe_ThanhCong()
        {
            var env = CreateEnv();

            ISessionContext session = env.AuthService.Login("NV02", "001202000002");

            Assert.NotNull(session.CurrentUser);
            Assert.Equal("NV02", session.CurrentUser!.Id);
            Assert.True(env.Session.IsAuthenticated);
            Assert.Equal("NV02", env.Session.CurrentEmployee!.Id);
        }

        [Fact]
        public void TC02_Login_SaiMatKhauHoacNghiViec_BiTuChoi()
        {
            var env = CreateEnv();
            env.EmployeeRepo.Seed(new Employee(
                "NV09", "Nhân Viên Nghỉ", "0900000009", "Hà Nội",
                new DateTime(1999, 1, 1), GenderType.Female, "001199000009",
                EmployeeRole.Cashier, 7_000_000m, false));

            Assert.Throws<BusinessRuleException>(() => env.AuthService.Login("NV02", "SAI_MAT_KHAU"));
            Assert.Null(env.Session.CurrentUser, "Sai mật khẩu không được tạo phiên.");

            Assert.Throws<BusinessRuleException>(() => env.AuthService.Login("NV09", "001199000009"));
            Assert.Null(env.Session.CurrentUser, "Nhân viên nghỉ việc không được tạo phiên.");

            Assert.Throws<BusinessRuleException>(() => env.AuthService.Login("KHONGTONTAI", "001202000002"));
            Assert.Null(env.Session.CurrentUser);
        }

        [Fact]
        public void TC03_Logout_HuyPhienLamViec()
        {
            var env = CreateEnv(MakeCashier());
            Assert.True(env.Session.IsAuthenticated);

            env.AuthService.Logout();

            Assert.False(env.Session.IsAuthenticated);
            Assert.Null(env.Session.CurrentUser, "Sau Logout phiên làm việc phải rỗng.");
        }

        [Fact]
        public void TC04_CreateCustomer_TrungSDT_BiTuChoi()
        {
            var env = CreateEnv(MakeCashier());
            env.CustomerRepo.Seed(MakeCustomer("KH01", "0987654321", points: 10));

            var duplicate = MakeCustomer("KH02", "0987654321", points: 0);
            Assert.Throws<BusinessRuleException>(() => env.CustomerService.CreateCustomer(duplicate));
            Assert.Equal(1, env.CustomerRepo.Count, "Không được lưu thêm khách hàng trùng SĐT.");

            var valid = MakeCustomer("KH03", "0912345678", points: 99, totalSpent: 10_000_000m);
            Assert.True(env.CustomerService.CreateCustomer(valid));
            var saved = env.CustomerRepo.GetById("KH03");
            Assert.NotNull(saved);
            Assert.Equal(0, saved!.ShoppingPoints);
            Assert.Equal(0m, saved.TotalSpent);
            Assert.Equal(CustomerTier.Standard, saved.Tier);
        }

        [Fact]
        public void TC05_AdjustPoints_ThuNgan_BiTuChoi()
        {
            var env = CreateEnv(MakeCashier());
            var kh = MakeCustomer("KH01", "0987654321", points: 50);
            env.CustomerRepo.Seed(kh);

            Assert.Throws<PermissionDeniedException>(() => env.CustomerService.AdjustPoints("KH01", 10));
            Assert.Equal(50, kh.ShoppingPoints, "Thu ngân không được thay đổi điểm.");

            env.Session.Initialize(MakeManager());
            Assert.True(env.CustomerService.AdjustPoints("KH01", 10));
            Assert.Equal(60, kh.ShoppingPoints);
            Assert.Throws<BusinessRuleException>(() => env.CustomerService.AdjustPoints("KH01", -100));
            Assert.Equal(60, kh.ShoppingPoints);
        }

        [Fact]
        public void TC06_AddItemToCart_NgungBanHoacVuotTon_BiTuChoi()
        {
            var env = CreateEnv(MakeCashier());
            var spNgungBan = MakeProduct("SP06", "Ngừng bán", 20_000m, 10, isActive: false);
            var spTonThap = MakeProduct("SP05", "Tồn ít", 30_000m, 5, isActive: true);
            env.ProductRepo.Seed(spNgungBan, spTonThap);

            var cart = new List<CartItem>();
            Assert.Throws<BusinessRuleException>(() => env.SaleService.AddItemToCart(cart, "SP06", 1));
            Assert.Throws<BusinessRuleException>(() => env.SaleService.AddItemToCart(cart, "SP05", 6));
            Assert.Equal(0, cart.Count, "Giỏ hàng phải giữ nguyên rỗng.");

            env.SaleService.AddItemToCart(cart, "SP05", 3);
            Assert.Throws<BusinessRuleException>(() => env.SaleService.AddItemToCart(cart, "SP05", 3));
            Assert.Equal(3, cart[0].SelectedQuantity);
            Assert.Equal(5, spTonThap.StockQuantity, "Tồn kho chưa được trừ trước khi Checkout.");
        }

        [Fact]
        public void TC07_ApplyDiscount_KhuyenMaiHopLe_TinhTruocDiem()
        {
            var env = CreateEnv(MakeCashier());
            var sp = MakeProduct("SP01", "Hàng A", 200_000m, 10);
            var kh = MakeCustomer("KH01", "0987654321", points: 50);
            var km = MakePromo("KM10", 10, 100_000m, DateTime.Now.AddDays(-1), DateTime.Now.AddDays(10));
            env.ProductRepo.Seed(sp);
            env.CustomerRepo.Seed(kh);
            env.PromotionRepo.Seed(km);

            var cart = new List<CartItem>();
            env.SaleService.AddItemToCart(cart, "SP01", 1);
            var bill = env.SaleService.BuildBill(cart, "KH01");

            env.SaleService.ApplyDiscountAndPoints(bill, "KM10", 20);

            Assert.Equal("KM10", bill.PromotionId);
            Assert.Equal(200_000m, bill.SubTotal);
            Assert.Equal(20_000m, bill.DiscountAmount, "KM phải tính trên SubTotal trước khi trừ điểm.");
            Assert.Equal(20, bill.AppliedPoints);
            Assert.Equal(20_000m, bill.PointDiscount);
            Assert.Equal(160_000m, bill.FinalAmount);
        }

        [Fact]
        public void TC08_ApplyPromotion_HetHanHoacChuaDatMin_BiTuChoi()
        {
            var env = CreateEnv(MakeCashier());
            var sp80k = MakeProduct("SP01", "Hàng 80k", 80_000m, 10);
            var sp200k = MakeProduct("SP02", "Hàng 200k", 200_000m, 10);
            var kmHetHan = MakePromo("KMOLD", 10, 100_000m, DateTime.Now.AddDays(-10), DateTime.Now.AddDays(-1));
            var kmTat = MakePromo("KMOFF", 10, 100_000m, DateTime.Now.AddDays(-1), DateTime.Now.AddDays(10), isActive: false);
            var km10 = MakePromo("KM10", 10, 100_000m, DateTime.Now.AddDays(-1), DateTime.Now.AddDays(10));
            env.ProductRepo.Seed(sp80k, sp200k);
            env.PromotionRepo.Seed(kmHetHan, kmTat, km10);

            var cart200 = new List<CartItem>();
            env.SaleService.AddItemToCart(cart200, "SP02", 1);
            var bill200 = env.SaleService.BuildBill(cart200, null);
            Assert.Throws<BusinessRuleException>(() => env.SaleService.ApplyDiscountAndPoints(bill200, "KMOLD", 0));
            Assert.Throws<BusinessRuleException>(() => env.SaleService.ApplyDiscountAndPoints(bill200, "KMOFF", 0));
            Assert.Equal(0m, bill200.DiscountAmount);

            var cart80 = new List<CartItem>();
            env.SaleService.AddItemToCart(cart80, "SP01", 1);
            var bill80 = env.SaleService.BuildBill(cart80, null);
            Assert.Throws<BusinessRuleException>(() => env.SaleService.ApplyDiscountAndPoints(bill80, "KM10", 0));
            Assert.Equal(0m, bill80.DiscountAmount);
        }

        [Fact]
        public void TC09_ApplyPoints_KhongHopLe_BiTuChoi()
        {
            var env = CreateEnv(MakeCashier());
            var sp = MakeProduct("SP01", "Hàng 30k", 30_000m, 10);
            var kh = MakeCustomer("KH01", "0987654321", points: 50);
            env.ProductRepo.Seed(sp);
            env.CustomerRepo.Seed(kh);

            var cart = new List<CartItem>();
            env.SaleService.AddItemToCart(cart, "SP01", 1);
            var bill = env.SaleService.BuildBill(cart, "KH01");

            Assert.Throws<ArgumentException>(() => bill.ApplyPoints(-5));
            Assert.Throws<BusinessRuleException>(() => env.SaleService.ApplyDiscountAndPoints(bill, null, 60));
            Assert.Throws<InvalidOperationException>(() => env.SaleService.ApplyDiscountAndPoints(bill, null, 35));

            var walkInBill = env.SaleService.BuildBill(cart, null);
            Assert.Throws<BusinessRuleException>(() => env.SaleService.ApplyDiscountAndPoints(walkInBill, null, 5));

            Assert.Equal(50, kh.ShoppingPoints, "Điểm của khách không được bị trừ.");
        }

        [Fact]
        public void TC10_Checkout_CongDiemKhachThanhVien_KhongCongVangLai()
        {
            var env = CreateEnv(MakeCashier());
            var sp = MakeProduct("SP01", "Hàng 250k", 250_000m, 10);
            var kh = MakeCustomer("KH01", "0987654321", points: 10, totalSpent: 0m);
            env.ProductRepo.Seed(sp);
            env.CustomerRepo.Seed(kh);

            var cart1 = new List<CartItem>();
            env.SaleService.AddItemToCart(cart1, "SP01", 1);
            var bill1 = env.SaleService.BuildBill(cart1, "KH01");
            var pay1 = new Payment("PAY01", bill1.BillId, 300_000m, bill1.FinalAmount, PaymentType.Cash);
            env.SaleService.Checkout(bill1, pay1);

            Assert.Equal(12, kh.ShoppingPoints, "10 + floor(250k / 100k) = 12 điểm.");
            Assert.Equal(250_000m, kh.TotalSpent);
            Assert.Equal(9, sp.StockQuantity);

            var cart2 = new List<CartItem>();
            env.SaleService.AddItemToCart(cart2, "SP01", 1);
            var bill2 = env.SaleService.BuildBill(cart2, null);
            var pay2 = new Payment("PAY02", bill2.BillId, 250_000m, bill2.FinalAmount, PaymentType.Cash);
            env.SaleService.Checkout(bill2, pay2);

            Assert.Equal(12, kh.ShoppingPoints, "Khách vãng lai không làm thay đổi điểm thành viên.");
            Assert.Equal(8, sp.StockQuantity);
            Assert.Equal(2, env.BillRepo.Count);
        }

        [Fact]
        public void TC11_Checkout_TuDongNangHangThanhVien()
        {
            var env = CreateEnv(MakeCashier());
            var sp = MakeProduct("SP01", "Hàng 250k", 250_000m, 5);
            var kh = MakeCustomer("KH01", "0987654321", points: 0, totalSpent: 4_800_000m);
            env.ProductRepo.Seed(sp);
            env.CustomerRepo.Seed(kh);

            var cart = new List<CartItem>();
            env.SaleService.AddItemToCart(cart, "SP01", 1);
            var bill = env.SaleService.BuildBill(cart, "KH01");
            var pay = new Payment("PAY01", bill.BillId, 250_000m, bill.FinalAmount, PaymentType.Cash);
            env.SaleService.Checkout(bill, pay);

            Assert.Equal(5_050_000m, kh.TotalSpent);
            Assert.Equal(CustomerTier.Silver, kh.Tier);

            kh.AddSpending(15_000_000m);
            Assert.Equal(CustomerTier.Gold, kh.Tier);

            kh.AddSpending(30_000_000m);
            Assert.Equal(CustomerTier.VIP, kh.Tier);
        }

        [Fact]
        public void TC12_Checkout_TienMatVaChuyenKhoanQR()
        {
            var env = CreateEnv(MakeCashier());
            var sp = MakeProduct("SP01", "Hàng 160k", 160_000m, 10);
            env.ProductRepo.Seed(sp);

            var c1 = new List<CartItem>();
            env.SaleService.AddItemToCart(c1, "SP01", 1);
            var b1 = env.SaleService.BuildBill(c1, null);
            Assert.Throws<ArgumentException>(() =>
                new Payment("PAY_SHORT", b1.BillId, 150_000m, b1.FinalAmount, PaymentType.Cash));

            var pCash = new Payment("PAY_CASH", b1.BillId, 200_000m, b1.FinalAmount, PaymentType.Cash);
            env.SaleService.Checkout(b1, pCash);
            Assert.Equal(40_000m, pCash.ChangeAmount);
            Assert.True(b1.IsPaid);

            var c2 = new List<CartItem>();
            env.SaleService.AddItemToCart(c2, "SP01", 1);
            var b2 = env.SaleService.BuildBill(c2, null);
            var pQrSai = new Payment("PAY_QR_SAI", b2.BillId, 200_000m, b2.FinalAmount, PaymentType.QRTransfer);
            Assert.Throws<BusinessRuleException>(() => env.SaleService.Checkout(b2, pQrSai));
            var pQrDung = new Payment("PAY_QR", b2.BillId, 160_000m, b2.FinalAmount, PaymentType.QRTransfer);
            env.SaleService.Checkout(b2, pQrDung);
            Assert.Equal(0m, pQrDung.ChangeAmount);

            var c3 = new List<CartItem>();
            env.SaleService.AddItemToCart(c3, "SP01", 1);
            var b3 = env.SaleService.BuildBill(c3, null);
            var pCardSai = new Payment("PAY_CARD_SAI", b3.BillId, 200_000m, b3.FinalAmount, PaymentType.Card);
            Assert.Throws<BusinessRuleException>(() => env.SaleService.Checkout(b3, pCardSai));
            var pCardDung = new Payment("PAY_CARD", b3.BillId, 160_000m, b3.FinalAmount, PaymentType.Card);
            env.SaleService.Checkout(b3, pCardDung);
            Assert.Equal(0m, pCardDung.ChangeAmount);
        }

        [Fact]
        public void TC13_Checkout_LoiDB_RollbackTransaction()
        {
            var env = CreateEnv(MakeCashier());
            var sp = MakeProduct("SP01", "Hàng 200k", 200_000m, 10);
            var kh = MakeCustomer("KH01", "0987654321", points: 10, totalSpent: 100_000m);
            env.ProductRepo.Seed(sp);
            env.CustomerRepo.Seed(kh);
            env.BillRepo.ThrowOnInsert = true;

            var cart = new List<CartItem>();
            env.SaleService.AddItemToCart(cart, "SP01", 2);
            var bill = env.SaleService.BuildBill(cart, "KH01");
            var pay = new Payment("PAY_ERR", bill.BillId, 400_000m, bill.FinalAmount, PaymentType.Cash);

            Assert.Throws<InvalidOperationException>(() => env.SaleService.Checkout(bill, pay));
            Assert.Equal(1, env.Uow.RollbackCount, "Phải gọi Rollback() khi gặp lỗi DB.");
            Assert.Equal(0, env.Uow.CommitCount, "Không được gọi Commit() khi gặp lỗi DB.");
            Assert.Equal(0, env.BillRepo.Count, "Không được lưu hóa đơn khi giao dịch lỗi.");
            Assert.False(bill.IsPaid, "Chỉ đánh dấu IsPaid sau khi Commit thành công.");
            Assert.Equal(10, kh.ShoppingPoints, "Điểm khách phải giữ nguyên sau Rollback.");
            Assert.Equal(100_000m, kh.TotalSpent, "TotalSpent phải giữ nguyên sau Rollback.");
        }

        [Fact]
        public void TC14_BillDaThanhToan_BatBien()
        {
            var env = CreateEnv(MakeCashier());
            var sp = MakeProduct("SP01", "Hàng 100k", 100_000m, 10);
            env.ProductRepo.Seed(sp);

            var cart = new List<CartItem>();
            env.SaleService.AddItemToCart(cart, "SP01", 1);
            var bill = env.SaleService.BuildBill(cart, null);
            var pay = new Payment("PAY01", bill.BillId, 100_000m, bill.FinalAmount, PaymentType.Cash);
            env.SaleService.Checkout(bill, pay);

            Assert.True(bill.IsPaid, "Hóa đơn sau Checkout phải ở trạng thái IsPaid == true.");
            Assert.Throws<InvalidOperationException>(() => bill.AddItem(new CartItem(sp, 1)));
            Assert.Throws<InvalidOperationException>(() => bill.ApplyPoints(5));
            Assert.Throws<InvalidOperationException>(() => bill.SetCustomer("KH01"));
            Assert.Throws<InvalidOperationException>(() => bill.SetPaymentMethod(PaymentType.Card));
            Assert.Throws<BusinessRuleException>(() => env.SaleService.ApplyDiscountAndPoints(bill, null, 5));
            Assert.Throws<BusinessRuleException>(() =>
                env.SaleService.Checkout(bill, new Payment("PAY_DUP", bill.BillId, 100_000m, bill.FinalAmount, PaymentType.Cash)));
        }

        [Fact]
        public void TC15_Promotion_DuLieuSaiVaQuyenThuNgan()
        {
            var env = CreateEnv(MakeManager());

            Assert.Throws<ArgumentException>(() =>
                MakePromo("KMSAI1", 10, 100_000m, DateTime.Now.AddDays(5), DateTime.Now.AddDays(1)));
            Assert.Throws<ArgumentException>(() =>
                MakePromo("KMSAI2", -10, 100_000m, DateTime.Now, DateTime.Now.AddDays(5)));
            Assert.Throws<ArgumentException>(() =>
                MakePromo("KMSAI3", 150, 100_000m, DateTime.Now, DateTime.Now.AddDays(5)));

            var validPromo = MakePromo("KM10", 10, 100_000m, DateTime.Now, DateTime.Now.AddDays(5));
            Assert.True(env.PromotionService.CreatePromotion(validPromo));
            var dupPromo = MakePromo("km10", 15, 100_000m, DateTime.Now, DateTime.Now.AddDays(5));
            Assert.Throws<BusinessRuleException>(() => env.PromotionService.CreatePromotion(dupPromo));
            Assert.True(env.PromotionService.DeactivatePromotion("KM10"));
            Assert.False(env.PromotionRepo.GetById("KM10")!.IsActive);

            env.Session.Initialize(MakeCashier());
            var cashPromo = MakePromo("KMTN", 10, 100_000m, DateTime.Now, DateTime.Now.AddDays(5));
            Assert.Throws<PermissionDeniedException>(() => env.PromotionService.CreatePromotion(cashPromo));
            Assert.Throws<PermissionDeniedException>(() => env.PromotionService.UpdatePromotion(validPromo));
            Assert.Throws<PermissionDeniedException>(() => env.PromotionService.ActivatePromotion("KM10"));
            Assert.Throws<PermissionDeniedException>(() => env.PromotionService.DeactivatePromotion("KM10"));
        }

        [Fact]
        public void TC16_SaleService_NhanVienKho_BiTuChoi()
        {
            var env = CreateEnv(MakeWarehouseStaff());
            var sp = MakeProduct("SP01", "Hàng 100k", 100_000m, 10);
            env.ProductRepo.Seed(sp);

            var cart = new List<CartItem>();
            Assert.Throws<PermissionDeniedException>(() => env.SaleService.AddItemToCart(cart, "SP01", 1));
            Assert.Throws<PermissionDeniedException>(() => env.SaleService.BuildBill(cart, null));

            var bill = new Bill("NV03", null);
            var pay = new Payment("PAY01", bill.BillId, 100_000m, 100_000m, PaymentType.Cash);
            Assert.Throws<PermissionDeniedException>(() => env.SaleService.Checkout(bill, pay));
        }

        [Fact]
        public void TC17_Strategy_CappedPercentage_GioiHanTranGiamGia()
        {
            var promo = MakePromo("KM10", 10, 100_000m, DateTime.Now.AddDays(-1), DateTime.Now.AddDays(5));

            IPromotionDiscountStrategy capped = new CappedPercentageDiscountStrategy(maxDiscountAmount: 100_000m);
            Assert.Equal(100_000m, capped.CalculateDiscount(1_500_000m, promo));
            Assert.Equal(50_000m, capped.CalculateDiscount(500_000m, promo));

            IPromotionDiscountStrategy pct = new PercentageDiscountStrategy();
            Assert.Equal(20_000m, pct.CalculateDiscount(200_000m, promo));
        }
    }

    // ====================================================================
    // PHÂN HỆ 2: UC05–UC07 (TC01–TC11)
    // ====================================================================
    public class PhanHe2Tests
    {
        [Fact]
        public void TC01_AddProduct_TrungBarcode_BiTuChoi()
        {
            var f = new Fixture();

            Assert.Throws<BusinessRuleException>(() => f.Product.AddProduct(
                "SP02", "893001", "Nước ngọt", 7000, 10000, 10, "Lon", "DM01", "NCC01"));

            Assert.Single(f.Products.Items);
        }

        [Fact]
        public void TC02_AddProduct_GiaBanThapHonGiaNhap_BiTuChoi()
        {
            var f = new Fixture();

            Assert.Throws<BusinessRuleException>(() => f.Product.AddProduct(
                "SP02", "893002", "Nước ngọt", 10000, 9000, 10, "Lon", "DM01", "NCC01"));

            Assert.Single(f.Products.Items);
        }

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

        [Fact]
        public void TC05_NhapKho_GiaNhapMoi_CapNhatGiaVon()
        {
            var f = new Fixture();

            f.Inventory.CreateStockReceipt("PN03", "NCC01",
                new[] { new StockReceiptItemInput("SP01", 10, 8000) });

            Assert.Equal(8000m, f.Sp01.ImportPrice);
        }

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

        [Fact]
        public void TC07_DieuChinhKho_ThuNgan_BiTuChoi()
        {
            var f = new Fixture(EmployeeRole.Cashier);

            Assert.Throws<PermissionDeniedException>(() => f.Inventory.AdjustStock(
                "DC02", "SP01", -1, AdjustmentReason.Damaged, "Vỡ chai"));

            Assert.Equal(25, f.Sp01.StockQuantity);
        }

        [Fact]
        public void TC08_Observer_NhanDuocSuKienThayDoiTon()
        {
            var f = new Fixture();

            f.Inventory.AdjustStock("DC03", "SP01", -10, AdjustmentReason.Damaged, "Vỡ chai");

            var entry = Assert.Single(f.History.History);
            Assert.Contains("25 -> 15", entry);
            Assert.True(f.Sp01.IsLowStock());
        }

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

        [Fact]
        public void TC10_DoanhThu_ChiTinhHoaDonDaTra_GomNgayCuoi()
        {
            var f = new Fixture();
            var end = new DateTime(2026, 12, 20);
            f.Bills.Items.Add(NewBill(end.AddHours(23), paid: true));
            f.Bills.Items.Add(NewBill(end.AddHours(10), paid: false));
            f.Bills.Items.Add(NewBill(end.AddDays(1), paid: true));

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

        [Fact]
        public void TC11_NhapKho_HanSuDung_DuocLuu()
        {
            var receipt = new StockReceipt("PN04", "NCC01", "NV01");
            var expiry = DateTime.Today.AddDays(10);

            receipt.AddItem("SP01", 5, 7000, expiry);

            Assert.Equal<DateTime?>(expiry, receipt.Details[0].ExpiryDate);
        }

        private sealed class Fixture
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

        private sealed class FakeProducts : IProductRepository
        {
            public List<Product> Items = new List<Product>();
            public Product? GetById(string id) => Items.FirstOrDefault(p => p.ProductId == id);
            public Product? GetByBarcode(string code) => Items.FirstOrDefault(p => p.Barcode == code);
            public List<Product> GetAll() => Items.ToList();
            public void Add(Product p) => Items.Add(p);
            public void Update(Product p) { }
        }

        private sealed class FakeCategories : ICategoryRepository
        {
            private readonly Category _c = new Category("DM01", "Đồ uống");
            public Category? GetById(string id) => id == _c.CategoryId ? _c : null;
            public List<Category> GetAll() => new List<Category> { _c };
            public void Add(Category c) { }
            public void Update(Category c) { }
        }

        private sealed class FakeSuppliers : ISupplierRepository
        {
            private readonly Supplier _s = new Supplier("NCC01", "Công ty A", "0240000000", "A", "Hà Nội");
            public Supplier? GetById(string id) => id == _s.SupplierId ? _s : null;
            public List<Supplier> GetAll() => new List<Supplier> { _s };
            public void Add(Supplier s) { }
            public void Update(Supplier s) { }
        }

        private sealed class FakeReceipts : IStockReceiptRepository
        {
            public List<StockReceipt> Items = new List<StockReceipt>();
            public void Add(StockReceipt r) => Items.Add(r);
            public List<StockReceipt> GetAll() => Items;
        }

        private sealed class FakeAdjustments : IStockAdjustmentRepository
        {
            public List<StockAdjustment> Items = new List<StockAdjustment>();
            public void Add(StockAdjustment a) => Items.Add(a);
            public List<StockAdjustment> GetAll() => Items;
        }

        private sealed class FakeEmployees : IEmployeeRepository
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

        private sealed class FakeBills : IBillRepository
        {
            public List<Bill> Items = new List<Bill>();
            public void InsertBillAndPayment(Bill b, Payment p) => Items.Add(b);
            public List<Bill> GetByDateRange(DateTime from, DateTime to) => Items.ToList();
            public List<Bill> GetAll() => Items.ToList();
        }

        private sealed class FakeUow : IUnitOfWork
        {
            public bool Committed, RolledBack;
            public void BeginTransaction() { }
            public void Commit() => Committed = true;
            public void Rollback() => RolledBack = true;
            public void Dispose() { }
        }
    }

    // ====================================================================
    // MÔI TRƯỜNG & FAKE REPOSITORY DÙNG CHO PHÂN HỆ 1
    // ====================================================================
    internal sealed class TestEnv
    {
        public AppSessionContext Session { get; } = new();
        public FakeUnitOfWork Uow { get; } = new();
        public FakeEmployeeRepo EmployeeRepo { get; } = new();
        public FakeCustomerRepo CustomerRepo { get; } = new();
        public FakeProductRepo ProductRepo { get; } = new();
        public FakePromotionRepo PromotionRepo { get; } = new();
        public FakeBillRepo BillRepo { get; } = new();

        public AuthService AuthService { get; }
        public CustomerService CustomerService { get; }
        public PromotionService PromotionService { get; }
        public SaleService SaleService { get; }

        public TestEnv()
        {
            AuthService = new AuthService(Session, EmployeeRepo);
            CustomerService = new CustomerService(Session, CustomerRepo);
            PromotionService = new PromotionService(Session, PromotionRepo);
            SaleService = new SaleService(Session, Uow, ProductRepo, CustomerRepo, PromotionRepo, BillRepo);
        }
    }

    internal sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int BeginCount { get; private set; }
        public int CommitCount { get; private set; }
        public int RollbackCount { get; private set; }
        public bool IsInTransaction { get; private set; }

        public void BeginTransaction() { BeginCount++; IsInTransaction = true; }
        public void Commit() { CommitCount++; IsInTransaction = false; }
        public void Rollback() { RollbackCount++; IsInTransaction = false; }
        public void Dispose() { }
    }

    internal sealed class FakeEmployeeRepo : IEmployeeRepository
    {
        private readonly List<Employee> _items = new();
        public void Seed(params Employee[] emps) => _items.AddRange(emps);
        public Employee? GetById(string employeeId) => _items.FirstOrDefault(e => e.Id == employeeId);
        public Employee? GetByIdentification(string identification) => _items.FirstOrDefault(e => e.Identification == identification);
        public Employee? GetByPhoneNumber(string phoneNumber) => _items.FirstOrDefault(e => e.PhoneNumber == phoneNumber);
        public List<Employee> GetAll() => _items.ToList();
        public void Add(Employee employee) => _items.Add(employee);
        public void Update(Employee employee)
        {
            int idx = _items.FindIndex(e => e.Id == employee.Id);
            if (idx >= 0) _items[idx] = employee;
        }
    }

    internal sealed class FakeCustomerRepo : ICustomerRepository
    {
        private readonly List<Customer> _items = new();
        public int Count => _items.Count;
        public void Seed(params Customer[] customers) => _items.AddRange(customers);
        public Customer? GetById(string customerId) => _items.FirstOrDefault(c => c.Id == customerId);
        public Customer? GetByPhoneNumber(string phoneNumber) => _items.FirstOrDefault(c => c.PhoneNumber == phoneNumber);
        public List<Customer> GetAll() => _items.ToList();
        public void Add(Customer customer) => _items.Add(customer);
        public void Update(Customer customer)
        {
            int idx = _items.FindIndex(c => c.Id == customer.Id);
            if (idx >= 0) _items[idx] = customer;
        }
    }

    internal sealed class FakeProductRepo : IProductRepository
    {
        private readonly List<Product> _items = new();
        public void Seed(params Product[] products) => _items.AddRange(products);
        public Product? GetById(string productId) => _items.FirstOrDefault(p => p.ProductId == productId);
        public Product? GetByBarcode(string barcode) => _items.FirstOrDefault(p => p.Barcode == barcode);
        public List<Product> GetAll() => _items.ToList();
        public void Add(Product product) => _items.Add(product);
        public void Update(Product product)
        {
            int idx = _items.FindIndex(p => p.ProductId == product.ProductId);
            if (idx >= 0) _items[idx] = product;
        }
    }

    internal sealed class FakePromotionRepo : IPromotionRepository
    {
        private readonly List<Promotion> _items = new();
        public void Seed(params Promotion[] promos) => _items.AddRange(promos);
        public Promotion? GetById(string promotionId) =>
            _items.FirstOrDefault(p => string.Equals(p.PromotionId, promotionId, StringComparison.OrdinalIgnoreCase));
        public List<Promotion> GetAll() => _items.ToList();
        public void Add(Promotion promotion) => _items.Add(promotion);
        public void Update(Promotion promotion)
        {
            int idx = _items.FindIndex(p => string.Equals(p.PromotionId, promotion.PromotionId, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0) _items[idx] = promotion;
        }
    }

    internal sealed class FakeBillRepo : IBillRepository
    {
        private readonly List<Bill> _items = new();
        private readonly List<Payment> _payments = new();
        public bool ThrowOnInsert { get; set; }
        public int Count => _items.Count;
        public IReadOnlyList<Payment> Payments => _payments;
        public void InsertBillAndPayment(Bill bill, Payment payment)
        {
            if (ThrowOnInsert) throw new InvalidOperationException("Giả lập lỗi DB khi lưu hóa đơn.");
            _items.Add(bill);
            _payments.Add(payment);
        }
        public List<Bill> GetByDateRange(DateTime startDate, DateTime endDate) =>
            _items.Where(b => b.CreatedAt.Date >= startDate.Date && b.CreatedAt.Date <= endDate.Date).ToList();
        public List<Bill> GetAll() => _items.ToList();
    }
}
