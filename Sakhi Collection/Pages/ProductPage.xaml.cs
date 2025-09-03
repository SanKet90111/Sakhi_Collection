using ClosedXML.Excel;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using OfficeOpenXml;
using OfficeOpenXml.Configuration;
using Sakhi_Collection.Helpers;
using Sakhi_Collection.Models;
using System;
using System.Globalization;
using System.IO;
using Color = System.Drawing.Color;

namespace Sakhi_Collection.Pages;

public partial class ProductPage : ContentPage
{
    private List<Product> allProducts = new();
    private Product selectedProduct = null;

    public ProductPage()
    {
        InitializeComponent();
        LoadProducts();

    }

    private async void LoadProducts()
    {
        allProducts = await App.Database.GetProductsAsync();
        productsList.ItemsSource = allProducts;
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        var searchText = e.NewTextValue?.ToLower() ?? "";
        var filtered = allProducts.Where(p => p.Name.ToLower().Contains(searchText)).ToList();
        productsList.ItemsSource = filtered;
    }

    private void OnEditClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        var product = button?.CommandParameter as Product;

        if (product != null)
        {
            selectedProduct = product;

            ProductNameEntry.Text = product.Name;
            priceEntry.Text = product.Price.ToString();
            stockEntry.Text = product.Stock.ToString();
            mrpEntry.Text = product.MRP.ToString();
        }
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        var button = sender as Button;
        var product = button?.CommandParameter as Product;

