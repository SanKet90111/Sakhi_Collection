using DocumentFormat.OpenXml.Spreadsheet;
using ICSharpCode.SharpZipLib.Zip;
using Microsoft.Maui.Storage;
using OfficeOpenXml;
using Sakhi_Collection.Helpers;
using Sakhi_Collection.Models;
using Sakhi_Collection.Services;
using System.Collections.ObjectModel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Sakhi_Collection.Pages
{
    public partial class SalesPage : ContentPage
    {
        private ObservableCollection<SaleItem> saleItems = new();
        private List<Product> allProducts = new();
        private Product? selectedProduct;
        private readonly DatabaseService _databaseService;
        private bool _isUpdatingAmount = false;
        private bool _isLookupInProgress = false;

        private string currentBillNo = string.Empty;   // ✅ BillNo ठेवण्यासाठी
        public ObservableCollection<BillItem> BillItemsCollection { get; set; }
    = new ObservableCollection<BillItem>();


        public SalesPage()
        {
            InitializeComponent();

            BindingContext = this;

            SaleItemsCollectionView.ItemsSource = BillItemsCollection;

            string dbPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "sakhi.db3"

                
            );
            _databaseService = new DatabaseService(dbPath);

            SaleItemsCollectionView.ItemsSource = saleItems;
            SaleDatePicker.Date = DateTime.Today;

            QuantityEntry.TextChanged += OnDiscountChanged;
            LoadProducts();
        }

        private async void LoadProducts()
        {
            allProducts = await _databaseService.GetProductsAsync();
        }

        private void OnDiscountChanged(object sender, TextChangedEventArgs e)
        {
            RecalculateFinalAmount();
        }

        private void RecalculateFinalAmount()
        {
            if (_isUpdatingAmount) return;
            try
            {
                _isUpdatingAmount = true;

                if (!double.TryParse(MRPEntry.Text, out double mrp) || mrp < 0) mrp = 0;
                if (!int.TryParse(QuantityEntry.Text, out int qty) || qty <= 0) qty = 1;
                if (!double.TryParse(DiscountEntry.Text, out double discountPercent) || discountPercent < 0) discountPercent = 0;
                if (discountPercent > 100) discountPercent = 100;

                if (mrp == 0)
                {
                    FinalAmountEntry.Text = string.Empty;
                    return;
                }

                double discountPerUnit = mrp * (discountPercent / 100.0);
                double finalAmount = (mrp - discountPerUnit) * qty;
                FinalAmountEntry.Text = finalAmount.ToString("F2");
            }
            finally
            {
                _isUpdatingAmount = false;
            }
        }

        private async void OnAddItemClicked(object sender, EventArgs e)
        {
            if (selectedProduct != null &&
                double.TryParse(FinalAmountEntry.Text, out double finalAmt) &&
                int.TryParse(QuantityEntry.Text, out int quantity) &&
                quantity > 0)
            {
                var item = new SaleItem
                {
                    ProductId = selectedProduct.Id,
                    ProductName = selectedProduct.Name,
                    MRP = selectedProduct.MRP,
                    Quantity = quantity,
                    Discount = double.TryParse(DiscountEntry.Text, out var d) ? d : 0,
                    FinalAmount = finalAmt
                };

                saleItems.Add(item);
                RefreshCollection();
                UpdateTotal();
                ClearInputs();
            }
            else
            {
                await DisplayAlert("Error", "Please select product first and enter valid quantity.", "OK");
            }
        }

        private void OnDeleteItemClicked(object sender, EventArgs e)
        {
            if ((sender as Button)?.CommandParameter is SaleItem item)
            {
                saleItems.Remove(item);
                RefreshCollection();
                UpdateTotal();
            }
        }

        private void OnEditItemClicked(object sender, EventArgs e)
        {
            if ((sender as Button)?.CommandParameter is SaleItem item)
            {
                ProductIdEntry.Text = item.ProductId.ToString();
                ProductNameEntry.Text = item.ProductName;
                MRPEntry.Text = item.MRP.ToString("F2");
                DiscountEntry.Text = item.Discount.ToString("F2");
                FinalAmountEntry.Text = item.FinalAmount.ToString("F2");
                QuantityEntry.Text = item.Quantity.ToString();
                selectedProduct = allProducts.FirstOrDefault(p => p.Id == item.ProductId);

                saleItems.Remove(item);
                RefreshCollection();
                UpdateTotal();
            }
        }
        private async void OnProductIdOrNameUnfocused(object sender, FocusEventArgs e)
        {
            if (_isLookupInProgress) return;   // <-- FIX: prevent re-entrancy
            _isLookupInProgress = true;

            try
            {
                string idInput = ProductIdEntry.Text?.Trim();
                string nameInput = ProductNameEntry.Text?.Trim();

                if (string.IsNullOrWhiteSpace(idInput) && string.IsNullOrWhiteSpace(nameInput))
                {
                    // रिकामं असेल तर फक्त क्लिअर करून बाहेर
                    selectedProduct = null;
                    MRPEntry.Text = "";
                    DiscountEntry.Text = "0";
                    QuantityEntry.Text = "1";
                    FinalAmountEntry.Text = "";
                    return;
                }

                var products = await _databaseService.GetProductsAsync();

                selectedProduct = products.FirstOrDefault(p =>
                    (!string.IsNullOrEmpty(idInput) && p.Id.ToString() == idInput) ||
                    (!string.IsNullOrEmpty(nameInput) && p.Name.Equals(nameInput, StringComparison.OrdinalIgnoreCase))
                );

                if (selectedProduct != null)
                {
                    ProductIdEntry.Text = selectedProduct.Id.ToString();
                    ProductNameEntry.Text = selectedProduct.Name;
                    MRPEntry.Text = selectedProduct.MRP.ToString("F2");
                    if (string.IsNullOrWhiteSpace(DiscountEntry.Text)) DiscountEntry.Text = "0";
                    if (string.IsNullOrWhiteSpace(QuantityEntry.Text) || QuantityEntry.Text == "0") QuantityEntry.Text = "1";
                    RecalculateFinalAmount();
                }
                else
                {
                    // <-- FIX: not found -> clear + refocus
                    selectedProduct = null;
                    MRPEntry.Text = "";
                    FinalAmountEntry.Text = "";
                    await DisplayAlert("Not Found", "Product not found.", "OK");
                    Device.BeginInvokeOnMainThread(() =>
                    {
                        if (sender is Entry entry) entry.Focus();
                    });
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
            finally
            {
                _isLookupInProgress = false;
            }
        }
        private async void OnPrintClicked(object sender, EventArgs e)
        {
            try
            {
                string fileName = $"Bill_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string filePath = FilePathHelper.GetExportFilePath(fileName, "Bills");

                GenerateBillPdf(filePath);

                bool isPrinterConnected = true; // TODO: actual check लाव

                if (!isPrinterConnected)
                {
                    await DisplayAlert("Printer Not Found", "No printer connected. Please connect printer first.", "OK");
                    return;
                }

#if WINDOWS
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true,
                    Verb = "print"
                };
                System.Diagnostics.Process.Start(psi);
                await DisplayAlert("Success", "Bill sent to printer.", "OK");
#elif ANDROID
                var shareRequest = new ShareFileRequest
                {
                    Title = "Print Bill",
                    File = new ShareFile(filePath)
                };
                await Share.RequestAsync(shareRequest);
                await DisplayAlert("Success", "Bill sent to printer app.", "OK");
#else
                await DisplayAlert("Error", "Printing not supported on this platform.", "OK");
#endif
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Print failed: {ex.Message}", "OK");
            }
        }



        // ✅ Save Bill with PaymentStatus + BillNo
        private async void OnSaveSaleClicked(object sender, EventArgs e)
        {
            if (saleItems.Count == 0)
            {
                await DisplayAlert("Error", "Please add items to the bill.", "OK");
                return;
            }

            if (string.IsNullOrWhiteSpace(CustomerNameEntry.Text))
            {
                await DisplayAlert("Validation", "Please enter customer name.", "OK");
                return;
            }

            string contact = ContactEntry.Text?.Trim();
            if (!string.IsNullOrEmpty(contact) && contact.Length != 10)
            {
                await DisplayAlert("Validation", "Contact number must be exactly 10 digits.", "OK");
                return;
            }

            if (PaymentStatusPicker.SelectedItem == null)
            {
                await DisplayAlert("Validation", "Please select payment status.", "OK");
                return;
            }

            var allProductsSnapshot = await _databaseService.GetProductsAsync();
            foreach (var item in saleItems)
            {
                var product = allProductsSnapshot.FirstOrDefault(p => p.Id == item.ProductId);
                if (product == null || product.Stock < item.Quantity)
                {
                    await DisplayAlert("Stock Error", $"Not enough stock for {item.ProductName}.", "OK");
                    return;
                }
            }

            // ✅ BillNo generate करा
            currentBillNo = await _databaseService.GenerateBillNoAsync();

            var bill = new Bill
            {
                BillNo = currentBillNo,
                CustomerName = CustomerNameEntry.Text.Trim(),
                ContactNumber = contact,
                BillDate = SaleDatePicker.Date,
                TotalAmount = saleItems.Sum(i => i.FinalAmount),
                PaymentMode = PaymentStatusPicker.SelectedItem.ToString()
            };

            var billItems = saleItems.Select(i => new BillItem
            {
                BillNo = currentBillNo,
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                MRP = i.MRP,
                Discount = i.Discount,
                FinalAmount = i.FinalAmount
            }).ToList();

            await _databaseService.SaveBillAsync(bill, billItems);

            await DisplayAlert("Success", $"Bill Saved ✅\nBill No: {currentBillNo}", "OK");

            saleItems.Clear();
            RefreshCollection();
            UpdateTotal();
            ClearInputs();
            CustomerNameEntry.Text = string.Empty;
            ContactEntry.Text = string.Empty;
            PaymentStatusPicker.SelectedItem = null;
        }

        private void RefreshCollection()
        {
            SaleItemsCollectionView.ItemsSource = null;
            SaleItemsCollectionView.ItemsSource = saleItems;
        }

        private void UpdateTotal()
        {
            totalAmountLabel.Text = $"Total: ₹{saleItems.Sum(i => i.FinalAmount):F2}";
        }

        // ✅ PDF Generator (Now with BillNo + PaymentStatus)
        private void GenerateBillPdf(string filePath)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);

                    page.Header()
                        .Text("🧾 Sakhi Collection Bill")
                        .FontSize(20).Bold().AlignCenter();

                    page.Content().Column(col =>
                    {
                        col.Item().Text($"Bill No: {currentBillNo}");
                        col.Item().Text($"Customer: {CustomerNameEntry.Text}");
                        col.Item().Text($"Contact: {ContactEntry.Text}");
                        col.Item().Text($"Date: {DateTime.Now:dd/MM/yyyy}");
                        col.Item().Text($"Payment Status: {PaymentStatusPicker.SelectedItem}");
                        col.Item().LineHorizontal(1);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });

                            table.Header(header =>
                            {
                                header.Cell().Text("Product ID").Bold();
                                header.Cell().Text("Product").Bold();
                                header.Cell().Text("MRP").Bold();
                                header.Cell().Text("Qty").Bold();
                                header.Cell().Text("Final Amt").Bold();
                            });

                            foreach (var item in saleItems)
                            {
                                table.Cell().Text(item.ProductId.ToString());
                                table.Cell().Text(item.ProductName);
                                table.Cell().Text(item.MRP.ToString("0.00"));
                                table.Cell().Text(item.Quantity.ToString());
                                table.Cell().Text(item.FinalAmount.ToString("0.00"));
                            }
                        });

                        col.Item().LineHorizontal(1);
                        col.Item().AlignRight().Text($"Total: ₹{saleItems.Sum(i => i.FinalAmount):0.00}").Bold();
                    });

                    page.Footer()
                        .AlignCenter()
                        .Text("आपल्या विश्वासासाठी मनःपूर्वक आभार🙏🏻 – पुन्हा भेटूया फक्त सखी कलेक्शन मध्ये.");
                });
            });

            document.GeneratePdf(filePath);
        }

        // ✅ Export Button
        private async void OnExportClicked(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(currentBillNo))
                {
                    await DisplayAlert("Error", "Please save the bill first before exporting.", "OK");
                    return;
                }
                string customerName = CustomerNameEntry.Text?.Trim();
                if (string.IsNullOrWhiteSpace(customerName))
                    customerName = "Unknown";

                string fileName = $"Bill_{customerName}_{currentBillNo}.pdf";
                string filePath = FilePathHelper.GetExportFilePath(fileName, "Bills");

                GenerateBillPdf(filePath);

                await DisplayAlert("Export", $"Bill saved at:\n{filePath}", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Export failed: {ex.Message}", "OK");
            }
        }

        //private async void OnSearchBillClicked(object sender, EventArgs e)
        //{
        //    // इथे search logic टाक
        //    string billNo = await DisplayPromptAsync("Search Bill", "Enter Bill Number:");
        //    if (!string.IsNullOrWhiteSpace(billNo))
        //    {
        //        var bill = await App.Database.GetBillAsync(billNo);
        //        if (bill != null)
        //        {
        //            await DisplayAlert("Bill Found", $"Customer: {bill.CustomerName}\nAmount: {bill.TotalAmount}\nStatus: {bill.PaymentMode}", "OK");
        //        }
        //        else
        //        {
        //            await DisplayAlert("Not Found", "No bill found with that number.", "OK");
        //        }
        //    }
        //}
        private async void OnSearchBillClicked(object sender, EventArgs e)
        {
            try
            {
                string billNo = SearchBillEntry.Text?.Trim();

                if (string.IsNullOrWhiteSpace(billNo))
                {
                    await DisplayAlert("Error", "Please enter Bill No.", "OK");
                    return;
                }

                // ✅ Bill शोधा
                var bill = await App.Database.GetBillAsync(billNo);
                if (bill == null)
                {
                    await DisplayAlert("Not Found", $"No bill found with number {billNo}.", "OK");
                    return;
                }

                // ✅ Bill details UI मध्ये भरा
                CustomerNameEntry.Text = bill.CustomerName;
                ContactEntry.Text = bill.ContactNumber;
                totalAmountLabel.Text = bill.TotalAmount.ToString("F2");
                PaymentStatusPicker.SelectedItem = bill.PaymentMode;

                // ✅ Bill Items लोड करा
                var billItems = await App.Database.GetBillItemsAsync(billNo);

                BillItemsCollection.Clear();
                foreach (var item in billItems)
                {
                    BillItemsCollection.Add(item);
                }

                if (BillItemsCollection.Count == 0)
                {
                    await DisplayAlert("Notice", "No items found for this bill.", "OK");
                }
                else
                {
                    await DisplayAlert("Success", $"Bill {billNo} loaded successfully.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load bill.\n{ex.Message}", "OK");
            }
        }





        private void ClearInputs()
        {
            ProductIdEntry.Text = string.Empty;
            ProductNameEntry.Text = string.Empty;
            MRPEntry.Text = string.Empty;
            DiscountEntry.Text = "0";
            QuantityEntry.Text = "1";
            FinalAmountEntry.Text = string.Empty;
            selectedProduct = null;
        }
    }
}
