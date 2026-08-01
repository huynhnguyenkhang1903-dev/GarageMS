using System;
using System.Data;
using System.Data.SqlClient;

namespace GarageMS.Common.Data
{
    /// <summary>
    /// DbHelper - Lớp trung tâm truy cập dữ liệu (ADO.NET).
    /// Mọi câu lệnh SQL đều sử dụng tham số hóa => chống SQL Injection.
    /// Đồng thời truyền ngữ cảnh người dùng (SESSION_CONTEXT) cho Trigger.
    /// </summary>
    public static class DbHelper
    {
        public static string ConnectionString { get; set; }

        private static SqlConnection CreateConnection()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString))
                throw new InvalidOperationException("Chưa cấu hình ConnectionString. Hãy chạy màn hình cấu hình hệ thống trước.");

            var conn = new SqlConnection(ConnectionString);
            conn.Open();
            ApplySessionContext(conn);
            return conn;
        }

        /// <summary>
        /// Ghi người dùng hiện tại vào session context để trigger có thể
        /// xác định ai đã thực hiện thao tác (audit trail).
        /// </summary>
        private static void ApplySessionContext(SqlConnection conn)
        {
            if (SessionContext.CurrentUserId != null)
            {
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "EXEC sp_set_session_context N'UserId', @id;";
                    cmd.Parameters.AddWithValue("@id", SessionContext.CurrentUserId.Value);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ==================== EXECUTE NON-QUERY ====================

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, CommandType.Text, parameters))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        public static int ExecuteProcNonQuery(string procName, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, procName, CommandType.StoredProcedure, parameters))
            {
                return cmd.ExecuteNonQuery();
            }
        }

        // ==================== SCALAR ====================

        public static object ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, CommandType.Text, parameters))
            {
                return cmd.ExecuteScalar();
            }
        }

        public static object ExecuteProcScalar(string procName, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, procName, CommandType.StoredProcedure, parameters))
            {
                return cmd.ExecuteScalar();
            }
        }

        // ==================== DATA TABLE / DATA SET ====================

        public static DataTable ExecuteDataTable(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, CommandType.Text, parameters))
            using (var da = new SqlDataAdapter(cmd))
            {
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ExecuteProcDataTable(string procName, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, procName, CommandType.StoredProcedure, parameters))
            using (var da = new SqlDataAdapter(cmd))
            {
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataSet ExecuteDataSet(string sql, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, sql, CommandType.Text, parameters))
            using (var da = new SqlDataAdapter(cmd))
            {
                var ds = new DataSet();
                da.Fill(ds);
                return ds;
            }
        }

        public static DataSet ExecuteProcDataSet(string procName, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, procName, CommandType.StoredProcedure, parameters))
            using (var da = new SqlDataAdapter(cmd))
            {
                var ds = new DataSet();
                da.Fill(ds);
                return ds;
            }
        }

        // ==================== READER (giữ kết nối) ====================

        /// <summary>
        /// Trả về SqlDataReader đang giữ kết nối. Caller PHẢI dispose reader.
        /// </summary>
        public static SqlDataReader ExecuteReader(string sql, params SqlParameter[] parameters)
        {
            var conn = CreateConnection();
            try
            {
                var cmd = BuildCommand(conn, sql, CommandType.Text, parameters);
                return cmd.ExecuteReader(CommandBehavior.CloseConnection);
            }
            catch
            {
                conn.Dispose();
                throw;
            }
        }

        public static SqlDataReader ExecuteProcReader(string procName, params SqlParameter[] parameters)
        {
            var conn = CreateConnection();
            try
            {
                var cmd = BuildCommand(conn, procName, CommandType.StoredProcedure, parameters);
                return cmd.ExecuteReader(CommandBehavior.CloseConnection);
            }
            catch
            {
                conn.Dispose();
                throw;
            }
        }

        // ==================== TRANSACTION ====================

        /// <summary>
        /// Thực thi nhiều lệnh trong một transaction duy nhất.
        /// </summary>
        public static void ExecuteInTransaction(Action<SqlConnection, SqlTransaction> action)
        {
            using (var conn = CreateConnection())
            using (var tran = conn.BeginTransaction())
            {
                try
                {
                    action(conn, tran);
                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// Thực thi stored procedure trong transaction đã cho.
        /// </summary>
        public static SqlCommand CreateProcCommand(SqlConnection conn, SqlTransaction tran, string procName, params SqlParameter[] parameters)
        {
            return BuildCommand(conn, procName, CommandType.StoredProcedure, parameters, tran);
        }

        // ==================== STORED PROCEDURE CÓ OUTPUT / ID ====================

        /// <summary>
        /// Thực thi stored procedure có tham số OUTPUT; trả về giá trị OUTPUT đầu tiên
        /// chuyển sang int (0 nếu không có). Thường dùng cho SP trả về Id.
        /// </summary>
        public static int ExecuteProcReturnId(string procName, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, procName, CommandType.StoredProcedure, parameters))
            {
                cmd.ExecuteNonQuery();
                foreach (var p in parameters)
                {
                    if (p.Direction != ParameterDirection.Input && p.Value != null && p.Value != DBNull.Value)
                    {
                        if (p.SqlDbType == SqlDbType.Int || p.Value is int || p.Value is long)
                            return Convert.ToInt32(p.Value);
                    }
                }
                return 0;
            }
        }

        /// <summary>
        /// Thực thi stored procedure có tham số OUTPUT; trả về đối tượng SqlParameter
        /// để đọc các giá trị OUTPUT sau khi chạy.
        /// </summary>
        public static SqlParameter[] ExecuteProcWithOutputs(string procName, params SqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            using (var cmd = BuildCommand(conn, procName, CommandType.StoredProcedure, parameters))
            {
                cmd.ExecuteNonQuery();
                return parameters;
            }
        }

        // ==================== TABLE-VALUED PARAMETER ====================

        /// <summary>
        /// Tạo SqlParameter kiểu Table-Valued Parameter (truyền bảng vào stored procedure).
        /// </summary>
        public static SqlParameter ItemsParam(string typeName, DataTable table)
        {
            return new SqlParameter("@Items", SqlDbType.Structured) { TypeName = typeName, Value = table };
        }

        // ==================== HỖ TRỢ ====================

        private static SqlCommand BuildCommand(SqlConnection conn, string text, CommandType type, SqlParameter[] parameters, SqlTransaction tran = null)
        {
            var cmd = new SqlCommand(text, conn) { CommandType = type, CommandTimeout = 120 };
            if (tran != null) cmd.Transaction = tran;
            if (parameters != null)
            {
                foreach (var p in parameters)
                {
                    if (p.Value == null) p.Value = DBNull.Value;
                    cmd.Parameters.Add(p);
                }
            }
            return cmd;
        }

        /// <summary>
        /// Sinh mã nghiệp vụ tự động (dùng sp_GetNextCode).
        /// </summary>
        public static string GetNextCode(string seqName)
        {
            var pOut = new SqlParameter("@Code", SqlDbType.NVarChar, 30) { Direction = ParameterDirection.Output };
            ExecuteProcNonQuery("sp_GetNextCode",
                new SqlParameter("@SeqName", seqName),
                pOut);
            return pOut.Value as string;
        }

        /// <summary>
        /// Ghi nhật ký hệ thống.
        /// </summary>
        public static void Log(string action, string module = null, string tableName = null, string recordId = null, string oldValue = null, string newValue = null)
        {
            try
            {
                ExecuteProcNonQuery("sp_LogSystemLog",
                    new SqlParameter("@UserId", (object)SessionContext.CurrentUserId ?? DBNull.Value),
                    new SqlParameter("@Username", (object)SessionContext.CurrentUsername ?? DBNull.Value),
                    new SqlParameter("@Action", action),
                    new SqlParameter("@Module", (object)module ?? DBNull.Value),
                    new SqlParameter("@TableName", (object)tableName ?? DBNull.Value),
                    new SqlParameter("@RecordId", (object)recordId ?? DBNull.Value),
                    new SqlParameter("@OldValue", (object)oldValue ?? DBNull.Value),
                    new SqlParameter("@NewValue", (object)newValue ?? DBNull.Value),
                    new SqlParameter("@IpAddress", (object)SessionContext.IpAddress ?? DBNull.Value));
            }
            catch
            {
                // Ghi nhật ký không được làm hỏng thao tác chính
            }
        }
    }
}
