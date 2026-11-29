using System;

namespace SupermarketManagementSystem
{
    // 1. Product Interface: Quy định hợp đồng xử lý thanh toán chung
    public interface IPaymentProcessor
    {
        void ProcessPayment(Bill bill, Payment payment);
    }

    // 2. Concrete Product 1: Thanh toán bằng tiền mặt
    public class CashPaymentProcessor : IPaymentProcessor
    {
        public void ProcessPayment(Bill bill, Payment payment)
        {
            if (payment.AmountPaid < bill.FinalAmount)
            {
                throw new BusinessRuleException("Số tiền mặt khách đưa không đủ để thanh toán hóa đơn.");
            }

            payment.ChangeAmount = payment.AmountPaid - bill.FinalAmount;
        }
    }

    // 3. Concrete Product 2: Thanh toán chuyển khoản QR
    public class QRPaymentProcessor : IPaymentProcessor
    {
        public void ProcessPayment(Bill bill, Payment payment)
        {
            if (payment.AmountPaid != bill.FinalAmount)
            {
                throw new BusinessRuleException("Số tiền chuyển khoản QR phải khớp chính xác với tổng tiền hóa đơn.");
            }

            payment.ChangeAmount = 0;
        }
    }

    // 4. Concrete Product 3: Thanh toán qua thẻ POS
    public class CardPaymentProcessor : IPaymentProcessor
    {
        public void ProcessPayment(Bill bill, Payment payment)
        {
            if (payment.AmountPaid != bill.FinalAmount)
            {
                throw new BusinessRuleException("Số tiền thanh toán qua thẻ phải khớp chính xác với tổng tiền hóa đơn.");
            }

            payment.ChangeAmount = 0;
        }
    }

    // 5. Concrete Product (Mở rộng - Tiêu chí 12): Thanh toán qua Ví điện tử
    public class EWalletPaymentProcessor : IPaymentProcessor
    {
        public void ProcessPayment(Bill bill, Payment payment)
        {
            if (payment.AmountPaid != bill.FinalAmount)
            {
                throw new BusinessRuleException("Số tiền thanh toán qua Ví điện tử không khớp giá trị hóa đơn.");
            }

            payment.ChangeAmount = 0;
        }
    }

    // 6. Simple Factory: Tập trung hóa việc khởi tạo bộ xử lý theo PaymentType
    public static class PaymentProcessorFactory
    {
        public static IPaymentProcessor CreateProcessor(PaymentType method)
        {
            return method switch
            {
                PaymentType.Cash => new CashPaymentProcessor(),
                PaymentType.QRTransfer => new QRPaymentProcessor(),
                PaymentType.Card => new CardPaymentProcessor(),
                _ => throw new BusinessRuleException("Phương thức thanh toán không được hỗ trợ.")
            };
        }
    }
}
