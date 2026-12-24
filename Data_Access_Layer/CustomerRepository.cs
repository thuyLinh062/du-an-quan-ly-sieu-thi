using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class CustomerRepository : BaseRepository, ICustomerRepository
    {
        private const string SelectBase = @"
            SELECT c.CustomerID, p.FullName, p.PhoneNumber, p.Address,
                   c.ShoppingPoints, c.TotalSpent, c.Tier
            FROM customer c
            INNER JOIN person p ON c.CustomerID = p.PersonID";

        public CustomerRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
            : base(connectionString, unitOfWork)
        {
        }

        public Customer? GetById(string customerId)
        {
            if (string.IsNullOrWhiteSpace(customerId)) return null;

            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} WHERE c.CustomerID = @id LIMIT 1;";
                using var cmd = new MySqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@id", customerId.Trim());

                using var reader = cmd.ExecuteReader();
                return reader.Read() ? MapCustomer(reader) : null;
            });
        }

        public Customer? GetByPhoneNumber(string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber)) return null;

            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} WHERE p.PhoneNumber = @phone LIMIT 1;";
                using var cmd = new MySqlCommand(sql, conn, tx);
                cmd.Parameters.AddWithValue("@phone", phoneNumber.Trim());

                using var reader = cmd.ExecuteReader();
                return reader.Read() ? MapCustomer(reader) : null;
            });
        }

        public List<Customer> GetAll()
        {
            return ExecuteWithConnection((conn, tx) =>
            {
                string sql = $"{SelectBase} ORDER BY c.CustomerID;";
                var list = new List<Customer>();

                using var cmd = new MySqlCommand(sql, conn, tx);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(MapCustomer(reader));
                }
                return list;
            });
        }

        public void Add(Customer customer)
        {
            ArgumentNullException.ThrowIfNull(customer);

            const string sqlPerson = @"
                INSERT INTO person (PersonID, FullName, PhoneNumber, Address)
                VALUES (@id, @fullName, @phone, @address);";

            const string sqlCustomer = @"
                INSERT INTO customer (CustomerID, ShoppingPoints, TotalSpent, Tier)
                VALUES (@id, @points, @totalSpent, @tier);";

            ExecuteInTransaction((conn, tx) =>
            {
                using (var cmdPerson = new MySqlCommand(sqlPerson, conn, tx))
                {
                    BindPersonParameters(cmdPerson, customer);
                    cmdPerson.ExecuteNonQuery();
                }

                using (var cmdCustomer = new MySqlCommand(sqlCustomer, conn, tx))
                {
                    BindCustomerParameters(cmdCustomer, customer);
                    cmdCustomer.ExecuteNonQuery();
                }
            });
        }

        public void Update(Customer customer)
        {
            ArgumentNullException.ThrowIfNull(customer);

            const string sqlPerson = @"
                UPDATE person
                SET FullName = @fullName,
                    PhoneNumber = @phone,
                    Address = @address
                WHERE PersonID = @id;";

            const string sqlCustomer = @"
                UPDATE customer
                SET ShoppingPoints = @points,
                    TotalSpent = @totalSpent,
                    Tier = @tier
                WHERE CustomerID = @id;";

            ExecuteInTransaction((conn, tx) =>
            {
                using (var cmdPerson = new MySqlCommand(sqlPerson, conn, tx))
                {
                    BindPersonParameters(cmdPerson, customer);
                    cmdPerson.ExecuteNonQuery();
                }

                using (var cmdCustomer = new MySqlCommand(sqlCustomer, conn, tx))
                {
                    BindCustomerParameters(cmdCustomer, customer);
                    cmdCustomer.ExecuteNonQuery();
                }
            });
        }

        private static void BindPersonParameters(MySqlCommand cmd, Customer customer)
        {
            cmd.Parameters.AddWithValue("@id", customer.Id);
            cmd.Parameters.AddWithValue("@fullName", customer.FullName);
            cmd.Parameters.AddWithValue("@phone", customer.PhoneNumber);
            cmd.Parameters.AddWithValue("@address", customer.Address);
        }

        private static void BindCustomerParameters(MySqlCommand cmd, Customer customer)
        {
            cmd.Parameters.AddWithValue("@id", customer.Id);
            cmd.Parameters.AddWithValue("@points", customer.ShoppingPoints);
            cmd.Parameters.AddWithValue("@totalSpent", customer.TotalSpent);
            cmd.Parameters.AddWithValue("@tier", customer.Tier.ToString());
        }

        private static Customer MapCustomer(MySqlDataReader reader)
        {
            string id = reader.GetString(reader.GetOrdinal("CustomerID"));
            string fullName = reader.GetString(reader.GetOrdinal("FullName"));
            string phoneNumber = reader.GetString(reader.GetOrdinal("PhoneNumber"));

            int addrIdx = reader.GetOrdinal("Address");
            string address = reader.IsDBNull(addrIdx) ? string.Empty : reader.GetString(addrIdx);

            int pointsIdx = reader.GetOrdinal("ShoppingPoints");
            int shoppingPoints = reader.IsDBNull(pointsIdx) ? 0 : reader.GetInt32(pointsIdx);

            int spentIdx = reader.GetOrdinal("TotalSpent");
            decimal totalSpent = reader.IsDBNull(spentIdx) ? 0m : reader.GetDecimal(spentIdx);

            return new Customer(id, fullName, phoneNumber, address, shoppingPoints, totalSpent);
        }
    }
}