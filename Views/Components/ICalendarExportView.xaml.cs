using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Components
{
    public partial class ICalendarExportView : ContentView
    {
        private readonly ICalendarExportService _exportService;

        public ICalendarExportView()
        {
            InitializeComponent();
            
            // Get service from dependency injection
            _exportService = Application.Current?.Handler?.MauiContext?.Services
                .GetService<ICalendarExportService>() ?? throw new InvalidOperationException("ICalendarExportService not found");
        }

        private async void OnExportClicked(object sender, EventArgs e)
        {
            try
            {
                ExportButton.IsEnabled = false;
                ExportButton.Text = "Exporting...";

                ShowStatus("📤 Exporting...", "Creating .ics file", "#2196F3");

                var success = await _exportService.ExportAndShareAsync();

                if (success)
                {
                    ShowStatus("✅ Success", "Calendar file ready to share!", "#4CAF50");
                }
                else
                {
                    ShowStatus("❌ Error", "Export failed", "#F44336");
                    await Application.Current.MainPage.DisplayAlert("Error", "Failed to export calendar", "OK");
                }
            }
            catch (Exception ex)
            {
                ShowStatus("❌ Error", ex.Message, "#F44336");
                await Application.Current.MainPage.DisplayAlert("Error", $"Export failed: {ex.Message}", "OK");
            }
            finally
            {
                ExportButton.Text = "📤 Export & Share Calendar";
                ExportButton.IsEnabled = true;
            }
        }

        private void ShowStatus(string title, string detail, string colorHex)
        {
            StatusLabel.Text = title;
            StatusDetailLabel.Text = detail;
            StatusFrame.BackgroundColor = Color.FromArgb(colorHex);
            StatusLabel.TextColor = Colors.White;
            StatusDetailLabel.TextColor = Colors.White;
            StatusFrame.IsVisible = true;

            // Auto-hide after 5 seconds
            _ = Task.Delay(5000).ContinueWith(_ =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    StatusFrame.IsVisible = false;
                });
            });
        }
    }
}
