using SQLite;

namespace Sakhi_Collection.Models
{
    public class Bill
    {
        [PrimaryKey]
        public string BillNo { get; set; }   // e.g. 20250824001
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public DateTime BillDate { get; set; }
        public double TotalAmount { get; set; }
        public double Discount { get; set; }
        public string PaymentMode { get; set; } // Cash/UPI/Card
    }
}
