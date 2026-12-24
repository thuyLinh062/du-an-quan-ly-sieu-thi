using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class StockReceiptRepository : BaseRepository, IStockReceiptRepository
    {
        public StockReceiptRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public void Add(StockReceipt receipt)
        {
            ArgumentNullException.ThrowIfNull(receipt);
            receipt.Validate();

            const string sqlReceipt = @"
                INSERT INTO stockreceipt (ReceiptID, SupplierID, EmployeeID, ImportDate, TotalCost, Note)
                VALUES (@receiptId, @supplierId, @employeeId, @importDate, @totalCost, @note);";

            const string sqlItem = @"
                INSERT INTO stockreceiptitem (ReceiptID, ProductID, Quantity, ImportUnitPrice, ExpiryDate)
                VALUES (@receiptId, @productId, @quantity, @importUnitPrice, @expiryDate);
                SELECT LAST_INSERT_ID();";

            ExecuteInTransaction((conn, tx) =>
            {
                using (var cmd = new MySqlCommand(sqlReceipt, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@receiptId", receipt.ReceiptId);
                    cmd.Parameters.AddWithValue("@supplierId", receipt.SupplierId);
                    cmd.Parameters.AddWithValue("@employeeId", receipt.EmployeeId);
                    cmd.Parameters.AddWithValue("@importDate", receipt.ImportDate);
                    cmd.Parameters.AddWithValue("@totalCost", receipt.TotalCost);
                    cmd.Parameters.AddWithValue("@note",
                        string.IsNullOrWhiteSpace(receipt.Note) ? DBNull.Value : receipt.Note.Trim());
                    cmd.ExecuteNonQuery();
                }

                foreach (var item in receipt.Details)
                {
                    int newItemId;
                    using (var cmdItem = new MySqlCommand(sqlItem, conn, tx))
                    {
                        cmdItem.Parameters.AddWithValue("@receiptId", receipt.ReceiptId);
                        cmdItem.Parameters.AddWithValue("@productId", item.ProductId);
                        cmdItem.Parameters.AddWithValue("@quantity", item.Quantity);
                        cmdItem.Parameters.AddWithValue("@importUnitPrice", item.ImportUnitPrice);
                        cmdItem.Parameters.AddWithValue("@expiryDate",
                            item.ExpiryDate.HasValue ? item.ExpiryDate.Value : DBNull.Value);

                        newItemId = Convert.ToInt32(cmdItem.ExecuteScalar());
                    }

                    if (item.ReceiptItemId == 0)
                        item.AssignId(newItemId);
                }
            });
        }

        public List<StockReceipt> GetAll()
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                const string sqlReceipts = @"
                    SELECT ReceiptID, SupplierID, EmployeeID, ImportDate, Note
                    FROM stockreceipt
                    ORDER BY ImportDate DESC, ReceiptID DESC;";

                var receipts = new List<StockReceipt>();
                var receiptMap = new Dictionary<string, StockReceipt>(StringComparer.OrdinalIgnoreCase);

                using (var cmd = new MySqlCommand(sqlReceipts, conn, tx))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string receiptId = reader.GetString(reader.GetOrdinal("ReceiptID"));
                        string supplierId = reader.GetString(reader.GetOrdinal("SupplierID"));
                        string employeeId = reader.GetString(reader.GetOrdinal("EmployeeID"));

                        int dateIdx = reader.GetOrdinal("ImportDate");
                        DateTime importDate = reader.IsDBNull(dateIdx) ? DateTime.Now : reader.GetDateTime(dateIdx);

                        int noteIdx = reader.GetOrdinal("Note");
                        string note = reader.IsDBNull(noteIdx) ? string.Empty : reader.GetString(noteIdx);

                        var receipt = new StockReceipt(receiptId, supplierId, employeeId, importDate, note);
                        receipts.Add(receipt);
                        receiptMap[receiptId] = receipt;
                    }
                }

                if (receipts.Count == 0)
                    return receipts;

                var paramNames = new List<string>(receipts.Count);
                using (var cmdItems = new MySqlCommand { Connection = conn, Transaction = tx })
                {
                    for (int i = 0; i < receipts.Count; i++)
                    {
                        string paramName = $"@rid{i}";
                        paramNames.Add(paramName);
                        cmdItems.Parameters.AddWithValue(paramName, receipts[i].ReceiptId);
                    }

                    cmdItems.CommandText = $@"
                        SELECT ReceiptItemID, ReceiptID, ProductID, Quantity, ImportUnitPrice, ExpiryDate
                        FROM stockreceiptitem
                        WHERE ReceiptID IN ({string.Join(", ", paramNames)})
                        ORDER BY ReceiptItemID;";

                    using var reader = cmdItems.ExecuteReader();
                    while (reader.Read())
                    {
                        int itemId = reader.GetInt32(reader.GetOrdinal("ReceiptItemID"));
                        string receiptId = reader.GetString(reader.GetOrdinal("ReceiptID"));
                        string productId = reader.GetString(reader.GetOrdinal("ProductID"));
                        int quantity = reader.GetInt32(reader.GetOrdinal("Quantity"));

                        int priceIdx = reader.GetOrdinal("ImportUnitPrice");
                        decimal importPrice = reader.IsDBNull(priceIdx) ? 0m : reader.GetDecimal(priceIdx);

                        int expIdx = reader.GetOrdinal("ExpiryDate");
                        DateTime? expiryDate = reader.IsDBNull(expIdx) ? null : reader.GetDateTime(expIdx);

                        if (receiptMap.TryGetValue(receiptId, out var receipt))
                        {
                            // Tránh văng lỗi nếu dữ liệu cũ trong DB có hạn sử dụng trước ngày nhập
                            DateTime? safeExpiry = expiryDate.HasValue && expiryDate.Value.Date >= receipt.ImportDate.Date
                                ? expiryDate
                                : null;

                            receipt.AddItem(productId, quantity, importPrice, safeExpiry);
                            var added = receipt.Details[receipt.Details.Count - 1];
                            if (added.ReceiptItemId == 0)
                                added.AssignId(itemId);
                        }
                    }
                }

                return receipts;
            });
        }
    }
}