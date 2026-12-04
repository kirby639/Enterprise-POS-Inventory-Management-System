using System.Collections.Generic;
using System.Linq;
using System.Data.SqlClient;
using JamAlPOS.Models;
using JamAlPOS.Data; // <-- This links to the file we just made

namespace JamAlPOS.Services
{
    public class LinqCatalogService
    {
        public List<Category> GetCategories()
        {
            using (var db = new POSdbDataContext())
            {
                return db.Categories.OrderBy(c => c.Name)
                    .Select(c => new Category { CategoryId = c.CategoryId, Name = c.Name }).ToList();
            }
        }

        public List<Product> GetProducts(bool activeOnly = true, string search = null, int? categoryId = null)
        {
            using (var db = new POSdbDataContext())
            {
                var query = db.Products.AsQueryable();

                if (activeOnly) query = query.Where(p => p.IsActive);
                if (categoryId.HasValue && categoryId.Value > 0) query = query.Where(p => p.CategoryId == categoryId.Value);
                if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Name.Contains(search) || p.Sku.Contains(search));

                return query.OrderBy(p => p.Name).ToList().Select(p => new Product
                {
                    ProductId = p.ProductId,
                    Sku = p.Sku,
                    Barcode = p.Barcode,
                    Name = p.Name,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : "",
                    Price = p.Price,
                    Cost = p.Cost,
                    StockQty = p.StockQty,
                    ReorderLevel = p.ReorderLevel,
                    IsActive = p.IsActive
                }).ToList();
            }
        }

        public Product FindByBarcode(string barcode)
        {
            using (var db = new POSdbDataContext())
            {
                var p = db.Products.FirstOrDefault(x => x.Barcode == barcode && x.IsActive);
                if (p == null) return null;

                return new Product
                {
                    ProductId = p.ProductId,
                    Sku = p.Sku,
                    Barcode = p.Barcode,
                    Name = p.Name,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category != null ? p.Category.Name : "",
                    Price = p.Price,
                    Cost = p.Cost,
                    StockQty = p.StockQty,
                    ReorderLevel = p.ReorderLevel,
                    IsActive = p.IsActive
                };
            }
        }

        public List<Customer> GetCustomers()
        {
            using (var db = new POSdbDataContext())
            {
                return db.Customers.OrderBy(c => c.FullName)
                    .Select(c => new Customer { CustomerId = c.CustomerId, FullName = c.FullName }).ToList();
            }
        }

        public int InsertProduct(Product p, int userId)
        {
            using (var db = new POSdbDataContext())
            {
                var newProd = new LinqProduct
                {
                    Sku = p.Sku,
                    Barcode = p.Barcode,
                    Name = p.Name,
                    CategoryId = p.CategoryId,
                    Price = p.Price,
                    Cost = p.Cost,
                    StockQty = p.StockQty,
                    ReorderLevel = p.ReorderLevel,
                    IsActive = true
                };
                db.Products.InsertOnSubmit(newProd);
                db.SubmitChanges();

                if (p.StockQty > 0)
                {
                    Db.Exec("INSERT dbo.InventoryLog (ProductId, ChangeQty, Reason, UserId) VALUES (@P, @Q, N'Initial stock', @U)",
                        new SqlParameter("@P", newProd.ProductId),
                        new SqlParameter("@Q", p.StockQty),
                        new SqlParameter("@U", userId));
                }

                return newProd.ProductId;
            }
        }

        public void UpdateProduct(Product p)
        {
            using (var db = new POSdbDataContext())
            {
                var prod = db.Products.FirstOrDefault(x => x.ProductId == p.ProductId);
                if (prod == null) return;

                prod.Sku = p.Sku;
                prod.Barcode = p.Barcode;
                prod.Name = p.Name;
                prod.CategoryId = p.CategoryId;
                prod.Price = p.Price;
                prod.Cost = p.Cost;
                prod.ReorderLevel = p.ReorderLevel;
                prod.IsActive = p.IsActive;

                db.SubmitChanges();
            }
        }

        public void DeactivateProduct(int productId)
        {
            using (var db = new POSdbDataContext())
            {
                var prod = db.Products.FirstOrDefault(x => x.ProductId == productId);
                if (prod != null)
                {
                    prod.IsActive = false;
                    db.SubmitChanges();
                }
            }
        }
    }
}