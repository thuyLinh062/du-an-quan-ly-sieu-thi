using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketManagementSystem.Services
{
    public class SaleService : TransactionalService
    {
        private readonly IProductRepository _productRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IPromotionRepository _promotionRepository;
        private readonly IBillRepository _billRepository;

        public SaleService(
            ISessionContext sessionContext,
            IUnitOfWork unitOfWork,
            IProductRepository productRepository,
            ICustomerRepository customerRepository,
            IPromotionRepository promotionRepository,
            IBillRepository billRepository)
            : base(sessionContext, unitOfWork)
        {
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _customerRepository = customerRepository ?? throw new ArgumentNullException(nameof(customerRepository));
            _promotionRepository = promotionRepository ?? throw new ArgumentNullException(nameof(promotionRepository));
            _billRepository = billRepository ?? throw new ArgumentNullException(nameof(billRepository));
        }

        /// <summary>
        /// UC03 & BR05: Thêm sản phẩm vào giỏ hàng tạm thời và kiểm tra tồn kho
        /// </summary>
        public void AddItemToCart(List<CartItem> cart, string prodId, int qty)
        {
            SessionContext.RequireSeller(); // BR12

            if (cart == null)
                throw new ArgumentNullException(nameof(cart));
            if (qty <= 0)
                throw new BusinessRuleException("Số lượng mua phải lớn hơn 0.");

            Product? product = _productRepository.GetById(prodId);
            if (product == null)
                throw new BusinessRuleException("Sản phẩm không tồn tại.");

            CartItem? existingItem = cart.FirstOrDefault(x => x.Product.ProductId == prodId);
            int totalRequestedQty = qty + (existingItem?.SelectedQuantity ?? 0);

            // BR05: Chỉ cho phép bán khi IsActive == true và StockQuantity >= totalRequestedQty
            if (!product.CanSell(totalRequestedQty))
                throw new BusinessRuleException($"Sản phẩm '{product.Name}' đã ngừng bán hoặc không đủ tồn kho (Hiện còn: {product.StockQuantity}).");

            if (existingItem != null)
            {
                existingItem.ChangeQuantity(totalRequestedQty);
            }
            else
            {
                cart.Add(new CartItem(product, qty));
            }
        }

        /// <summary>
        /// UC03: Xóa sản phẩm khỏi giỏ hàng
        /// </summary>
        public void RemoveItemFromCart(List<CartItem> cart, string prodId)
        {
            SessionContext.RequireSeller(); // BR12

            if (cart == null) return;
            CartItem? item = cart.FirstOrDefault(x => x.Product.ProductId == prodId);
            if (item != null)
            {
                cart.Remove(item);
            }
        }

        /// <summary>
        /// UC03: Khởi tạo đối tượng hóa đơn nháp từ giỏ hàng hiện tại
        /// </summary>
        public Bill BuildBill(List<CartItem> cart, string? customerId = null)
        {
            SessionContext.RequireSeller(); // BR12

            if (cart == null || cart.Count == 0)
                throw new BusinessRuleException("Giỏ hàng đang trống, không thể lập hóa đơn.");

            string empId = SessionContext.CurrentEmployee?.Id
                ?? throw new PermissionDeniedException("Không xác định được nhân viên đang đăng nhập.");

            Bill bill = new Bill(empId, customerId);

            foreach (CartItem item in cart)
            {
                bill.AddItem(item);
            }

            return bill;
        }

        /// <summary>
        /// UC03, BR03 & BR04: Áp dụng mã khuyến mãi (tính trước) và điểm tích lũy (tính sau)
        /// </summary>
        public Bill ApplyDiscountAndPoints(Bill bill, string? promoCode, int usedPoints)
        {
            SessionContext.RequireSeller(); // BR12

            if (bill == null)
                throw new BusinessRuleException("Hóa đơn không hợp lệ.");

            // BR13: Từ chối mọi chỉnh sửa nếu hóa đơn đã thanh toán
            if (bill.IsPaid)
                throw new BusinessRuleException("Hóa đơn đã thanh toán là bất biến, không thể sửa đổi.");

            bill.RemovePoints();
            bill.RemovePromotion();

            // BR04: Áp dụng 1 mã khuyến mãi trước khi trừ điểm
            if (!string.IsNullOrWhiteSpace(promoCode))
            {
                Promotion? promo = _promotionRepository.GetById(promoCode.Trim());
                if (promo == null || !promo.IsValid(bill.SubTotal, DateTime.Now))
                    throw new BusinessRuleException("Mã khuyến mãi không tồn tại, đã hết hạn hoặc chưa đạt giá trị đơn tối thiểu.");

                bill.ApplyPromotion(promo, DateTime.Now);
            }

            // BR03: Quy đổi điểm tích lũy (1 điểm = 1.000 VNĐ)
            if (usedPoints > 0)
            {
                if (string.IsNullOrWhiteSpace(bill.CustomerId))
                    throw new BusinessRuleException("Khách vãng lai không thể sử dụng điểm tích lũy.");

                Customer? customer = _customerRepository.GetById(bill.CustomerId);
                if (customer == null)
                    throw new BusinessRuleException("Không tìm thấy thông tin khách hàng thành viên.");

                if (usedPoints > customer.ShoppingPoints)
                    throw new BusinessRuleException($"Số điểm sử dụng vượt quá điểm hiện có ({customer.ShoppingPoints}).");

                bill.ApplyPoints(usedPoints);
            }

            return bill;
        }

        /// <summary>
        /// UC03, BR02, BR05, BR09, BR10 & BR13: Thanh toán hóa đơn trong một Database Transaction (ACID)
        /// </summary>
        public Bill Checkout(Bill bill, Payment payment)
        {
            SessionContext.RequireSeller(); // BR12

            if (bill == null || bill.Items == null || bill.Items.Count == 0)
                throw new BusinessRuleException("Hóa đơn không có sản phẩm để thanh toán.");

            if (bill.IsPaid)
                throw new BusinessRuleException("Hóa đơn này đã được thanh toán trước đó (BR13).");

            if (payment == null || payment.AmountPaid < bill.FinalAmount)
                throw new BusinessRuleException("Số tiền khách thanh toán không đủ.");

            // Xác thực thanh toán qua Simple Factory Pattern
            IPaymentProcessor processor = PaymentProcessorFactory.CreateProcessor(payment.PaymentMethod);
            processor.ProcessPayment(bill, payment);

            // BR09: Thực thi toàn bộ quy trình trong 1 giao dịch nguyên tử ACID
            Bill savedBill = ExecuteInTransaction(() =>
            {
                // 1. Kiểm tra lại tồn kho thực tế tại thời điểm chốt đơn và trừ tồn (BR05)
                foreach (BillItem item in bill.Items)
                {
                    Product? product = _productRepository.GetById(item.ProductId);
                    if (product == null || !product.CanSell(item.Quantity))
                        throw new BusinessRuleException($"Sản phẩm '{item.ProductName}' không đủ tồn kho để thanh toán.");

                    product.DecreaseStock(item.Quantity);
                    _productRepository.Update(product);
                }

                // 2. Kiểm tra & lưu Bill (Status='Paid', IsPaid=1) + BillItem + Payment trước khi khóa BR13
                bill.SetPaymentMethod(payment.PaymentMethod);
                bill.Validate();
                _billRepository.InsertBillAndPayment(bill, payment);

                // 3. Xử lý trừ điểm đã dùng, cộng điểm mới & xét hạng cho khách thành viên (BR02, BR03, BR10)
                if (!string.IsNullOrWhiteSpace(bill.CustomerId))
                {
                    Customer? customer = _customerRepository.GetById(bill.CustomerId);
                    if (customer != null)
                    {
                        if (bill.AppliedPoints > 0)
                        {
                            customer.RedeemPoints(bill.AppliedPoints);
                        }

                        customer.EarnPointsFromBill(bill.FinalAmount);
                        _customerRepository.Update(customer);
                    }
                }

                return bill;
            });

            // Chỉ đánh dấu bất biến trên đối tượng Bill sau khi transaction đã Commit thành công (BR13)
            savedBill.MarkAsPaid();
            return savedBill;
        }
    }
}