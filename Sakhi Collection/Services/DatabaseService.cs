using SQLite;
using Sakhi_Collection.Models;

namespace Sakhi_Collection.Services
{
    public class DatabaseService
    {
        private readonly SQLiteAsyncConnection _database;

        public DatabaseService(string dbPath)
        {
            _database = new SQLiteAsyncConnection(dbPath);

            // Create Tables
            _database.CreateTableAsync<Product>().Wait();
            _database.CreateTableAsync<Sale>().Wait();
            _database.CreateTableAsync<SaleItem>().Wait();
            _database.CreateTableAsync<Bill>();
            _database.CreateTableAsync<BillItem>();


        }

        // ----------------- PRODUCT -----------------

        public Task<List<Product>> GetProductsAsync()
        {
            return _database.Table<Product>().ToListAsync();
        }

        public Task<Product> GetProductByIdAsync(int id)
        {
            return _database.FindAsync<Product>(id);
        }

        public async Task<Product> GetProductByNameAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var list = await _database.QueryAsync<Product>(
                "SELECT * FROM Product WHERE lower(Name) = lower(?) LIMIT 1", name.Trim());
            return list.FirstOrDefault();
        }

        public Task<int> SaveProductAsync(Product product)
        {
            if (product.Id != 0)
                return _database.UpdateAsync(product);
            else
                return _database.InsertAsync(product);
        }

        public Task<int> DeleteProductAsync(Product product)
        {
            return _database.DeleteAsync(product);
        }

        public Task<int> UpdateProductAsync(Product product)
        {
            return _database.UpdateAsync(product);
        }

        // ----------------- SALE -----------------

        public Task<List<Sale>> GetSalesAsync()
        {
            return _database.Table<Sale>().ToListAsync();
        }

        public Task<int> SaveSaleAsync(Sale sale)
        {
            if (sale.Id != 0)
                return _database.UpdateAsync(sale);
            else
                return _database.InsertAsync(sale);
        }

        public Task<int> DeleteSaleAsync(Sale sale)
        {
            return _database.DeleteAsync(sale);
        }

        // ----------------- SALE ITEM -----------------

        public Task<List<SaleItem>> GetSaleItemsAsync(int saleId)
        {
            return _database.Table<SaleItem>()
                            .Where(i => i.SaleId == saleId)
                            .ToListAsync();
        }

        public Task<int> SaveSaleItemAsync(SaleItem item)
        {
            if (item.Id != 0)
                return _database.UpdateAsync(item);
            else
                return _database.InsertAsync(item);
        }

        public Task<int> DeleteSaleItemAsync(SaleItem item)
        {
            return _database.DeleteAsync(item);
        }

        // ----------------- SAVE SALE WITH ITEMS -----------------

        public async Task<bool> SaveSaleWithItemsAsync(Sale sale, List<SaleItem> items)
        {
            try
            {
                await _database.RunInTransactionAsync(conn =>
                {
                    conn.Insert(sale);
                    foreach (var item in items)
                    {
                        item.SaleId = sale.Id;
                        conn.Insert(item);

                        // ✅ Decrease stock based on quantity
                        var product = conn.Find<Product>(item.ProductId);
                        if (product != null)
                        {
                            product.Stock -= item.Quantity;
                            if (product.Stock < 0) product.Stock = 0;

                            conn.Update(product);
                        }
                    }
                });

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error in SaveSaleWithItemsAsync: " + ex.Message);
                return false;
            }
        }
        
        //---------------------------bill--------------------------------------------------------
        // Add Bill
        public async Task<int> AddBillAsync(Bill bill)
        {
            return await _database.InsertAsync(bill);
        }

        // Add Bill Items
        public async Task<int> AddBillItemsAsync(List<BillItem> items)
        {
            return await _database.InsertAllAsync(items);
        }

        // Get All Bills
        public async Task<List<Bill>> GetBillsAsync()
        {
            return await _database.Table<Bill>().ToListAsync();
        }

        // Get Items for a Bill
        public async Task<List<BillItem>> GetBillItemsAsync(string billNo)
        {
            return await _database.Table<BillItem>()
                                  .Where(x => x.BillNo == billNo)
                                  .ToListAsync();
        }
      


        // ✅ Auto Generate BillNo
        public async Task<string> GenerateBillNoAsync()
        {
            string today = DateTime.Now.ToString("yyyyMMdd");

            // सगळे bills DB मधून आणा
            var allBills = await _database.Table<Bill>().ToListAsync();

            // आजचे bills filter करा (C# मध्ये)
            var billsToday = allBills
                .Where(b => b.BillDate.Date == DateTime.Now.Date)
                .ToList();

            int count = billsToday.Count + 1;

            // Format: 20250824001
            string billNo = $"{today}{count:D3}";

            return billNo;
        }


        // ✅ Save Bill + BillItems
        public async Task SaveBillAsync(Bill bill, List<BillItem> items)
        {
            // Auto BillNo
            bill.BillNo = await GenerateBillNoAsync();

            // Bill insert करा
            await _database.InsertAsync(bill);

            // Bill Items insert करा
            foreach (var item in items)
            {
                item.BillNo = bill.BillNo; // foreign key
                await _database.InsertAsync(item);
            }
        }

        // ✅ Get All Bills (history/report साठी)
        public Task<List<Bill>> GetAllBillsAsync()
        {
            return _database.Table<Bill>().OrderByDescending(b => b.BillDate).ToListAsync();
        }

        // ✅ Get Bill with Items
        public async Task<(Bill, List<BillItem>)> GetBillDetailsAsync(string billNo)
        {
            var bill = await _database.Table<Bill>().Where(b => b.BillNo == billNo).FirstOrDefaultAsync();
            var items = await _database.Table<BillItem>().Where(i => i.BillNo == billNo).ToListAsync();
            return (bill, items);
        }

        public Task<Bill> GetBillAsync(string billNo)
        {
            return _database.Table<Bill>().FirstOrDefaultAsync(b => b.BillNo == billNo);
        }
     

    }
}
