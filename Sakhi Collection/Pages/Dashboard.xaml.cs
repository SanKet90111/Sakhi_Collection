using Microsoft.Maui.Controls;

namespace Sakhi_Collection.Pages
{
    public partial class Dashboard : ContentPage
    {
        public Dashboard()
        {
            InitializeComponent();
        }

        private async void OnProductsClicked(object sender, EventArgs e)
        {
             await Navigation.PushAsync(new ProductPage());
        }

        private async void OnSalesClicked(object sender, EventArgs e)
        {
             await Navigation.PushAsync(new SalesPage());
        }

        private async void OnStockClicked(object sender, EventArgs e)
        {
            // await Navigation.PushAsync(new StockReportPage());
        }

        private async void OnPayoutsClicked(object sender, EventArgs e)
        {
            // await Navigation.PushAsync(new PayoutsPage());
        }

        private async void OnCustomersClicked(object sender, EventArgs e)
        {
            // await Navigation.PushAsync(new CustomersPage());
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            bool answer = await DisplayAlert("Logout", "Are you sure you want to logout?", "Yes", "No");
            if (answer)
            {
                await Navigation.PopToRootAsync(); // goes back to login page
            }
        }
    }
}
