using VillaRentalApp.Services;
using VillaRentalApp.Models;
using VillaRentalApp.ViewModels;

namespace VillaRentalApp.Views.Pages
{
    public partial class SettingsPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private readonly NotificationService _notificationService;
        private readonly TaxBracketViewModel _taxBracketViewModel;
        private readonly ISecureStorageService _secureStorageService;
        private RentalSettings _settings = new();
        private int _currentMinDays = 5;
        private bool _isLoading = false;

        public SettingsPage(SQLiteService sqliteService, NotificationService notificationService, TaxBracketViewModel taxBracketViewModel, ISecureStorageService secureStorageService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _notificationService = notificationService;
            _taxBracketViewModel = taxBracketViewModel;
            _secureStorageService = secureStorageService;
            
            // Set BindingContext for TaxBracketSettings component
            // sos TaxBracketSettings.BindingContext = _taxBracketViewModel;
            
            // Populate day pickers (1-31)
            var days = new List<string>();
            for (int i = 1; i <= 31; i++)
            {
                days.Add(i.ToString());
            }
            SeasonStartDayPicker.ItemsSource = days;
            SeasonEndDayPicker.ItemsSource = days;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadSettingsAsync();
            await UpdateNotificationCountAsync();
        }

        private async Task LoadSettingsAsync()
        {
            _isLoading = true;
            try
            {
                _settings = await _sqliteService.GetRentalSettingsAsync();

                // Set season start
                SeasonStartDayPicker.SelectedIndex = _settings.SeasonStartDay - 1;
                SeasonStartMonthPicker.SelectedIndex = _settings.SeasonStartMonth - 1;

                // Set season end
                SeasonEndDayPicker.SelectedIndex = _settings.SeasonEndDay - 1;
                SeasonEndMonthPicker.SelectedIndex = _settings.SeasonEndMonth - 1;

                // Set minimum days
                _currentMinDays = _settings.MinimumRentalDays;
                UpdateMinDaysLabel();

                // Update preview
                UpdateSeasonPreview();

                // Load sender email from secure storage
                var senderEmail = await _secureStorageService.GetSenderEmailAsync();
                SenderEmailEntry.Text = senderEmail ?? string.Empty;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load settings: {ex.Message}", "OK");
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void OnSeasonChanged(object sender, EventArgs e)
        {
            if (!_isLoading)
            {
                UpdateSeasonPreview();
            }
        }

        private void UpdateSeasonPreview()
        {
            if (SeasonStartDayPicker.SelectedIndex >= 0 && SeasonStartMonthPicker.SelectedIndex >= 0 &&
                SeasonEndDayPicker.SelectedIndex >= 0 && SeasonEndMonthPicker.SelectedIndex >= 0)
            {
                var startDay = SeasonStartDayPicker.SelectedIndex + 1;
                var startMonth = SeasonStartMonthPicker.SelectedItem?.ToString() ?? "April";
                var endDay = SeasonEndDayPicker.SelectedIndex + 1;
                var endMonth = SeasonEndMonthPicker.SelectedItem?.ToString() ?? "October";
                
                SeasonPreviewLabel.Text = $"Season: {startDay} {startMonth} - {endDay} {endMonth}";
            }
        }

        private void OnMinusDaysClicked(object sender, EventArgs e)
        {
            if (_currentMinDays > 1)
            {
                _currentMinDays--;
                UpdateMinDaysLabel();
            }
        }

        private void OnPlusDaysClicked(object sender, EventArgs e)
        {
            if (_currentMinDays < 30)
            {
                _currentMinDays++;
                UpdateMinDaysLabel();
            }
        }

        private void UpdateMinDaysLabel()
        {
            MinDaysLabel.Text = $"{_currentMinDays} day{(_currentMinDays > 1 ? "s" : "")}";
        }

        private void OnSenderEmailChanged(object sender, TextChangedEventArgs e)
        {
            // Optional: Add real-time validation here if needed
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            try
            {
                // Validate season
                var startDay = SeasonStartDayPicker.SelectedIndex + 1;
                var startMonth = SeasonStartMonthPicker.SelectedIndex + 1;
                var endDay = SeasonEndDayPicker.SelectedIndex + 1;
                var endMonth = SeasonEndMonthPicker.SelectedIndex + 1;

                // Create dates to validate
                var currentYear = DateTime.Now.Year;
                var seasonStart = new DateTime(currentYear, startMonth, Math.Min(startDay, DateTime.DaysInMonth(currentYear, startMonth)));
                var seasonEnd = new DateTime(currentYear, endMonth, Math.Min(endDay, DateTime.DaysInMonth(currentYear, endMonth)));

                if (seasonStart >= seasonEnd)
                {
                    await DisplayAlert("Invalid Season", 
                        "Season start date must be before end date.", 
                        "OK");
                    return;
                }

                // Update settings
                _settings.SeasonStartDay = startDay;
                _settings.SeasonStartMonth = startMonth;
                _settings.SeasonEndDay = endDay;
                _settings.SeasonEndMonth = endMonth;
                _settings.MinimumRentalDays = _currentMinDays;

                // Save to database
                await _sqliteService.SaveRentalSettingsAsync(_settings);

                // Save sender email to secure storage
                var email = SenderEmailEntry.Text?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(email))
                {
                    await _secureStorageService.SaveSenderEmailAsync(email);
                }

                await DisplayAlert("Success", 
                    "Settings saved successfully!\n\nCalendars and analytics will use these settings.", 
                    "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to save settings: {ex.Message}", "OK");
            }
        }

        private async void OnScheduleNotificationsClicked(object sender, EventArgs e)
        {
            try
            {
                await _notificationService.ScheduleReservationRemindersAsync();
                await UpdateNotificationCountAsync();
                await DisplayAlert("Success", "Οι ειδοποιήσεις προγραμματίστηκαν επιτυχώς!", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to schedule notifications: {ex.Message}", "OK");
            }
        }

        private async void OnCancelNotificationsClicked(object sender, EventArgs e)
        {
            try
            {
                await _notificationService.CancelAllNotificationsAsync();
                await UpdateNotificationCountAsync();
                await DisplayAlert("Success", "Όλες οι ειδοποιήσεις ακυρώθηκαν", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to cancel notifications: {ex.Message}", "OK");
            }
        }

        private async Task UpdateNotificationCountAsync()
        {
            var count = await _notificationService.GetScheduledNotificationsCountAsync();
            ScheduledNotificationsLabel.Text = count.ToString();
        }
    }
}
