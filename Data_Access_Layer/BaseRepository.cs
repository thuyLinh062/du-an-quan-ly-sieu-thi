using System;
using MySql.Data.MySqlClient;

namespace SupermarketManagementSystem
{
    public abstract class BaseRepository
    {
        protected readonly string _connectionString;
        protected readonly MySqlUnitOfWork? _unitOfWork;

        protected BaseRepository(string connectionString, MySqlUnitOfWork? unitOfWork = null)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _unitOfWork = unitOfWork;
        }

        protected MySqlConnection CreateConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        protected T ExecuteWithConnection<T>(Func<MySqlConnection, MySqlTransaction?, T> action)
        {
            if (_unitOfWork != null && _unitOfWork.HasActiveTransaction && _unitOfWork.Connection != null)
            {
                return action(_unitOfWork.Connection, _unitOfWork.Transaction);
            }

            using var conn = CreateConnection();
            conn.Open();
            return action(conn, null);
        }

        protected void ExecuteWithConnection(Action<MySqlConnection, MySqlTransaction?> action)
        {
            ExecuteWithConnection<object?>((conn, tx) =>
            {
                action(conn, tx);
                return null;
            });
        }

        protected void ExecuteInTransaction(Action<MySqlConnection, MySqlTransaction> action)
        {
            if (_unitOfWork != null
                && _unitOfWork.HasActiveTransaction
                && _unitOfWork.Connection != null
                && _unitOfWork.Transaction != null)
            {
                action(_unitOfWork.Connection, _unitOfWork.Transaction);
                return;
            }

            using var conn = CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                action(conn, tx);
                tx.Commit();
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }
}