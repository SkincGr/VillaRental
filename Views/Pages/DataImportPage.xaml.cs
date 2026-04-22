using VillaRentalApp.Services;
using VillaRentalApp.Tools;

namespace VillaRentalApp.Views.Pages
{
    public partial class DataImportPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;
        private string? _selectedFilePath;

        public DataImportPage(SQLiteService sqliteService, AppwriteService appwriteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _appwriteService = appwriteService;
            
            // Set initial message
            FilePathLabel.Text = "No file selected - Click 'Choose Excel File' button";
        }

        private async void OnChooseFileClicked(object sender, EventArgs e)
        {
            try
            {
                var customFileType = new FilePickerFileType(
                    new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        { DevicePlatform.Android, new[] { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "application/vnd.ms-excel" } },
                        { DevicePlatform.iOS, new[] { "org.openxmlformats.spreadsheetml.sheet", "com.microsoft.excel.xls" } },
                        { DevicePlatform.WinUI, new[] { ".xlsx", ".xls" } },
                        { DevicePlatform.MacCatalyst, new[] { "org.openxmlformats.spreadsheetml.sheet", "com.microsoft.excel.xls" } }
                    });

                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    FileTypes = customFileType,
                    PickerTitle = "Select Excel File (DataAll.xlsx)"
                });

                if (result != null)
                {
                    _selectedFilePath = result.FullPath;
                    FilePathLabel.Text = result.FileName;
                    FilePathLabel.TextColor = Colors.Green;
                    
                    await DisplayAlert("File Selected", 
                        $"Selected: {result.FileName}\n\nNow click 'Import Data' to import.", 
                        "OK");
                }
                else
                {
                    // User cancelled - do nothing, just return
                    return;
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to pick file: {ex.Message}", "OK");
            }
        }

        private async void OnImportClicked(object sender, EventArgs e)
        {
            try
            {
                // Check if file is selected
                if (string.IsNullOrEmpty(_selectedFilePath))
                {
                    await DisplayAlert("No File Selected", 
                        "Please click 'Choose Excel File' button first to select your DataAll.xlsx file.",
                        "OK");
                    return;
                }

                // Check if file exists
                if (!File.Exists(_selectedFilePath))
                {
                    await DisplayAlert("File Not Found", 
                        $"The selected file no longer exists. Please select it again.",
                        "OK");
                    _selectedFilePath = null;
                    FilePathLabel.Text = "No file selected";
                    FilePathLabel.TextColor = Colors.Gray;
                    return;
                }

                var confirm = await DisplayAlert("Confirm Import",
                    $"Import data from:\n{Path.GetFileName(_selectedFilePath)}\n\nThis will add all data from the Excel file. Continue?",
                    "Yes, Import",
                    "Cancel");

                if (!confirm) return;

                // Show progress
                ProgressFrame.IsVisible = true;
                ResultsFrame.IsVisible = false;
                ProgressLabel.Text = "Starting import...";

                // Create importer
                var importer = new DataImporter(_sqliteService, _appwriteService);

                // Import data
                var result = await Task.Run(async () => await importer.ImportFromExcelAsync(_selectedFilePath));

                // Hide progress
                ProgressFrame.IsVisible = false;

                // Show results
                ResultsFrame.IsVisible = true;
                
                if (result.Success)
                {
                    ResultsTitleLabel.Text = "✅ Import Successful!";
                    ResultsTitleLabel.TextColor = Colors.Green;
                    ResultsFrame.BackgroundColor = Color.FromArgb("#E8F5E9");
                    ResultsFrame.BorderColor = Color.FromArgb("#4CAF50");
                }
                else
                {
                    ResultsTitleLabel.Text = "❌ Import Failed";
                    ResultsTitleLabel.TextColor = Colors.Red;
                    ResultsFrame.BackgroundColor = Color.FromArgb("#FFEBEE");
                    ResultsFrame.BorderColor = Color.FromArgb("#EF5350");
                }

                NationalitiesLabel.Text = result.NationalitiesImported.ToString();
                PlatformsLabel.Text = result.PlatformsImported.ToString();
                CustomersLabel.Text = result.CustomersImported.ToString();
                ReservationsLabel.Text = result.ReservationsImported.ToString();
                SyncLabel.Text = result.SyncedToAppwrite ? "✅ Yes" : "❌ No";
                SyncLabel.TextColor = result.SyncedToAppwrite ? Colors.Green : Colors.Red;

                if (result.Errors.Any())
                {
                    ErrorsLabel.IsVisible = true;
                    ErrorsLabel.Text = $"Errors ({result.Errors.Count}):\n" + string.Join("\n", result.Errors.Take(5));
                    if (result.Errors.Count > 5)
                        ErrorsLabel.Text += $"\n... and {result.Errors.Count - 5} more";
                }

                if (result.Success)
                {
                    await DisplayAlert("Success!", 
                        $"Imported:\n" +
                        $"• {result.NationalitiesImported} nationalities\n" +
                        $"• {result.PlatformsImported} platforms\n" +
                        $"• {result.CustomersImported} customers\n" +
                        $"• {result.ReservationsImported} reservations",
                        "Great!");
                }
            }
            catch (Exception ex)
            {
                ProgressFrame.IsVisible = false;
                await DisplayAlert("Error", $"Import failed: {ex.Message}", "OK");
            }
        }

        private async void OnViewSQLiteClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//sqlitedata");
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
