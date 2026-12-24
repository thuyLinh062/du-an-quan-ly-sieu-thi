using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class SupplierRepository : BaseRepository, ISupplierRepository
    {
        private const string SelectBase = @"
            SELECT SupplierID, CompanyName, Hotline, ContactPerson, Address, IsActive
            FROM supplier";

        public SupplierRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public Supplier? GetById(string supplierId)
        {
            if (string.IsNullOrWhiteSpace(supplierId)) return null;

            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} WHERE SupplierID = @id LIMIT 1;";
                using var cmd = new MySqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@id", supplierId.Trim());

                using var reader = cmd.ExecuteReader();
                return reader.Read() ? MapSupplier(reader) : null;
            });
        }

        public List<Supplier> GetAll()
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} ORDER BY SupplierID;";
                var list = new List<Supplier>();

                using var cmd = new MySqlCommand(sql, conn, tx);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(MapSupplier(reader));
                }
                return list;
            });
        }

        public void Add(Supplier supplier)
        {
            ArgumentNullException.ThrowIfNull(supplier);

            const string sql = @"
                INSERT INTO supplier (SupplierID, CompanyName, Hotline, ContactPerson, Address, IsActive)
                VALUES (@id, @companyName, @hotline, @contactPerson, @address, @isActive);";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, supplier);
                cmd.ExecuteNonQuery();
            });
        }

        public void Update(Supplier supplier)
        {
            ArgumentNullException.ThrowIfNull(supplier);

            const string sql = @"
                UPDATE supplier
                SET CompanyName = @companyName,
                    Hotline = @hotline,
                    ContactPerson = @contactPerson,
                    Address = @address,
                    IsActive = @isActive
                WHERE SupplierID = @id;";

            ExecuteWithConnection((conn, tx) =>
            {
                using var cmd = new MySqlCommand(sql, conn, tx);
                BindParameters(cmd, supplier);
                cmd.ExecuteNonQuery();
            });
        }

        private static void BindParameters(MySqlCommand cmd, Supplier supplier)
        {
            cmd.Parameters.AddWithValue("@id", supplier.SupplierId);
            cmd.Parameters.AddWithValue("@companyName", supplier.CompanyName);
            cmd.Parameters.AddWithValue("@hotline",
                string.IsNullOrWhiteSpace(supplier.Hotline) ? DBNull.Value : supplier.Hotline.Trim());
            cmd.Parameters.AddWithValue("@contactPerson",
                string.IsNullOrWhiteSpace(supplier.ContactPerson) ? DBNull.Value : supplier.ContactPerson.Trim());
            cmd.Parameters.AddWithValue("@address",
                string.IsNullOrWhiteSpace(supplier.Address) ? DBNull.Value : supplier.Address.Trim());
            cmd.Parameters.AddWithValue("@isActive", supplier.IsActive ? 1 : 0);
        }

        private static Supplier MapSupplier(MySqlDataReader reader)
        {
            string id = reader.GetString(reader.GetOrdinal("SupplierID"));
            string companyName = reader.GetString(reader.GetOrdinal("CompanyName"));

            int hotlineIdx = reader.GetOrdinal("Hotline");
            string hotline = reader.IsDBNull(hotlineIdx) ? string.Empty : reader.GetString(hotlineIdx);

            int contactIdx = reader.GetOrdinal("ContactPerson");
            string contactPerson = reader.IsDBNull(contactIdx) ? string.Empty : reader.GetString(contactIdx);

            int addrIdx = reader.GetOrdinal("Address");
            string address = reader.IsDBNull(addrIdx) ? string.Empty : reader.GetString(addrIdx);

            int activeIdx = reader.GetOrdinal("IsActive");
            bool isActive = !reader.IsDBNull(activeIdx) && reader.GetBoolean(activeIdx);

            return new Supplier(id, companyName, hotline, contactPerson, address, isActive);
        }
    }
}