using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace JamAlPOS.Data
{
    public static class Db
    {
        private static readonly string _cs =
            ConfigurationManager.ConnectionStrings["PosDB"].ConnectionString;

        public static SqlConnection Open()
        {
            var cn = new SqlConnection(_cs);
            cn.Open();
            return cn;
        }

        public static DataTable Query(string proc, params SqlParameter[] p) =>
            Run(cmd => cmd.CommandType = CommandType.StoredProcedure, proc, p);

        public static DataTable QuerySql(string sql, params SqlParameter[] p) =>
            Run(cmd => cmd.CommandType = CommandType.Text, sql, p);

        private static DataTable Run(Action<SqlCommand> kind, string text, SqlParameter[] p)
        {
            using (var cn = Open())
            using (var cmd = new SqlCommand(text, cn))
            {
                kind(cmd);
                if (p != null && p.Length > 0) cmd.Parameters.AddRange(p);
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public static int Exec(string sql, params SqlParameter[] p)
        {
            using (var cn = Open())
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (p != null && p.Length > 0) cmd.Parameters.AddRange(p);
                return cmd.ExecuteNonQuery();
            }
        }
    }
}