        if (product != null)
        {
            bool confirm = await DisplayAlert("Confirm Delete", $"Delete '{product.Name}'?", "Yes", "No");
            if (confirm)
            {
                await App.Database.DeleteProductAsync(product);
                await DisplayAlert("Deleted", $"{product.Name} deleted.", "OK");
                LoadProducts();
            }
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ProductNameEntry.Text))
        {
            await DisplayAlert("Error", "Please enter product name.", "OK");
            return;
        }

        if (selectedProduct != null)
        {
            selectedProduct.Name = ProductNameEntry.Text;
            selectedProduct.Price = double.TryParse(priceEntry.Text, out double p) ? p : 0;
            selectedProduct.Stock = int.TryParse(stockEntry.Text, out int s) ? s : 0;
            selectedProduct.MRP = double.TryParse(mrpEntry.Text, out double m) ? m : 0;

            await App.Database.SaveProductAsync(selectedProduct);
            selectedProduct = null;
        }
        else
        {
            var newProduct = new Product
            {
                Name = ProductNameEntry.Text,
                Price = double.TryParse(priceEntry.Text, out double p) ? p : 0,
                Stock = int.TryParse(stockEntry.Text, out int s) ? s : 0,
                MRP = double.TryParse(mrpEntry.Text, out double m) ? m : 0
            };

            await App.Database.SaveProductAsync(newProduct);
        }

        ProductNameEntry.Text = priceEntry.Text = stockEntry.Text = mrpEntry.Text = string.Empty;
        LoadProducts();
    }

    private async void OnExportClicked(object sender, EventArgs e)
    {
        try
        {
            using (var package = new OfficeOpenXml.ExcelPackage())
            {
                var ws = package.Workbook.Worksheets.Add("Products");

                // Header
                ws.Cells["A1"].Value = "ID";
                ws.Cells["B1"].Value = "Name";
                ws.Cells["C1"].Value = "MRP";
                ws.Cells["D1"].Value = "Stock";

                // Get data from database
                var products = await App.Database.GetProductsAsync();

                int row = 2;
                foreach (var p in products)
                {
                    ws.Cells[row, 1].Value = p.Id;
                    ws.Cells[row, 2].Value = p.Name;
                    ws.Cells[row, 3].Value = p.MRP;
                    ws.Cells[row, 4].Value = p.Stock;
                    row++;
                }

                // Get file path using helper
                var filePath = FilePathHelper.GetExportFilePath("Product List.xlsx", "Excel");

                // Save Excel
                File.WriteAllBytes(filePath, package.GetAsByteArray());

                // Open Excel
                await Launcher.OpenAsync(new OpenFileRequest
                {
                    File = new ReadOnlyFile(filePath)
                });
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }


    //==============================right old code===========================================
    //private async void OnExportClicked(object sender, EventArgs e)
    //{
    //    try
    //    {
    //        var products = await App.Database.GetProductsAsync();

    //        string folderPath = string.Empty;

    //        if (DeviceInfo.Platform == DevicePlatform.Android)
    //        {
    //            string root = FileSystem.AppDataDirectory;
    //            folderPath = Path.Combine(root, "..", "..", "..", "SakhiCollection Dox", "Excels");
    //        }
    //        else if (DeviceInfo.Platform == DevicePlatform.WinUI)
    //        {
    //            folderPath = Path.Combine("C:\\", "SakhiCollection Dox", "Excels");
    //        }
    //        else
    //        {
    //            folderPath = Path.Combine(FileSystem.AppDataDirectory, "SakhiCollection Dox", "Excels");
    //        }

    //        Directory.CreateDirectory(folderPath);
    //        string filePath = Path.Combine(folderPath, "Product_Report.xlsx");

    //        using (var package = new ExcelPackage())
    //        {
    //            var sheet = package.Workbook.Worksheets.Add("Products");

    //            string[] headers = { "ID", "Name", "Price", "Stock", "MRP" };
    //            for (int i = 0; i < headers.Length; i++)
    //            {
    //                var cell = sheet.Cells[1, i + 1];
    //                cell.Value = headers[i];
    //                cell.Style.Font.Bold = true;
    //                cell.Style.Font.Color.SetColor(Color.Black);
    //                cell.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
    //                cell.Style.Fill.BackgroundColor.SetColor(Color.Orange);
    //                cell.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
    //            }

    //            int row = 2;
    //            foreach (var product in products)
    //            {
    //                sheet.Cells[row, 1].Value = product.Id;
    //                sheet.Cells[row, 2].Value = product.Name;
    //                sheet.Cells[row, 3].Value = product.Price;
    //                sheet.Cells[row, 4].Value = product.Stock;
    //                sheet.Cells[row, 5].Value = product.MRP;

    //                for (int col = 1; col <= 5; col++)
    //                {
    //                    sheet.Cells[row, col].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
    //                }

    //                row++;
    //            }

    //            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
    //            File.WriteAllBytes(filePath, package.GetAsByteArray());
    //        }

    //        await DisplayAlert("Exported", $"Excel saved at:\n{filePath}", "OK");
    //    }
    //    catch (Exception ex)
    //    {
    //        await DisplayAlert("Error", ex.Message, "OK");
    //    }
    //}
    private async void OnProductIdOrNameUnfocused(object sender, FocusEventArgs e)
    {
        try
        {
            // कोणत्या Entry वरून call झाला ते बघ
            if (sender is Entry entry)
            {
                string text = entry.Text?.Trim();
                if (string.IsNullOrEmpty(text))
                    return;

                Product product = null;

                // जर ID Entry असेल तर ID ने शोध
                //if (entry == ProductIdEntry && int.TryParse(text, out int id))
                //{
                //    product = await App.Database.GetProductByIdAsync(id);
                //}
                // जर Name Entry असेल तर Name ने शोध
                //else 
                if (entry == ProductNameEntry)
                {
                    product = await App.Database.GetProductByNameAsync(text);
                }

                if (product != null)
                {
                    // UI मध्ये AutoFill कर
                    ProductNameEntry.Text = product.Name;
                    mrpEntry.Text = product.MRP.ToString();
                    priceEntry.Text = product.Price.ToString();
                    stockEntry.Text = product.Stock.ToString();
                }
                else
                {
                    await DisplayAlert("Not Found", "Product not found!", "OK");
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    //public class AlternatingRowColorConverter : IMultiValueConverter
    //{
    //    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    //    {
    //        var item = values[0];
    //        var collection = values[1] as System.Collections.IEnumerable;

    //        if (collection == null || item == null)
    //            return Colors.White;

    //        int index = 0;
    //        foreach (var i in collection)
    //        {
    //            if (i == item)
    //                break;
    //            index++;
    //        }

    //        return (index % 2 == 0) ? Colors.White : Color.FromArgb(248, 249, 249);
    //    }

    //    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    //    {
    //        throw new NotImplementedException();
    //    }
    //}

    private async Task DeleteAllProducts()
    {
        var all = await App.Database.GetProductsAsync();
        foreach (var p in all)
        {
            await App.Database.DeleteProductAsync(p);
        }
    }
}
