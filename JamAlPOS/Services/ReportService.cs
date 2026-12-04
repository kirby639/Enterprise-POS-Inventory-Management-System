using System;
using System.Data;
using System.Data.SqlClient;
using JamAlPOS.Data;

namespace JamAlPOS.Services
{
    public class ReportService
    {
        public DataTable DailySales(DateTime f, DateTime t) =>
            Db.Query("usp_Report_DailySales",
                new SqlParameter("@From", f), new SqlParameter("@To", t));

        public DataTable TopProducts(DateTime f, DateTime t, int top = 10) =>
            Db.Query("usp_Report_TopProducts",
                new SqlParameter("@From", f), new SqlParameter("@To", t),
                new SqlParameter("@Top", top));

        public DataTable SalesByCategory(DateTime f, DateTime t) =>
            Db.Query("usp_Report_SalesByCategory",
                new SqlParameter("@From", f), new SqlParameter("@To", t));

        public DataTable LowStock() => Db.Query("usp_Report_LowStock");
        public DataTable Dashboard() => Db.Query("usp_Report_Dashboard");
    }
}