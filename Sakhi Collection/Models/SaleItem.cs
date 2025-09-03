using SQLite;

namespace Sakhi_Collection.Models
{
    public class SaleItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public int SaleId { get; set; }      // Foreign key to Sale
        public int ProductId { get; set; }   // Used for stock management

        public string ProductName { get; set; }
        public double MRP { get; set; }

        public int Quantity { get; set; }    // New Quantity field
        public double Discount { get; set; }
        public double FinalAmount { get; set; } // = MRP - Discount
    }
}
