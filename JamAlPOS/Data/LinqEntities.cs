using System.Data.Linq;
using System.Data.Linq.Mapping;

namespace JamAlPOS.Data
{
    // This is your LINQ to SQL DataContext
    public class POSdbDataContext : DataContext
    {
        public POSdbDataContext() : base(System.Configuration.ConfigurationManager.ConnectionStrings["PosDB"].ConnectionString) { }

        public Table<LinqCategory> Categories;
        public Table<LinqProduct> Products;
        public Table<LinqCustomer> Customers;
    }

    [Table(Name = "dbo.Categories")]
    public class LinqCategory
    {
        [Column(IsPrimaryKey = true, IsDbGenerated = true)] public int CategoryId { get; set; }
        [Column] public string Name { get; set; }
    }

    [Table(Name = "dbo.Products")]
    public class LinqProduct
    {
        [Column(IsPrimaryKey = true, IsDbGenerated = true)] public int ProductId { get; set; }
        [Column] public string Sku { get; set; }
        [Column] public string Barcode { get; set; }
        [Column] public string Name { get; set; }
        [Column] public int CategoryId { get; set; }
        [Column] public decimal Price { get; set; }
        [Column] public decimal Cost { get; set; }
        [Column] public int StockQty { get; set; }
        [Column] public int ReorderLevel { get; set; }
        [Column] public bool IsActive { get; set; }

        private EntityRef<LinqCategory> _category;
        [Association(Name = "Category_Product", Storage = "_category", ThisKey = "CategoryId", OtherKey = "CategoryId", IsForeignKey = true)]
        public LinqCategory Category
        {
            get { return _category.Entity; }
            set { _category.Entity = value; }
        }
    }

    [Table(Name = "dbo.Customers")]
    public class LinqCustomer
    {
        [Column(IsPrimaryKey = true, IsDbGenerated = true)] public int CustomerId { get; set; }
        [Column] public string FullName { get; set; }
    }
}