using System;

namespace SupermarketManagementSystem
{
    // 1. Strategy Interface: Quy định phương thức tính giảm giá chung
    public interface IPromotionDiscountStrategy
    {
        decimal CalculateDiscount(decimal subTotal, Promotion promotion);
    }

    // 2. Concrete Strategy (Mặc định): Giảm giá trực tiếp theo % giá trị hóa đơn (BR04)
    public class PercentageDiscountStrategy : IPromotionDiscountStrategy
    {
        public decimal CalculateDiscount(decimal subTotal, Promotion promotion)
        {
            if (promotion == null || !promotion.IsValid(subTotal, DateTime.Now))
            {
                throw new BusinessRuleException(
                    "Mã khuyến mãi không hợp lệ, đã hết hạn hoặc chưa đạt giá trị đơn hàng tối thiểu.");
            }

            decimal discount = Math.Round(subTotal * (decimal)promotion.DiscountPercent / 100m, 0);
            return discount > subTotal ? subTotal : discount;
        }
    }

    // 3. Concrete Strategy (Mở rộng - Tiêu chí 12): Giảm theo % có trần tối đa (VD: giảm 10% tối đa 100.000 VNĐ)
    public class CappedPercentageDiscountStrategy : IPromotionDiscountStrategy
    {
        private readonly decimal _maxDiscountAmount;

        public CappedPercentageDiscountStrategy(decimal maxDiscountAmount)
        {
            if (maxDiscountAmount <= 0)
            {
                throw new BusinessRuleException("Mức giảm tối đa phải lớn hơn 0.");
            }
            _maxDiscountAmount = maxDiscountAmount;
        }

        public decimal CalculateDiscount(decimal subTotal, Promotion promotion)
        {
            if (promotion == null || !promotion.IsValid(subTotal, DateTime.Now))
            {
                throw new BusinessRuleException(
                    "Mã khuyến mãi không hợp lệ, đã hết hạn hoặc chưa đạt giá trị đơn hàng tối thiểu.");
            }

            decimal rawDiscount = Math.Round(subTotal * (decimal)promotion.DiscountPercent / 100m, 0);
            decimal cappedDiscount = rawDiscount > _maxDiscountAmount ? _maxDiscountAmount : rawDiscount;
            return cappedDiscount > subTotal ? subTotal : cappedDiscount;
        }
    }
}
