using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class ProductRepository : BaseRepository, IProductRepository
    {
        private const string SelectBase = @"
            SELECT ProductID, Barcode, Name, ImportPrice, SellingPrice,
                   StockQuantity, Unit, CategoryID, SupplierID, IsActive
            FROM product";

        public ProductRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public Product? GetById(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId)) return null;

            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} WHERE ProductID = @id LIMIT 1;";
                using var cmd = new MySqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@id", productId.Trim());

                using var reader = cmd.ExecuteReader();
                return reader.Read() ? MapProduct(reader) : null;
            });
        }

        public Product? GetByBarcode(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode)) return null;

            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} WHERE Barcode = @barcode LIMIT 1;";
                using var cmd = new MySqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@barcode", barcode.Trim());

                using var reader = cmd.ExecuteReader();
                return reader.Read() ? MapProduct(reader) : null;
            });
        }

        public List<Product> GetAll()
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} ORDER BY ProductID;";
                var list = new List<Product>();

                using var cmd = new MySqlCommand(sql, conn, tx);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(MapProduct(reader));
                }
                return list;
            });
        }

        public void Add(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            const string sql = @"
                INSERT INTO product (
                    ProductID, Barcode, Name, ImportPrice, SellingPrice,
                    StockQuantity, Unit, CategoryID, SupplierID, IsActive
                ) VALUES (
                    @id, @barcode, @name, @importPrice, @sellingPrice,
                    @stockQuantity, @unit, @categoryId, @supplierId, @isActive
                );";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, product);
                cmd.ExecuteNonQuery();
            });
        }

        public void Update(Product product)
        {
            ArgumentNullException.ThrowIfNull(product);

            const string sql = @"
                UPDATE product
                SET Barcode = @barcode,
                    Name = @name,
                    ImportPrice = @importPrice,
                    SellingPrice = @sellingPrice,
                    StockQuantity = @stockQuantity,
                    Unit = @unit,
                    CategoryID = @categoryId,
                    SupplierID = @supplierId,
                    IsActive = @isActive
                WHERE ProductID = @id;";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, product);
                cmd.ExecuteNonQuery();
            });
        }

        private static void BindParameters(MySqlCommand cmd, Product product)
        {
            cmd.Parameters.AddWithValue("@id", product.ProductId);
            cmd.Parameters.AddWithValue("@barcode",
                string.IsNullOrWhiteSpace(product.Barcode) ? DBNull.Value : product.Barcode.Trim());
            cmd.Parameters.AddWithValue("@name", product.Name);
            cmd.Parameters.AddWithValue("@importPrice", product.ImportPrice);
            cmd.Parameters.AddWithValue("@sellingPrice", product.SellingPrice);
            cmd.Parameters.AddWithValue("@stockQuantity", product.StockQuantity);
            cmd.Parameters.AddWithValue("@unit", product.Unit);
            cmd.Parameters.AddWithValue("@categoryId", product.CategoryId);
            cmd.Parameters.AddWithValue("@supplierId", product.SupplierId);
            cmd.Parameters.AddWithValue("@isActive", product.IsActive ? 1 : 0);
        }

        private static Product MapProduct(MySqlDataReader reader)
        {
            string id = reader.GetString(reader.GetOrdinal("ProductID"));

            int barcodeIdx = reader.GetOrdinal("Barcode");
            string barcode = reader.IsDBNull(barcodeIdx) ? string.Empty : reader.GetString(barcodeIdx);

            string name = reader.GetString(reader.GetOrdinal("Name"));

            int importIdx = reader.GetOrdinal("ImportPrice");
            decimal importPrice = reader.IsDBNull(importIdx) ? 0m : reader.GetDecimal(importIdx);

            int sellingIdx = reader.GetOrdinal("SellingPrice");
            decimal sellingPrice = reader.IsDBNull(sellingIdx) ? 0m : reader.GetDecimal(sellingIdx);

            int stockIdx = reader.GetOrdinal("StockQuantity");
            int stockQuantity = reader.IsDBNull(stockIdx) ? 0 : reader.GetInt32(stockIdx);

            int unitIdx = reader.GetOrdinal("Unit");
            if (reader.IsDBNull(unitIdx))
                throw new InvalidOperationException($"Sản phẩm '{id}' bị thiếu Unit trong CSDL.");
            string unit = reader.GetString(unitIdx);

            int catIdx = reader.GetOrdinal("CategoryID");
            if (reader.IsDBNull(catIdx))
                throw new InvalidOperationException($"Sản phẩm '{id}' bị thiếu CategoryID trong CSDL.");
            string categoryId = reader.GetString(catIdx);

            int supIdx = reader.GetOrdinal("SupplierID");
            if (reader.IsDBNull(supIdx))
                throw new InvalidOperationException($"Sản phẩm '{id}' bị thiếu SupplierID trong CSDL.");
            string supplierId = reader.GetString(supIdx);

            int activeIdx = reader.GetOrdinal("IsActive");
            bool isActive = !reader.IsDBNull(activeIdx) && reader.GetBoolean(activeIdx);

            return new Product(
                id, barcode, name, importPrice, sellingPrice,
                stockQuantity, unit, categoryId, supplierId, isActive);
        }
    }
}