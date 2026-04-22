using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class SQLiteDataPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;

        public SQLiteDataPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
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

            try
            {
                // Get all reservations from SQLite
                var reservations = await _sqliteService.GetReservationsAsync();

                // Update UI
                ReservationsCollectionView.ItemsSource = reservations;
                CountLabel.Text = reservations.Count.ToString();

                // Show message if empty
                if (reservations.Count == 0)
                {
                    ErrorFrame.IsVisible = true;
                    ErrorLabel.Text = "Δεν βρέθηκαν κρατήσεις στη SQLite. Κάνε sync από Appwrite ή πρόσθεσε δεδομένα.";
                    ErrorFrame.BackgroundColor = Color.FromArgb("#FFF3E0");
                    ErrorFrame.BorderColor = Color.FromArgb("#FFE0B2");
                    ErrorLabel.TextColor = Color.FromArgb("#E65100");
                }
            }
            catch (Exception ex)
            {
                ErrorFrame.IsVisible = true;
                ErrorLabel.Text = $"Σφάλμα: {ex.Message}";
                CountLabel.Text = "0";
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private async void OnViewAppwriteClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//appwritedata");
        }

        private async void OnSyncManagerClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//syncmanager");
        }
    }
}
