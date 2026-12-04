using System.Data.SqlClient;
using JamAlPOS.Data;

namespace JamAlPOS.Services
{
    public class InventoryService
    {
        public int Adjust(int productId, int changeQty, string reason, int userId)
        {
            var dt = Db.Query("usp_Inventory_Adjust",
                new SqlParameter("@ProductId", productId),
                new SqlParameter("@ChangeQty", changeQty),
                new SqlParameter("@Reason", reason),
                new SqlParameter("@UserId", userId));
            return (int)dt.Rows[0]["NewStock"];
        }
    }
}