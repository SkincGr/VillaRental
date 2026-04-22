using VillaRentalApp.Services;
using VillaRentalApp.Models;
using System.Globalization;
 
namespace VillaRentalApp.Views.Pages
{
    public partial class YearlyCalendarPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private int _currentYear;
        private List<Reservation> _allReservations = new();
        private Dictionary<string, HashSet<int>> _reservationDays = new(); // "YYYY-MM" -> days
        private RentalSettings _settings = new();

        public YearlyCalendarPage(SQLiteService sqliteService)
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
                _allReservations = await _sqliteService.GetReservationsAsync();
                await LoadYearAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
        }

        private async Task LoadYearAsync()
        {
            YearLabel.Text = _currentYear.ToString();

            // Build reservation days dictionary
            _reservationDays.Clear();

            foreach (var reservation in _allReservations)
            {
                var start = reservation.StartDate;
                var end = reservation.EndDate;

                for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
                {
                    if (date.Year == _currentYear)
                    {
                        var key = $"{date.Year}-{date.Month:D2}";

                        if (!_reservationDays.ContainsKey(key))
                            _reservationDays[key] = new HashSet<int>();

                        _reservationDays[key].Add(date.Day);
                    }
                }
            }

            await CalculateStatisticsAsync();
            RenderMonths();
        }

        private async Task CalculateStatisticsAsync()
        {
            decimal NetFee = 0; decimal TaxAmmount = 0; decimal Tax = 0; decimal Profit = 0;
            try
            {
                var yearStart = new DateTime(_currentYear, 1, 1);
                var yearEnd = new DateTime(_currentYear, 12, 31);
                var summary = await _sqliteService.GetYearReservationSummaryAsync(_currentYear, false);

                if (summary == null)
                {
                    TotalReservationsLabel.Text = "0";
                    DaysBookedLabel.Text = "0";
                    TotalRevenueLabel.Text = "€0";
                    return;
                }
                 
                    TotalReservationsLabel.Text = summary.Rentals.ToString();
                    DaysBookedLabel.Text = summary.TotalDays.ToString();
                    TotalRevenueLabel.Text = $"€{summary.Profit:N0}";
                     
            }


            catch
            {
                TotalReservationsLabel.Text = "0";
                TotalRevenueLabel.Text = "€0";
                DaysBookedLabel.Text = "0.0%";
            }
        }

        private void RenderMonths()
        {
            MonthsGrid.Children.Clear();

            for (int month = 1; month <= 12; month++)
            {
                var monthFrame = CreateMonthFrame(month);

                // Calculate grid position (3 columns × 4 rows)
                int col = (month - 1) % 3;
                int row = (month - 1) / 3;

                MonthsGrid.Add(monthFrame, col, row);
            }
        }

        private Frame CreateMonthFrame(int month)
        {
            var frame = new Frame
            {
                Padding = 8,
                CornerRadius = 12,
                HasShadow = true,
                BackgroundColor = Colors.White,
                BorderColor = Color.FromArgb("#E0E0E0")
            };

            var mainLayout = new VerticalStackLayout
            {
                Spacing = 8
            };

            // Month name and count
            var firstDay = new DateTime(_currentYear, month, 1);
            var monthName = firstDay.ToString("MMMM", CultureInfo.InvariantCulture);

            var key = $"{_currentYear}-{month:D2}";
            var reservationCount = _reservationDays.ContainsKey(key) ? _reservationDays[key].Count : 0;

            var headerLayout = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Auto }
                }
            };

            var monthLabel = new Label
            {
                Text = monthName,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#512DA8"),
                VerticalOptions = LayoutOptions.Center
            };

            var countBadge = new Frame
            {
                BackgroundColor = reservationCount > 0 ? Color.FromArgb("#FBC02D") : Color.FromArgb("#E0E0E0"),
                Padding = new Thickness(6, 2),
                CornerRadius = 10,
                HasShadow = false,
                VerticalOptions = LayoutOptions.Center
            };

            countBadge.Content = new Label
            {
                Text = reservationCount.ToString(),
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center
            };

            headerLayout.Add(monthLabel, 0, 0);
            headerLayout.Add(countBadge, 1, 0);

            mainLayout.Add(headerLayout);

            // Mini calendar
            var miniCalendar = CreateMiniCalendar(month);
            mainLayout.Add(miniCalendar);

            frame.Content = mainLayout;

            // Add tap gesture to navigate to monthly view
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += (s, e) => OnMonthTapped(month);
            frame.GestureRecognizers.Add(tapGesture);

            return frame;
        }

        private Grid CreateMiniCalendar(int month)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
                },
                RowDefinitions = new RowDefinitionCollection
                {
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto },
                    new RowDefinition { Height = GridLength.Auto }
                },
                ColumnSpacing = 2,
                RowSpacing = 2
            };

            // Day headers
            string[] dayHeaders = { "S", "M", "T", "W", "T", "F", "S" };
            for (int i = 0; i < 7; i++)
            {
                var headerLabel = new Label
                {
                    Text = dayHeaders[i],
                    FontSize = 9,
                    TextColor = Colors.Gray,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                };
                grid.Add(headerLabel, i, 0);
            }

            var firstDayOfMonth = new DateTime(_currentYear, month, 1);
            var daysInMonth = DateTime.DaysInMonth(_currentYear, month);
            var startDayOfWeek = (int)firstDayOfMonth.DayOfWeek;

            var key = $"{_currentYear}-{month:D2}";
            var bookedDays = _reservationDays.ContainsKey(key) ? _reservationDays[key] : new HashSet<int>();

            int row = 1;
            int col = startDayOfWeek;

            for (int day = 1; day <= daysInMonth; day++)
            {
                var currentDate = new DateTime(_currentYear, month, day);
                var isBooked = bookedDays.Contains(day);
                var isInSeason = _settings.IsInSeason(currentDate);

                var dayLabel = new Label
                {
                    Text = day.ToString(),
                    FontSize = 10,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    WidthRequest = 20,
                    HeightRequest = 20
                };

                if (!isInSeason)
                {
                    dayLabel.TextColor = Color.FromArgb("#9E9E9E");
                    dayLabel.BackgroundColor = Color.FromArgb("#F5F5F5");
                    dayLabel.TextDecorations = TextDecorations.Strikethrough;
                }
                else if (isBooked)
                {
                    dayLabel.TextColor = Color.FromArgb("#F57F17");
                    dayLabel.FontAttributes = FontAttributes.Bold;
                    dayLabel.BackgroundColor = Color.FromArgb("#FFF9C4");
                }
                else
                {
                    dayLabel.TextColor = Colors.Black;
                    dayLabel.BackgroundColor = Colors.Transparent;
                }

                grid.Add(dayLabel, col, row);

                col++;
                if (col > 6)
                {
                    col = 0;
                    row++;
                }
            }

            return grid;
        }

        private async void OnMonthTapped(int month)
        {
            bool hasSeasonDays = false;

            for (int day = 1; day <= DateTime.DaysInMonth(_currentYear, month); day++)
            {
                if (_settings.IsInSeason(new DateTime(_currentYear, month, day)))
                {
                    hasSeasonDays = true;
                    break;
                }
            }

            if (!hasSeasonDays)
            {
                await DisplayAlert(
                    "Month Unavailable",
                    $"This month is outside the rental season.\n\nRental period: {_settings.SeasonStartDay}/{_settings.SeasonStartMonth} - {_settings.SeasonEndDay}/{_settings.SeasonEndMonth}",
                    "OK");
                return;
            }

            var navigationParameter = new Dictionary<string, object>
            {
                { "Year", _currentYear },
                { "Month", month }
            };

            await Shell.Current.GoToAsync("calendar", navigationParameter);
        }

        private async void OnPreviousYearClicked(object sender, EventArgs e)
        {
            _currentYear--;
            await LoadYearAsync();
        }

        private async void OnNextYearClicked(object sender, EventArgs e)
        {
            _currentYear++;
            await LoadYearAsync();
        }
    }
}