using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Xml.Linq;
using JamAlPOS.Data;
using JamAlPOS.Models;

namespace JamAlPOS.Services
{
    public class OrderService
    {
        public int CreateOrder(int? customerId, string paymentMethod, decimal discount,
                               decimal taxRate, decimal amountPaid, IEnumerable<CartItem> items)
        {
            var xml = new XElement("Items",
                items.Select(i => new XElement("Item",
                    new XAttribute("ProductId", i.Product.ProductId),
                    new XAttribute("Quantity", i.Quantity)))
            ).ToString();

            var dt = Db.Query("usp_Order_Create",
                new SqlParameter("@UserId", Session.CurrentUser.UserId),
                new SqlParameter("@CustomerId", customerId.HasValue ? (object)customerId.Value : System.DBNull.Value),
                new SqlParameter("@PaymentMethod", paymentMethod),
                new SqlParameter("@DiscountAmount", discount),
                new SqlParameter("@TaxRate", taxRate),
                new SqlParameter("@AmountPaid", amountPaid),
                new SqlParameter("@ItemsXml", xml));

            return (int)dt.Rows[0]["Id"];
        }
    }
}