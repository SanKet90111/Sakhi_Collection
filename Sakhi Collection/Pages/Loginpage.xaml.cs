using Sakhi_Collection;

namespace Sakhi_Collection.Pages;

public partial class LoginPage : ContentPage
{
    private const string validUsername = "admin";
    private const string validPassword = "1234";

    public LoginPage()
    {
        InitializeComponent();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        string username = usernameEntry.Text?.Trim();
        string password = passwordEntry.Text;

        if (username == validUsername && password == validPassword)
        {
            errorLabel.IsVisible = false;
            await Navigation.PushAsync(new Dashboard()); // After successful login, navigate to the MainPage.
        }
        else
        {
            errorLabel.Text = "Incorrect username or password.";
            errorLabel.IsVisible = true;
        }
    }

    private async void OnForgotPasswordTapped(object sender, EventArgs e)
    {
        await DisplayAlert("Forgot Password", "Please contact the admin.", "OK");
    }
}
