using System.Collections.Generic;
using System.Data.SqlClient;
using JamAlPOS.Data;
using JamAlPOS.Models;

namespace JamAlPOS.Services
{
    public class CatalogService
    {
        public List<Category> GetCategories()
        {
            var list = new List<Category>();
            var dt = Db.QuerySql("SELECT CategoryId, Name FROM dbo.Categories ORDER BY Name;");
            foreach (System.Data.DataRow r in dt.Rows)
                list.Add(new Category { CategoryId = (int)r["CategoryId"], Name = (string)r["Name"] });
            return list;
        }

        public List<Product> GetProducts(bool activeOnly = true, string search = null, int? categoryId = null)
        {
            const string sql = @"
SELECT p.ProductId, p.Sku, p.Barcode, p.Name, p.CategoryId, c.Name AS CategoryName,
       p.Price, p.Cost, p.StockQty, p.ReorderLevel, p.IsActive
FROM dbo.Products p JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
WHERE (@Active = 0 OR p.IsActive = 1)
  AND (@CatId  IS NULL OR p.CategoryId = @CatId)
  AND (@Q      IS NULL OR p.Name LIKE @Q OR p.Sku LIKE @Q OR p.Barcode LIKE @Q)
ORDER BY p.Name;";

            var q = string.IsNullOrWhiteSpace(search) ? null : "%" + search.Trim() + "%";
            var dt = Db.QuerySql(sql,
                new SqlParameter("@Active", activeOnly ? 1 : 0),
                new SqlParameter("@CatId", (object)categoryId ?? System.DBNull.Value),
                new SqlParameter("@Q", (object)q ?? System.DBNull.Value));

            var list = new List<Product>();
            foreach (System.Data.DataRow r in dt.Rows) list.Add(Map(r));
            return list;
        }

        public Product FindByBarcode(string barcode)
        {
            const string sql = @"
SELECT TOP 1 p.ProductId, p.Sku, p.Barcode, p.Name, p.CategoryId, c.Name AS CategoryName,
       p.Price, p.Cost, p.StockQty, p.ReorderLevel, p.IsActive
FROM dbo.Products p JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
WHERE p.Barcode = @B AND p.IsActive = 1;";
            var dt = Db.QuerySql(sql, new SqlParameter("@B", barcode));
            return dt.Rows.Count == 0 ? null : Map(dt.Rows[0]);
        }

        public List<Customer> GetCustomers()
        {
            var list = new List<Customer>();
            var dt = Db.QuerySql("SELECT CustomerId, FullName FROM dbo.Customers ORDER BY FullName;");
            foreach (System.Data.DataRow r in dt.Rows)
                list.Add(new Customer { CustomerId = (int)r["CustomerId"], FullName = (string)r["FullName"] });
            return list;
        }

        public int InsertProduct(Product p, int userId)
        {
            var dt = Db.Query("usp_Product_Insert",
                new SqlParameter("@Sku", p.Sku),
                new SqlParameter("@Barcode", (object)p.Barcode ?? System.DBNull.Value),
                new SqlParameter("@Name", p.Name),
                new SqlParameter("@CategoryId", p.CategoryId),
                new SqlParameter("@Price", p.Price),
                new SqlParameter("@Cost", p.Cost),
                new SqlParameter("@StockQty", p.StockQty),
                new SqlParameter("@ReorderLevel", p.ReorderLevel),
                new SqlParameter("@Image", (object)p.Image ?? System.DBNull.Value),
                new SqlParameter("@UserId", userId));
            return (int)dt.Rows[0]["Id"];
        }

        public void UpdateProduct(Product p)
        {
            Db.Query("usp_Product_Update",
                new SqlParameter("@ProductId", p.ProductId),
                new SqlParameter("@Sku", p.Sku),
                new SqlParameter("@Barcode", (object)p.Barcode ?? System.DBNull.Value),
                new SqlParameter("@Name", p.Name),
                new SqlParameter("@CategoryId", p.CategoryId),
                new SqlParameter("@Price", p.Price),
                new SqlParameter("@Cost", p.Cost),
                new SqlParameter("@ReorderLevel", p.ReorderLevel),
                new SqlParameter("@IsActive", p.IsActive),
                new SqlParameter("@Image", System.DBNull.Value),
                new SqlParameter("@ChangeImage", 0));
        }

        public void DeactivateProduct(int productId) =>
            Db.Query("usp_Product_Delete", new SqlParameter("@ProductId", productId));

        private static Product Map(System.Data.DataRow r) => new Product
        {
            ProductId = (int)r["ProductId"],
            Sku = (string)r["Sku"],
            Barcode = r["Barcode"] as string,
            Name = (string)r["Name"],
            CategoryId = (int)r["CategoryId"],
            CategoryName = (string)r["CategoryName"],
            Price = (decimal)r["Price"],
            Cost = (decimal)r["Cost"],
            StockQty = (int)r["StockQty"],
            ReorderLevel = (int)r["ReorderLevel"],
            IsActive = (bool)r["IsActive"]
        };
    }
}