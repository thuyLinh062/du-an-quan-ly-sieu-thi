using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class CategoryRepository : BaseRepository, ICategoryRepository
    {
        private const string SelectBase = @"
            SELECT CategoryID, Name, Description, IsActive
            FROM category";

        public CategoryRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public Category? GetById(string categoryId)
        {
            if (string.IsNullOrWhiteSpace(categoryId)) return null;

            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} WHERE CategoryID = @id LIMIT 1;";
                using var cmd = new MySqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@id", categoryId.Trim());

                using var reader = cmd.ExecuteReader();
                return reader.Read() ? MapCategory(reader) : null;
            });
        }

        public List<Category> GetAll()
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} ORDER BY CategoryID;";
                var list = new List<Category>();

                using var cmd = new MySqlCommand(sql, conn, tx);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(MapCategory(reader));
                }
                return list;
            });
        }

        public void Add(Category category)
        {
            ArgumentNullException.ThrowIfNull(category);

            const string sql = @"
                INSERT INTO category (CategoryID, Name, Description, IsActive)
                VALUES (@id, @name, @description, @isActive);";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, category);
                cmd.ExecuteNonQuery();
            });
        }

        public void Update(Category category)
        {
            ArgumentNullException.ThrowIfNull(category);

            const string sql = @"
                UPDATE category
                SET Name = @name,
                    Description = @description,
                    IsActive = @isActive
                WHERE CategoryID = @id;";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, category);
                cmd.ExecuteNonQuery();
            });
        }

        private static void BindParameters(MySqlCommand cmd, Category category)
        {
            cmd.Parameters.AddWithValue("@id", category.CategoryId);
            cmd.Parameters.AddWithValue("@name", category.Name);
            cmd.Parameters.AddWithValue("@description",
                string.IsNullOrWhiteSpace(category.Description) ? DBNull.Value : category.Description.Trim());
            cmd.Parameters.AddWithValue("@isActive", category.IsActive ? 1 : 0);
        }

        private static Category MapCategory(MySqlDataReader reader)
        {
            string id = reader.GetString(reader.GetOrdinal("CategoryID"));
            string name = reader.GetString(reader.GetOrdinal("Name"));

            int descIdx = reader.GetOrdinal("Description");
            string description = reader.IsDBNull(descIdx) ? string.Empty : reader.GetString(descIdx);

            int activeIdx = reader.GetOrdinal("IsActive");
            bool isActive = !reader.IsDBNull(activeIdx) && reader.GetBoolean(activeIdx);

            return new Category(id, name, description, isActive);
        }
    }
}