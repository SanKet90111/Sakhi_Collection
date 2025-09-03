using SQLite;
using System;

namespace Sakhi_Collection.Models
{
    public class Sale
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string CustomerName { get; set; }
        public string ContactNumber { get; set; } // optional
        public DateTime Date { get; set; }
        public string Address { get; set; }
        public double TotalAmount { get; set; }
    }
}
