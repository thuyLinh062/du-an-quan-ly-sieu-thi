using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class EmployeeRepository : BaseRepository, IEmployeeRepository
    {
        // Giả định bảng person có các cột: PersonID, FullName, PhoneNumber, Address
        private const string SelectBase = @"
            SELECT e.EmployeeID, p.FullName, p.PhoneNumber, p.Address,
                   e.Birthday, e.Gender, e.Identification, e.Role, e.BaseSalary, e.IsWorking
            FROM employee e
            INNER JOIN person p ON e.EmployeeID = p.PersonID";

        public EmployeeRepository(string connectionString) : base(connectionString)
        {
        }

        public Employee? GetById(string employeeId)
        {
            if (string.IsNullOrWhiteSpace(employeeId)) return null;

            string sql = $"{SelectBase} WHERE e.EmployeeID = @id LIMIT 1;";
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", employeeId.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapEmployee(reader) : null;
        }

        public Employee? GetByIdentification(string identification)
        {
            if (string.IsNullOrWhiteSpace(identification)) return null;

            string sql = $"{SelectBase} WHERE e.Identification = @identification LIMIT 1;";
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@identification", identification.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapEmployee(reader) : null;
        }

        public Employee? GetByPhoneNumber(string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber)) return null;

            string sql = $"{SelectBase} WHERE p.PhoneNumber = @phone LIMIT 1;";
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@phone", phoneNumber.Trim());

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapEmployee(reader) : null;
        }

        public List<Employee> GetAll()
        {
            string sql = $"{SelectBase} ORDER BY e.EmployeeID;";
            var list = new List<Employee>();

            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(MapEmployee(reader));
            }
            return list;
        }

        public void Add(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);

            const string sqlPerson = @"
                INSERT INTO person (PersonID, FullName, PhoneNumber, Address)
                VALUES (@id, @fullName, @phone, @address);";

            const string sqlEmployee = @"
                INSERT INTO employee (
                    EmployeeID, Birthday, Gender, Identification, Role, BaseSalary, IsWorking
                ) VALUES (
                    @id, @birthday, @gender, @identification, @role, @baseSalary, @isWorking
                );";

            using var conn = CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                using (var cmdPerson = new MySqlCommand(sqlPerson, conn, tx))
                {
                    BindPersonParameters(cmdPerson, employee);
                    cmdPerson.ExecuteNonQuery();
                }

                using (var cmdEmp = new MySqlCommand(sqlEmployee, conn, tx))
                {
                    BindEmployeeParameters(cmdEmp, employee);
                    cmdEmp.ExecuteNonQuery();
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public void Update(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);

            const string sqlPerson = @"
                UPDATE person
                SET FullName = @fullName,
                    PhoneNumber = @phone,
                    Address = @address
                WHERE PersonID = @id;";

            const string sqlEmployee = @"
                UPDATE employee
                SET Birthday = @birthday,
                    Gender = @gender,
                    Identification = @identification,
                    Role = @role,
                    BaseSalary = @baseSalary,
                    IsWorking = @isWorking
                WHERE EmployeeID = @id;";

            using var conn = CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                using (var cmdPerson = new MySqlCommand(sqlPerson, conn, tx))
                {
                    BindPersonParameters(cmdPerson, employee);
                    cmdPerson.ExecuteNonQuery();
                }

                using (var cmdEmp = new MySqlCommand(sqlEmployee, conn, tx))
                {
                    BindEmployeeParameters(cmdEmp, employee);
                    cmdEmp.ExecuteNonQuery();
                }

                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        private static void BindPersonParameters(MySqlCommand cmd, Employee emp)
        {
            cmd.Parameters.AddWithValue("@id", emp.Id);
            cmd.Parameters.AddWithValue("@fullName", emp.FullName);
            cmd.Parameters.AddWithValue("@phone", emp.PhoneNumber);
            cmd.Parameters.AddWithValue("@address", emp.Address);
        }

        private static void BindEmployeeParameters(MySqlCommand cmd, Employee emp)
        {
            cmd.Parameters.AddWithValue("@id", emp.Id);
            cmd.Parameters.AddWithValue("@birthday", emp.Birthday.Date);
            cmd.Parameters.AddWithValue("@gender", emp.Gender.ToString());
            cmd.Parameters.AddWithValue("@identification", emp.Identification);
            cmd.Parameters.AddWithValue("@role", emp.Role.ToString());
            cmd.Parameters.AddWithValue("@baseSalary", emp.BaseSalary);
            cmd.Parameters.AddWithValue("@isWorking", emp.IsWorking ? 1 : 0);
        }

        private static Employee MapEmployee(MySqlDataReader reader)
        {
            string id = reader.GetString(reader.GetOrdinal("EmployeeID"));
            string fullName = reader.GetString(reader.GetOrdinal("FullName"));
            string phoneNumber = reader.GetString(reader.GetOrdinal("PhoneNumber"));

            int addrIdx = reader.GetOrdinal("Address");
            string address = reader.IsDBNull(addrIdx) ? string.Empty : reader.GetString(addrIdx);

            int birthdayIdx = reader.GetOrdinal("Birthday");
            if (reader.IsDBNull(birthdayIdx))
                throw new InvalidOperationException($"Nhân viên '{id}' bị thiếu dữ liệu Birthday trong CSDL.");
            DateTime birthday = reader.GetDateTime(birthdayIdx);

            int genderIdx = reader.GetOrdinal("Gender");
            if (reader.IsDBNull(genderIdx))
                throw new InvalidOperationException($"Nhân viên '{id}' bị thiếu dữ liệu Gender trong CSDL.");
            GenderType gender = Enum.Parse<GenderType>(reader.GetString(genderIdx), ignoreCase: true);

            int identificationIdx = reader.GetOrdinal("Identification");
            if (reader.IsDBNull(identificationIdx))
                throw new InvalidOperationException($"Nhân viên '{id}' bị thiếu dữ liệu Identification trong CSDL.");
            string identification = reader.GetString(identificationIdx);

            int roleIdx = reader.GetOrdinal("Role");
            if (reader.IsDBNull(roleIdx))
                throw new InvalidOperationException($"Nhân viên '{id}' bị thiếu dữ liệu Role trong CSDL.");
            EmployeeRole role = Enum.Parse<EmployeeRole>(reader.GetString(roleIdx), ignoreCase: true);

            int salaryIdx = reader.GetOrdinal("BaseSalary");
            decimal baseSalary = reader.IsDBNull(salaryIdx) ? 0m : reader.GetDecimal(salaryIdx);

            int workingIdx = reader.GetOrdinal("IsWorking");
            bool isWorking = !reader.IsDBNull(workingIdx) && reader.GetBoolean(workingIdx);

            return new Employee(
                id: id,
                fullName: fullName,
                phoneNumber: phoneNumber,
                address: address,
                birthday: birthday,
                gender: gender,
                identification: identification,
                role: role,
                baseSalary: baseSalary,
                isWorking: isWorking);
        }
    }
}