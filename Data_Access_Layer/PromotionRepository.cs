using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class PromotionRepository : BaseRepository, IPromotionRepository
    {
        private const string SelectBase = @"
            SELECT PromotionID, Name, DiscountPercent, MinOrderAmount,
                   StartDate, EndDate, IsActive
            FROM promotion";

        public PromotionRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public Promotion? GetById(string promotionId)
        {
            if (string.IsNullOrWhiteSpace(promotionId)) return null;

            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} WHERE PromotionID = @id LIMIT 1;";
                using var cmd = new MySqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@id", promotionId.Trim());

                using var reader = cmd.ExecuteReader();
                return reader.Read() ? MapPromotion(reader) : null;
            });
        }

        public List<Promotion> GetAll()
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} ORDER BY PromotionID;";
                var list = new List<Promotion>();

                using var cmd = new MySqlCommand(sql, conn, tx);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(MapPromotion(reader));
                }
                return list;
            });
        }

        public void Add(Promotion promotion)
        {
            ArgumentNullException.ThrowIfNull(promotion);

            const string sql = @"
                INSERT INTO promotion (
                    PromotionID, Name, DiscountPercent, MinOrderAmount,
                    StartDate, EndDate, IsActive
                ) VALUES (
                    @id, @name, @discountPercent, @minOrderAmount,
                    @startDate, @endDate, @isActive
                );";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, promotion);
                cmd.ExecuteNonQuery();
            });
        }

        public void Update(Promotion promotion)
        {
            ArgumentNullException.ThrowIfNull(promotion);

            const string sql = @"
                UPDATE promotion
                SET Name = @name,
                    DiscountPercent = @discountPercent,
                    MinOrderAmount = @minOrderAmount,
                    StartDate = @startDate,
                    EndDate = @endDate,
                    IsActive = @isActive
                WHERE PromotionID = @id;";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, promotion);
                cmd.ExecuteNonQuery();
            });
        }

        private static void BindParameters(MySqlCommand cmd, Promotion promo)
        {
            cmd.Parameters.AddWithValue("@id", promo.PromotionId);
            cmd.Parameters.AddWithValue("@name", promo.Name);
            cmd.Parameters.AddWithValue("@discountPercent", promo.DiscountPercent);
            cmd.Parameters.AddWithValue("@minOrderAmount", promo.MinOrderAmount);
            cmd.Parameters.AddWithValue("@startDate", promo.StartDate);
            cmd.Parameters.AddWithValue("@endDate", promo.EndDate);
            cmd.Parameters.AddWithValue("@isActive", promo.IsActive ? 1 : 0);
        }

        private static Promotion MapPromotion(MySqlDataReader reader)
        {
            string id = reader.GetString(reader.GetOrdinal("PromotionID"));
            string name = reader.GetString(reader.GetOrdinal("Name"));

            int discountIdx = reader.GetOrdinal("DiscountPercent");
            double discountPercent = reader.IsDBNull(discountIdx) ? 0d : reader.GetDouble(discountIdx);

            int minAmountIdx = reader.GetOrdinal("MinOrderAmount");
            decimal minOrderAmount = reader.IsDBNull(minAmountIdx) ? 0m : reader.GetDecimal(minAmountIdx);

            int startIdx = reader.GetOrdinal("StartDate");
            if (reader.IsDBNull(startIdx))
                throw new InvalidOperationException($"Khuyến mãi '{id}' bị thiếu StartDate trong CSDL.");
            DateTime startDate = reader.GetDateTime(startIdx);

            int endIdx = reader.GetOrdinal("EndDate");
            if (reader.IsDBNull(endIdx))
                throw new InvalidOperationException($"Khuyến mãi '{id}' bị thiếu EndDate trong CSDL.");
            DateTime endDate = reader.GetDateTime(endIdx);

            int activeIdx = reader.GetOrdinal("IsActive");
            bool isActive = !reader.IsDBNull(activeIdx) && reader.GetBoolean(activeIdx);

            return new Promotion(id, name, discountPercent, minOrderAmount, startDate, endDate, isActive);
        }
    }
}