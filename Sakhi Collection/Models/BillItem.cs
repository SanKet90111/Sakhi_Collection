using SQLite;

namespace Sakhi_Collection.Models
{
    public class BillItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string BillNo { get; set; }   // FK → Bill
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public double MRP { get; set; }
        public double Discount { get; set; }
        public double FinalAmount { get; set; }
    }
}
