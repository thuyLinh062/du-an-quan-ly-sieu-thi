using System;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public class MySqlUnitOfWork : IUnitOfWork
    {
        private readonly string _connectionString;
        private MySqlConnection? _connection;
        private MySqlTransaction? _transaction;

        public MySqlConnection? Connection => _connection;
        public MySqlTransaction? Transaction => _transaction;
        public bool HasActiveTransaction => _transaction != null;

        public MySqlUnitOfWork(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public void BeginTransaction()
        {
            if (_transaction != null)
                throw new InvalidOperationException("Đang có transaction hoạt động.");

            try
            {
                _connection = new MySqlConnection(_connectionString);
                _connection.Open();
                _transaction = _connection.BeginTransaction();
            }
            catch
            {
                CleanupTransaction();
                throw;
            }
        }

        public void Commit()
        {
            if (_transaction == null)
                throw new InvalidOperationException("Chưa có transaction nào để Commit.");

            try
            {
                _transaction.Commit();
            }
            finally
            {
                CleanupTransaction();
            }
        }

        public void Rollback()
        {
            if (_transaction == null)
                return;

            try
            {
                _transaction.Rollback();
            }
            finally
            {
                CleanupTransaction();
            }
        }

        private void CleanupTransaction()
        {
            _transaction?.Dispose();
            _transaction = null;
            _connection?.Dispose();
            _connection = null;
        }

        public void Dispose()
        {
            CleanupTransaction();
        }
    }
}