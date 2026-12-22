using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketManagementSystem
{
    //Lưu thông tin về sự thay đổi số lượng tồn kho
    public sealed record StockChangedEvent(
        string ProductId,
        string ProductName,
        int OldQuantity,
        int NewQuantity,
        bool IsActive
    );

    //Giao diện
    public interface IStockObserver
    {
        void OnStockChanged(StockChangedEvent stockEvent);
    }

    //Subject
    public class StockChangePublisher
    {
        private readonly List<IStockObserver> _observers
            = new List<IStockObserver>();

        // Đăng ký Observer
        public void Subscribe(IStockObserver observer)
        {
            if (observer == null)
                throw new ArgumentNullException(nameof(observer));

            if (!_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }

        // Hủy đăng ký Observer
        public void Unsubscribe(IStockObserver observer)
        {
            if (observer == null)
                return;

            _observers.Remove(observer);
        }

        // Gửi sự kiện đến các Observer
        public void Notify(StockChangedEvent stockEvent)
        {
            if (stockEvent == null)
                throw new ArgumentNullException(nameof(stockEvent));

            // Tạo bản sao để tránh lỗi nếu danh sách Observer
            // thay đổi trong lúc đang gửi thông báo.
            foreach (var observer in _observers.ToList())
            {
                observer.OnStockChanged(stockEvent);
            }
        }
    }

    //Concrete Observer
    public class LowStockAlertObserver : IStockObserver
    {
        private readonly int _threshold;

        public LowStockAlertObserver(
            int threshold = Product.DefaultLowStockThreshold)
        {
            if (threshold < 0)
            {
                throw new ArgumentException(
                    "Ngưỡng tồn kho không được âm.");
            }

            _threshold = threshold;
        }

        public void OnStockChanged(StockChangedEvent stockEvent)
        {
            if (stockEvent == null)
                throw new ArgumentNullException(nameof(stockEvent));

            // Chỉ theo dõi sản phẩm đang hoạt động
            if (!stockEvent.IsActive)
                return;

            // Chỉ cảnh báo khi sản phẩm chuyển từ mức bình thường
            // sang mức tồn kho thấp
            if (stockEvent.OldQuantity > _threshold &&
                stockEvent.NewQuantity <= _threshold)
            {
                Console.WriteLine(
                    "===== CANH BAO TON KHO THAP =====");

                Console.WriteLine(
                    $"Ma san pham: {stockEvent.ProductId}");

                Console.WriteLine(
                    $"Ten san pham: {stockEvent.ProductName}");

                Console.WriteLine(
                    $"Ton kho cu: {stockEvent.OldQuantity}");

                Console.WriteLine(
                    $"Ton kho moi: {stockEvent.NewQuantity}");

                Console.WriteLine(
                    $"Nguong canh bao: {_threshold}");

                Console.WriteLine(
                    "=================================");
            }
        }
    }

        public class StockHistoryObserver : IStockObserver
    {
        private readonly List<string> _history = new List<string>();

        public IReadOnlyList<string> History => _history.AsReadOnly();

        public void OnStockChanged(StockChangedEvent stockEvent)
        {
            if (stockEvent == null)
                throw new ArgumentNullException(nameof(stockEvent));

            _history.Add(
                $"{DateTime.Now:dd/MM/yyyy HH:mm} | {stockEvent.ProductId} | " +
                $"{stockEvent.OldQuantity} -> {stockEvent.NewQuantity}");
        }
    }
}