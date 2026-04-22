using VillaRentalApp.Views.Pages;
using VillaRentalApp.Services;
using VillaRentalApp.ViewModels;

namespace VillaRentalApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // Start with LoginPage
            var appwriteService = new AppwriteService();
            var secureStorageService = new SecureStorageService();
            var loginViewModel = new LoginViewModel(appwriteService, secureStorageService);
            var loginPage = new LoginPage(loginViewModel);
            
            MainPage = new NavigationPage(loginPage)
            {
                BarBackgroundColor = Color.FromArgb("#673AB7"),
                BarTextColor = Colors.White
            };
        }
    }
}
