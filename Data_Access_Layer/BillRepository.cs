using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class BillRepository : BaseRepository, IBillRepository
    {
        public BillRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public void InsertBillAndPayment(Bill bill, Payment payment)
        {
            ArgumentNullException.ThrowIfNull(bill);
            ArgumentNullException.ThrowIfNull(payment);

            if (bill.BillId != 0)
                throw new InvalidOperationException("Hóa đơn đã có mã trong CSDL.");
            if (payment.BillId != 0)
                throw new InvalidOperationException("Giao dịch thanh toán đã gắn với hóa đơn khác.");

            bill.Validate();

            const string sqlBill = @"
                INSERT INTO bill (
                    CustomerID, EmployeeID, PromotionID,
                    SubTotal, DiscountAmount, AppliedPoints, FinalAmount,
                    Status, IsPaid, CreatedAt
                ) VALUES (
                    @customerId, @employeeId, @promotionId,
                    @subTotal, @discountAmount, @appliedPoints, @finalAmount,
                    @status, @isPaid, @createdAt
                );
                SELECT LAST_INSERT_ID();";

            const string sqlBillItem = @"
                INSERT INTO billitem (
                    BillID, ProductID, ProductName, Quantity, UnitPrice
                ) VALUES (
                    @billId, @productId, @productName, @quantity, @unitPrice
                );
                SELECT LAST_INSERT_ID();";

            const string sqlPayment = @"
                INSERT INTO payment (
                    PaymentID, BillID, AmountPaid, ChangeAmount, PaymentMethod, PaymentDate
                ) VALUES (
                    @paymentId, @billId, @amountPaid, @changeAmount, @paymentMethod, @paymentDate
                );";

            ExecuteInTransaction((conn, tx) =>
            {
                int billId;
                using (var cmdBill = new MySqlCommand(sqlBill, conn, tx))
                {
                    cmdBill.Parameters.AddWithValue("@customerId",
                        string.IsNullOrWhiteSpace(bill.CustomerId) ? DBNull.Value : bill.CustomerId.Trim());
                    cmdBill.Parameters.AddWithValue("@employeeId", bill.EmployeeId.Trim());
                    cmdBill.Parameters.AddWithValue("@promotionId",
                        string.IsNullOrWhiteSpace(bill.PromotionId) ? DBNull.Value : bill.PromotionId.Trim());
                    cmdBill.Parameters.AddWithValue("@subTotal", bill.SubTotal);
                    cmdBill.Parameters.AddWithValue("@discountAmount", bill.DiscountAmount);
                    cmdBill.Parameters.AddWithValue("@appliedPoints", bill.AppliedPoints);
                    cmdBill.Parameters.AddWithValue("@finalAmount", bill.FinalAmount);
                    cmdBill.Parameters.AddWithValue("@status", "Paid");
                    cmdBill.Parameters.AddWithValue("@isPaid", 1);
                    cmdBill.Parameters.AddWithValue("@createdAt", bill.CreatedAt);

                    billId = Convert.ToInt32(cmdBill.ExecuteScalar());
                }

                bill.AssignId(billId);
                payment.AssignBill(billId);

                foreach (var item in bill.Items)
                {
                    int itemId;
                    using (var cmdItem = new MySqlCommand(sqlBillItem, conn, tx))
                    {
                        cmdItem.Parameters.AddWithValue("@billId", billId);
                        cmdItem.Parameters.AddWithValue("@productId", item.ProductId);
                        cmdItem.Parameters.AddWithValue("@productName", item.ProductName);
                        cmdItem.Parameters.AddWithValue("@quantity", item.Quantity);
                        cmdItem.Parameters.AddWithValue("@unitPrice", item.UnitPrice);

                        itemId = Convert.ToInt32(cmdItem.ExecuteScalar());
                    }

                    if (item.BillItemId == 0)
                        item.AssignId(itemId);
                }

                using (var cmdPayment = new MySqlCommand(sqlPayment, conn, tx))
                {
                    cmdPayment.Parameters.AddWithValue("@paymentId", payment.PaymentId);
                    cmdPayment.Parameters.AddWithValue("@billId", billId);
                    cmdPayment.Parameters.AddWithValue("@amountPaid", payment.AmountPaid);
                    cmdPayment.Parameters.AddWithValue("@changeAmount", payment.ChangeAmount);
                    cmdPayment.Parameters.AddWithValue("@paymentMethod", payment.PaymentMethod.ToString());
                    cmdPayment.Parameters.AddWithValue("@paymentDate", payment.PaymentDate);

                    cmdPayment.ExecuteNonQuery();
                }
            });
        }

        public List<Bill> GetByDateRange(DateTime startDate, DateTime endDate)
        {
            return GetBillsInternal(
                "WHERE b.CreatedAt >= @start AND b.CreatedAt < @endExclusive",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@start", startDate.Date);
                    cmd.Parameters.AddWithValue("@endExclusive", endDate.Date.AddDays(1));
                });
        }

        public List<Bill> GetAll()
        {
            return GetBillsInternal(string.Empty, null);
        }

        private List<Bill> GetBillsInternal(string whereClause, Action<MySqlCommand>? bindParams)
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                string sqlBills = $@"
                    SELECT b.BillID, b.CustomerID, b.EmployeeID, b.PromotionID,
                           b.DiscountAmount, b.AppliedPoints, b.IsPaid, b.CreatedAt,
                           p.PaymentMethod
                    FROM bill b
                    LEFT JOIN payment p ON b.BillID = p.BillID
                    {whereClause}
                    ORDER BY b.CreatedAt DESC, b.BillID DESC;";

                var bills = new List<Bill>();
                var billMap = new Dictionary<int, Bill>();
                var restoreInfo = new Dictionary<int, (string? PromoId, decimal Discount, int Points, bool IsPaid)>();

                using (var cmd = new MySqlCommand(sqlBills, conn, tx))
                {
                    bindParams?.Invoke(cmd);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        int billId = reader.GetInt32(reader.GetOrdinal("BillID"));
                        if (billMap.ContainsKey(billId))
                            continue;

                        int custIdx = reader.GetOrdinal("CustomerID");
                        string? customerId = reader.IsDBNull(custIdx) ? null : reader.GetString(custIdx);

                        string employeeId = reader.GetString(reader.GetOrdinal("EmployeeID"));

                        int promoIdx = reader.GetOrdinal("PromotionID");
                        string? promotionId = reader.IsDBNull(promoIdx) ? null : reader.GetString(promoIdx);

                        int discountIdx = reader.GetOrdinal("DiscountAmount");
                        decimal discountAmount = reader.IsDBNull(discountIdx) ? 0m : reader.GetDecimal(discountIdx);

                        int pointsIdx = reader.GetOrdinal("AppliedPoints");
                        int appliedPoints = reader.IsDBNull(pointsIdx) ? 0 : reader.GetInt32(pointsIdx);

                        int paidIdx = reader.GetOrdinal("IsPaid");
                        bool isPaid = !reader.IsDBNull(paidIdx) && reader.GetBoolean(paidIdx);

                        int createdIdx = reader.GetOrdinal("CreatedAt");
                        DateTime createdAt = reader.IsDBNull(createdIdx) ? DateTime.Now : reader.GetDateTime(createdIdx);

                        int methodIdx = reader.GetOrdinal("PaymentMethod");
                        PaymentType paymentMethod = PaymentType.Cash;
                        if (!reader.IsDBNull(methodIdx)
                            && Enum.TryParse(reader.GetString(methodIdx), ignoreCase: true, out PaymentType parsed))
                        {
                            paymentMethod = parsed;
                        }

                        var bill = new Bill(employeeId, customerId, paymentMethod, createdAt, billId);
                        bills.Add(bill);
                        billMap[billId] = bill;
                        restoreInfo[billId] = (promotionId, discountAmount, appliedPoints, isPaid);
                    }
                }

                if (bills.Count == 0)
                    return bills;

                var paramNames = new List<string>(bills.Count);
                using (var cmdItems = new MySqlCommand { Connection = conn, Transaction = tx })
                {
                    for (int i = 0; i < bills.Count; i++)
                    {
                        string paramName = $"@bid{i}";
                        paramNames.Add(paramName);
                        cmdItems.Parameters.AddWithValue(paramName, bills[i].BillId);
                    }

                    cmdItems.CommandText = $@"
                        SELECT BillItemID, BillID, ProductID, ProductName, Quantity, UnitPrice
                        FROM billitem
                        WHERE BillID IN ({string.Join(", ", paramNames)})
                        ORDER BY BillItemID;";

                    using var reader = cmdItems.ExecuteReader();
                    while (reader.Read())
                    {
                        int billItemId = reader.GetInt32(reader.GetOrdinal("BillItemID"));
                        int billId = reader.GetInt32(reader.GetOrdinal("BillID"));
                        string productId = reader.GetString(reader.GetOrdinal("ProductID"));

                        int nameIdx = reader.GetOrdinal("ProductName");
                        string productName = reader.IsDBNull(nameIdx) ? string.Empty : reader.GetString(nameIdx);

                        int quantity = reader.GetInt32(reader.GetOrdinal("Quantity"));
                        decimal unitPrice = reader.GetDecimal(reader.GetOrdinal("UnitPrice"));

                        if (billMap.TryGetValue(billId, out var bill))
                        {
                            bill.LoadItem(new BillItem(productId, productName, quantity, unitPrice, billItemId, billId));
                        }
                    }
                }

                foreach (var bill in bills)
                {
                    var info = restoreInfo[bill.BillId];
                    bill.Restore(info.PromoId, info.Discount, info.Points, info.IsPaid);
                }

                return bills;
            });
        }
    }
}