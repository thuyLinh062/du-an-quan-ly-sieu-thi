using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class StockAdjustmentRepository : BaseRepository, IStockAdjustmentRepository
    {
        public StockAdjustmentRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public void Add(StockAdjustment adjustment)
        {
            ArgumentNullException.ThrowIfNull(adjustment);
            adjustment.Validate();

            const string sqlGetCurrentStock = @"
                SELECT StockQuantity FROM product WHERE ProductID = @productId LIMIT 1;";

            const string sqlHeader = @"
                INSERT INTO stockadjustment (AdjustmentID, EmployeeID, AdjustmentDate, Reason, Note)
                VALUES (@adjustmentId, @employeeId, @adjustmentDate, @reason, @note);";

            const string sqlItem = @"
                INSERT INTO stockadjustmentitem (
                    AdjustmentID, ProductID, SystemQuantity, ActualQuantity, Difference
                ) VALUES (
                    @adjustmentId, @productId, @systemQuantity, @actualQuantity, @difference
                );";

            ExecuteInTransaction((conn, tx) =>
            {
                // InventoryService.AdjustStock cập nhật product.StockQuantity trước khi gọi Add,
                // nên giá trị đọc được lúc này là ActualQuantity (sau điều chỉnh).
                int actualQuantity;
                using (var cmdStock = new MySqlCommand(sqlGetCurrentStock, conn, tx))
                {
                    cmdStock.Parameters.AddWithValue("@productId", adjustment.ProductId);
                    object? result = cmdStock.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                        throw new InvalidOperationException($"Không tìm thấy sản phẩm '{adjustment.ProductId}'.");
                    actualQuantity = Convert.ToInt32(result);
                }

                int difference = adjustment.QuantityChange;
                int systemQuantity = actualQuantity - difference;

                using (var cmdHeader = new MySqlCommand(sqlHeader, conn, tx))
                {
                    cmdHeader.Parameters.AddWithValue("@adjustmentId", adjustment.AdjustmentId);
                    cmdHeader.Parameters.AddWithValue("@employeeId", adjustment.EmployeeId);
                    cmdHeader.Parameters.AddWithValue("@adjustmentDate", adjustment.AdjustedAt);
                    cmdHeader.Parameters.AddWithValue("@reason", adjustment.Reason.ToString());
                    cmdHeader.Parameters.AddWithValue("@note", adjustment.Note);
                    cmdHeader.ExecuteNonQuery();
                }

                using (var cmdItem = new MySqlCommand(sqlItem, conn, tx))
                {
                    cmdItem.Parameters.AddWithValue("@adjustmentId", adjustment.AdjustmentId);
                    cmdItem.Parameters.AddWithValue("@productId", adjustment.ProductId);
                    cmdItem.Parameters.AddWithValue("@systemQuantity", systemQuantity);
                    cmdItem.Parameters.AddWithValue("@actualQuantity", actualQuantity);
                    cmdItem.Parameters.AddWithValue("@difference", difference);
                    cmdItem.ExecuteNonQuery();
                }
            });
        }

        public List<StockAdjustment> GetAll()
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                const string sql = @"
                    SELECT a.AdjustmentID, a.EmployeeID, a.AdjustmentDate, a.Reason, a.Note,
                           i.ProductID, i.Difference
                    FROM stockadjustment a
                    INNER JOIN stockadjustmentitem i ON a.AdjustmentID = i.AdjustmentID
                    ORDER BY a.AdjustmentDate DESC, a.AdjustmentID DESC;";

                var list = new List<StockAdjustment>();

                using var cmd = new MySqlCommand(sql, conn, tx);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    string adjustmentId = reader.GetString(reader.GetOrdinal("AdjustmentID"));
                    string employeeId = reader.GetString(reader.GetOrdinal("EmployeeID"));
                    string productId = reader.GetString(reader.GetOrdinal("ProductID"));

                    int dateIdx = reader.GetOrdinal("AdjustmentDate");
                    DateTime adjustedAt = reader.IsDBNull(dateIdx) ? DateTime.Now : reader.GetDateTime(dateIdx);

                    int diffIdx = reader.GetOrdinal("Difference");
                    int difference = reader.IsDBNull(diffIdx) ? 0 : reader.GetInt32(diffIdx);

                    int reasonIdx = reader.GetOrdinal("Reason");
                    AdjustmentReason reason = AdjustmentReason.Correction;
                    if (!reader.IsDBNull(reasonIdx)
                        && Enum.TryParse(reader.GetString(reasonIdx), ignoreCase: true, out AdjustmentReason parsed))
                    {
                        reason = parsed;
                    }

                    int noteIdx = reader.GetOrdinal("Note");
                    string note = reader.IsDBNull(noteIdx) ? string.Empty : reader.GetString(noteIdx);

                    list.Add(new StockAdjustment(
                        adjustmentId, productId, employeeId, difference, reason, note, adjustedAt));
                }

                return list;
            });
        }
    }
}