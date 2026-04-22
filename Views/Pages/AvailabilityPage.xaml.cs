using VillaRentalApp.Services;
using VillaRentalApp.Models;
using System.Globalization;

namespace VillaRentalApp.Views.Pages
{
    public class AvailablePeriod
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int Days { get; set; }
        public string MonthName { get; set; } = "";
    }

    public partial class AvailabilityPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private int _currentYear;
        private RentalSettings _settings = new();

        public AvailabilityPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _currentYear = DateTime.Now.Year;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                _settings = await _sqliteService.GetRentalSettingsAsync();
                await CalculateAvailabilityAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
        }

        private async Task CalculateAvailabilityAsync()
        {
            YearLabel.Text = _currentYear.ToString();

            // Get reservations for the year
            var reservations = await _sqliteService.GetReservationsByYearAsync(_currentYear);

            // Build occupied days set
            var occupiedDays = new HashSet<DateTime>();
            foreach (var res in reservations)
            {
                for (var date = res.StartDate.Date; date <= res.EndDate.Date; date = date.AddDays(1))
                {
                    if (date.Year == _currentYear)
                    {
                        occupiedDays.Add(date);
                    }
                }
            }

            // Find available periods within rental season
            var availablePeriods = new List<AvailablePeriod>();
            int totalSeasonDays = 0;
            int totalAvailableDays = 0;

            for (int month = _settings.SeasonStartMonth; month <= _settings.SeasonEndMonth; month++)
            {
                var daysInMonth = DateTime.DaysInMonth(_currentYear, month);
                totalSeasonDays += daysInMonth;

                var currentPeriod = new AvailablePeriod
                {
                    StartDate = DateTime.MinValue,
                    Days = 0
                };

                for (int day = 1; day <= daysInMonth; day++)
                {
                    var date = new DateTime(_currentYear, month, day);

                    if (!occupiedDays.Contains(date))
                    {
                        totalAvailableDays++;

                        if (currentPeriod.StartDate == DateTime.MinValue)
                        {
                            // Start new period
                            currentPeriod.StartDate = date;
                            currentPeriod.Days = 1;
                        }
                        else
                        {
                            // Continue period
                            currentPeriod.Days++;
                        }
                    }
                    else
                    {
                        // End current period if it meets minimum days
                        if (currentPeriod.Days >= _settings.MinimumRentalDays)
                        {
                            currentPeriod.EndDate = currentPeriod.StartDate.AddDays(currentPeriod.Days - 1);
                            currentPeriod.MonthName = currentPeriod.StartDate.ToString("MMMM", CultureInfo.InvariantCulture);
                            availablePeriods.Add(currentPeriod);
                        }

                        // Reset period
                        currentPeriod = new AvailablePeriod
                        {
                            StartDate = DateTime.MinValue,
                            Days = 0
                        };
                    }
                }

                // Check if period extends to end of month
                if (currentPeriod.Days >= _settings.MinimumRentalDays)
                {
                    currentPeriod.EndDate = currentPeriod.StartDate.AddDays(currentPeriod.Days - 1);
                    currentPeriod.MonthName = currentPeriod.StartDate.ToString("MMMM", CultureInfo.InvariantCulture);
                    availablePeriods.Add(currentPeriod);
                }
            }

            // Update summary
            TotalDaysLabel.Text = totalSeasonDays.ToString();
            AvailableDaysLabel.Text = totalAvailableDays.ToString();
            AvailablePeriodsLabel.Text = availablePeriods.Count.ToString();

            // Update settings info
            var seasonStart = new DateTime(2000, _settings.SeasonStartMonth, 1).ToString("MMMM", CultureInfo.InvariantCulture);
            var seasonEnd = new DateTime(2000, _settings.SeasonEndMonth, 1).ToString("MMMM", CultureInfo.InvariantCulture);
            SettingsInfoLabel.Text = $"Season: {seasonStart} - {seasonEnd} | Min: {_settings.MinimumRentalDays} days";

            // Display periods
            DisplayAvailablePeriods(availablePeriods);
        }

        private void DisplayAvailablePeriods(List<AvailablePeriod> periods)
        {
            PeriodsContainer.Children.Clear();

            if (periods.Count == 0)
            {
                var noDataLabel = new Label
                {
                    Text = "Δεν υπάρχουν διαθέσιμα κενά διαστήματα που πληρούν τα κριτήρια",
                    FontSize = 14,
                    TextColor = Colors.Gray,
                    HorizontalOptions = LayoutOptions.Center,
                    Margin = new Thickness(20)
                };
                PeriodsContainer.Children.Add(noDataLabel);
                return;
            }

            foreach (var period in periods.OrderBy(p => p.StartDate))
            {
                var frame = new Frame
                {
                    Padding = 12,
                    CornerRadius = 10,
                    HasShadow = true,
                    BackgroundColor = Colors.White,
                    BorderColor = Color.FromArgb("#4CAF50")
                };

                var grid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition { Width = GridLength.Auto },
                        new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    RowDefinitions = new RowDefinitionCollection
                    {
                        new RowDefinition { Height = GridLength.Auto },
                        new RowDefinition { Height = GridLength.Auto }
                    },
                    ColumnSpacing = 10,
                    RowSpacing = 5
                };

                // Month badge
                var monthBadge = new Frame
                {
                    BackgroundColor = Color.FromArgb("#4CAF50"),
                    Padding = new Thickness(8, 4),
                    CornerRadius = 5,
                    HasShadow = false
                };
                monthBadge.Content = new Label
                {
                    Text = period.MonthName,
                    FontSize = 11,
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold
                };
                grid.Add(monthBadge, 0, 0);

                // Date range
                var dateLabel = new Label
                {
                    Text = $"{period.StartDate:dd/MM} - {period.EndDate:dd/MM/yyyy}",
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    VerticalOptions = LayoutOptions.Center
                };
                grid.Add(dateLabel, 1, 0);

                // Days badge
                var daysBadge = new Frame
                {
                    BackgroundColor = Color.FromArgb("#2196F3"),
                    Padding = new Thickness(8, 4),
                    CornerRadius = 5,
                    HasShadow = false
                };
                daysBadge.Content = new Label
                {
                    Text = $"{period.Days} days",
                    FontSize = 11,
                    TextColor = Colors.White,
                    FontAttributes = FontAttributes.Bold
                };
                grid.Add(daysBadge, 2, 0);

                // Additional info
                var infoLabel = new Label
                {
                    Text = $"✅ Διαθέσιμο για κράτηση (>{_settings.MinimumRentalDays} ημέρες)",
                    FontSize = 12,
                    TextColor = Colors.Gray
                };
                grid.Add(infoLabel, 0, 1);
                Grid.SetColumnSpan(infoLabel, 3);

                frame.Content = grid;
                PeriodsContainer.Children.Add(frame);
            }
        }

        private void OnPreviousYearClicked(object sender, EventArgs e)
        {
            _currentYear--;
            _ = CalculateAvailabilityAsync();
        }

        private void OnNextYearClicked(object sender, EventArgs e)
        {
            _currentYear++;
            _ = CalculateAvailabilityAsync();
        }
    }
}
