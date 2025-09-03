using SQLite;

namespace Sakhi_Collection.Models
{
    public class Product
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Name { get; set; }
        public double Price { get; set; }
        public int Stock { get; set; }
        public double MRP { get; set; }
    }
}
