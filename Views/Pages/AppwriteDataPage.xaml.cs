using VillaRentalApp.Services;
using VillaRentalApp.Models;

namespace VillaRentalApp.Views.Pages
{
    public partial class AppwriteDataPage : ContentPage
    {
        private readonly AppwriteService _appwriteService;

        public AppwriteDataPage(AppwriteService appwriteService)
        {
            InitializeComponent();
            _appwriteService = appwriteService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDataAsync();
        }

        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            LoadingIndicator.IsRunning = true;
            ErrorFrame.IsVisible = false;
            StatusIcon.Text = "⏳";
            StatusLabel.Text = "Fetching from Appwrite...";

            try
            {
                // Get all reservations from Appwrite
                var reservations = await _appwriteService.GetReservationsAsync();

                // Update UI
                ReservationsCollectionView.ItemsSource = reservations;
                CountLabel.Text = reservations.Count.ToString();

                // Update status
                StatusIcon.Text = "✅";
                StatusLabel.Text = $"Connected! Last fetch: {DateTime.Now:HH:mm:ss}";
                StatusFrame.BackgroundColor = Color.FromArgb("#E8F5E9");
                StatusFrame.BorderColor = Color.FromArgb("#A5D6A7");
                StatusLabel.TextColor = Color.FromArgb("#2E7D32");

                // Show message if empty
                if (reservations.Count == 0)
                {
                    ErrorFrame.IsVisible = true;
                    ErrorLabel.Text = "Δεν βρέθηκαν κρατήσεις στο Appwrite. Πρόσθεσε δεδομένα από το Appwrite Console.";
                    ErrorFrame.BackgroundColor = Color.FromArgb("#FFF3E0");
                    ErrorFrame.BorderColor = Color.FromArgb("#FFE0B2");
                    ErrorLabel.TextColor = Color.FromArgb("#E65100");
                }
            }
            catch (Exception ex)
            {
                // Update error status
                StatusIcon.Text = "❌";
                StatusLabel.Text = "Connection failed";
                StatusFrame.BackgroundColor = Color.FromArgb("#FFEBEE");
                StatusFrame.BorderColor = Color.FromArgb("#FFCDD2");
                StatusLabel.TextColor = Color.FromArgb("#C62828");

                // Show error details
                ErrorFrame.IsVisible = true;
                ErrorLabel.Text = $"Σφάλμα σύνδεσης με Appwrite:\n\n{ex.Message}\n\nΕλέγξτε:\n• Appwrite endpoint\n• Project ID\n• Database ID\n• Network connection";
                CountLabel.Text = "0";
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }
    }
}
