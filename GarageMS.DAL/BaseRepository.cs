using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using GarageMS.Common.Data;

namespace GarageMS.DAL
{
    /// <summary>
    /// BaseRepository - Nền tảng truy vấn dữ liệu dùng chung.
    /// Cung cấp bộ ánh xạ (mapper) tự động từ DataTable sang DTO bằng reflection.
    /// Mọi truy vấn đều dùng tham số hóa => chống SQL Injection.
    /// </summary>
    public abstract class BaseRepository
    {
        // ==================== MAPPING ====================

        protected static T MapRow<T>(DataRow row) where T : new()
        {
            var obj = new T();
            var type = typeof(T);
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (row.Table.Columns.Contains(prop.Name))
                {
                    var value = row[prop.Name];
                    if (value == DBNull.Value)
                    {
                        if (prop.PropertyType.IsValueType && Nullable.GetUnderlyingType(prop.PropertyType) == null)
                            continue;
                        SetValue(prop, obj, null);
                    }
                    else
                    {
                        SetValue(prop, obj, value);
                    }
                }
            }
            return obj;
        }

        protected static List<T> MapTable<T>(DataTable table) where T : new()
        {
            var list = new List<T>();
            foreach (DataRow row in table.Rows)
                list.Add(MapRow<T>(row));
            return list;
        }

        private static void SetValue(PropertyInfo prop, object obj, object value)
        {
            try
            {
                var targetType = prop.PropertyType;
                if (value == null)
                {
                    if (targetType == typeof(string)) prop.SetValue(obj, null);
                    return;
                }

                var underlying = Nullable.GetUnderlyingType(targetType);
                if (underlying != null)
                {
                    prop.SetValue(obj, Convert.ChangeType(value, underlying));
                    return;
                }

                if (targetType == typeof(string))
                {
                    prop.SetValue(obj, value.ToString());
                    return;
                }

                if (targetType == typeof(TimeSpan) && value is DateTime)
                {
                    prop.SetValue(obj, ((DateTime)value).TimeOfDay);
                    return;
                }

                if (targetType.IsEnum)
                {
                    prop.SetValue(obj, Enum.ToObject(targetType, value));
                    return;
                }

                prop.SetValue(obj, Convert.ChangeType(value, targetType));
            }
            catch
            {
                // Bỏ qua cột không convert được
            }
        }

        // ==================== TRUY VẤN NHANH ====================

        protected static DataTable Query(string sql, params SqlParameter[] ps)
        {
            return DbHelper.ExecuteDataTable(sql, ps);
        }

        protected static List<T> QueryList<T>(string sql, params SqlParameter[] ps) where T : new()
        {
            return MapTable<T>(DbHelper.ExecuteDataTable(sql, ps));
        }

        protected static T QuerySingle<T>(string sql, params SqlParameter[] ps) where T : new()
        {
            var list = QueryList<T>(sql, ps);
            return list.Count > 0 ? list[0] : default(T);
        }

        protected static int Execute(string sql, params SqlParameter[] ps)
        {
            return DbHelper.ExecuteNonQuery(sql, ps);
        }

        protected static object Scalar(string sql, params SqlParameter[] ps)
        {
            return DbHelper.ExecuteScalar(sql, ps);
        }

        // ==================== THAM SỐ ====================

        protected static SqlParameter P(string name, object value, SqlDbType? type = null)
        {
            if (value == null) return new SqlParameter(name, DBNull.Value);
            var p = type.HasValue ? new SqlParameter(name, type.Value) : new SqlParameter(name, value);
            p.Value = value;
            return p;
        }

        /// <summary>Tham số OUTPUT không giá trị.</summary>
        protected static SqlParameter P(string name, SqlDbType type, ParameterDirection direction)
        {
            return new SqlParameter(name, type) { Direction = direction };
        }

        /// <summary>Tham số OUTPUT có kích thước.</summary>
        protected static SqlParameter P(string name, SqlDbType type, int size, ParameterDirection direction)
        {
            return new SqlParameter(name, type, size) { Direction = direction };
        }

        protected static int? ToInt(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            int r;
            return int.TryParse(value.ToString(), out r) ? r : (int?)null;
        }

        protected static decimal? ToDecimal(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            decimal r;
            return decimal.TryParse(value.ToString(), out r) ? r : (decimal?)null;
        }

        protected static bool ToBool(object value)
        {
            if (value == null || value == DBNull.Value) return false;
            return Convert.ToBoolean(value);
        }

        protected static string ToStr(object value)
        {
            return value == null || value == DBNull.Value ? null : value.ToString();
        }
    }
}
