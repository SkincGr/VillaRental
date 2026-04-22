using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class SqlServerSyncPage : ContentPage
    {
        private readonly SqlServerService _sqlServerService;
        private readonly SQLiteService _sqliteService;

        public SqlServerSyncPage(SqlServerService sqlServerService, SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqlServerService = sqlServerService;
            _sqliteService = sqliteService;
        }

        private async void OnTestConnectionClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ServerEntry.Text) || 
                string.IsNullOrWhiteSpace(DatabaseEntry.Text) ||
                string.IsNullOrWhiteSpace(UsernameEntry.Text))
            {
                await DisplayAlert("Validation Error", "Please fill in all connection fields", "OK");
                return;
            }

            try
            {
                // Set connection string
                _sqlServerService.SetConnectionString(
                    ServerEntry.Text,
                    DatabaseEntry.Text,
                    UsernameEntry.Text,
                    PasswordEntry.Text ?? ""
                );

                // Test connection
                var success = await _sqlServerService.TestConnectionAsync();

                ConnectionStatusLabel.IsVisible = true;
                if (success)
                {
                    ConnectionStatusLabel.Text = "✅ Connection Successful!";
                    ConnectionStatusLabel.TextColor = Colors.Green;
                }
                else
                {
                    ConnectionStatusLabel.Text = "❌ Connection Failed";
                    ConnectionStatusLabel.TextColor = Colors.Red;
                }
            }
            catch (Exception ex)
            {
                ConnectionStatusLabel.IsVisible = true;
                ConnectionStatusLabel.Text = $"❌ Error: {ex.Message}";
                ConnectionStatusLabel.TextColor = Colors.Red;
            }
        }

        private async void OnExportClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ServerEntry.Text))
            {
                await DisplayAlert("Error", "Please configure and test connection first", "OK");
                return;
            }

            try
            {
                // Set connection string
                _sqlServerService.SetConnectionString(
                    ServerEntry.Text,
                    DatabaseEntry.Text,
                    UsernameEntry.Text,
                    PasswordEntry.Text ?? ""
                );

                // Show loading
                var loadingAlert = DisplayAlert("Exporting", "Exporting data to SQL Server...", "Cancel");

                // Export
                var (platforms, customers, nationalities, reservations) = 
                    await _sqlServerService.ExportToSqlServerAsync(_sqliteService);

                // Show results
                ResultsFrame.IsVisible = true;
                ResultsLabel.Text = $"📤 Export Complete!\n\n" +
                    $"Platforms: {platforms} exported\n" +
                    $"Customers: {customers} exported\n" +
                    $"Nationalities: {nationalities} exported\n" +
                    $"Reservations: {reservations} exported\n\n" +
                    $"Total: {platforms + customers + nationalities + reservations} records";

                await DisplayAlert("Success", 
                    $"Export completed successfully!\n\n" +
                    $"Total records exported: {platforms + customers + nationalities + reservations}", 
                    "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Export Error", 
                    $"Failed to export data:\n\n{ex.Message}", 
                    "OK");
            }
        }

        private async void OnImportClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ServerEntry.Text))
            {
                await DisplayAlert("Error", "Please configure and test connection first", "OK");
                return;
            }

            try
            {
                // Set connection string
                _sqlServerService.SetConnectionString(
                    ServerEntry.Text,
                    DatabaseEntry.Text,
                    UsernameEntry.Text,
                    PasswordEntry.Text ?? ""
                );

                // Show loading
                var loadingAlert = DisplayAlert("Importing", "Importing data from SQL Server...", "Cancel");

                // Import
                var (platforms, customers, nationalities, reservations) = 
                    await _sqlServerService.ImportFromSqlServerAsync(_sqliteService);

                // Show results
                ResultsFrame.IsVisible = true;
                ResultsLabel.Text = $"📥 Import Complete!\n\n" +
                    $"Platforms: {platforms} imported\n" +
                    $"Customers: {customers} imported\n" +
                    $"Nationalities: {nationalities} imported\n" +
                    $"Reservations: {reservations} imported\n\n" +
                    $"Total: {platforms + customers + nationalities + reservations} records";

                await DisplayAlert("Success", 
                    $"Import completed successfully!\n\n" +
                    $"Total records imported: {platforms + customers + nationalities + reservations}", 
                    "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Import Error", 
                    $"Failed to import data:\n\n{ex.Message}", 
                    "OK");
            }
        }
    }
}
