using VillaRentalApp.Services;
using VillaRentalApp.Models;
using System.Globalization;

namespace VillaRentalApp.Views.Pages
{
    public class ReservationCalendarItem
    {
        public Reservation Reservation { get; set; } = new();
        public string CustomerName { get; set; } = string.Empty;
        public string DetailInfo { get; set; } = string.Empty;
        public DateTime StartDate => Reservation.StartDate;
        public DateTime EndDate => Reservation.EndDate;
    }

    [QueryProperty(nameof(Year), "Year")]
    [QueryProperty(nameof(Month), "Month")]
    public partial class CalendarPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private DateTime _currentMonth;
        private List<ReservationCalendarItem> _allReservations = new();
        private Dictionary<int, List<ReservationCalendarItem>> _reservationsByDay = new();
        private RentalSettings _settings = new();

        public int Year { get; set; }
        public int Month { get; set; }

        public CalendarPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _currentMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            
            // Load settings
            _settings = await _sqliteService.GetRentalSettingsAsync();
            
            // If navigation parameters provided, use them
            if (Year > 0 && Month > 0)
            {
                _currentMonth = new DateTime(Year, Month, 1);
                Year = 0; // Reset
                Month = 0;
            }
            
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                // Get all reservations
                var reservations = await _sqliteService.GetReservationsAsync();
                var customers = await _sqliteService.GetCustomersAsync();
                var nationalities = await _sqliteService.GetNationalitiesAsync();
                var platforms = await _sqliteService.GetPlatformsAsync();

                // Build calendar items
                _allReservations.Clear();
                foreach (var reservation in reservations)
                {
                    var customer = customers.FirstOrDefault(c => c.Custom_ID == reservation.Custom_ID);
                    var nationality = nationalities.FirstOrDefault(n => n.Nat_ID == customer?.Nat_ID);
                    var platform = platforms.FirstOrDefault(p => p.Platform_ID == reservation.Platform_ID);

                    _allReservations.Add(new ReservationCalendarItem
                    {
                        Reservation = reservation,
                        CustomerName = customer?.Name ?? "Unknown",
                        DetailInfo = $"{platform?.Name ?? "N/A"} | {nationality?.Nationallity ?? "N/A"} | {reservation.NumOfVisitors} guests"
                    });
                }

                LoadMonth();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
        }

        private void LoadMonth()
        {
            // Update header
            MonthYearLabel.Text = _currentMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

            // Build reservations dictionary for this month
            _reservationsByDay.Clear();
            foreach (var res in _allReservations)
            {
                // Check if reservation overlaps with this month
                var monthStart = _currentMonth;
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                if (res.EndDate >= monthStart && res.StartDate <= monthEnd)
                {
                    // Add to each day in the range
                    var start = res.StartDate < monthStart ? monthStart : res.StartDate;
                    var end = res.EndDate > monthEnd ? monthEnd : res.EndDate;

                    for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
                    {
                        var day = date.Day;
                        if (!_reservationsByDay.ContainsKey(day))
                            _reservationsByDay[day] = new List<ReservationCalendarItem>();
                        
                        if (!_reservationsByDay[day].Contains(res))
                            _reservationsByDay[day].Add(res);
                    }
                }
            }

            // Render calendar
            RenderCalendar();

            // Load month reservations
            LoadMonthReservations();
        }

        private void RenderCalendar()
        {
            CalendarGrid.Children.Clear();

            var firstDayOfMonth = _currentMonth;
            var daysInMonth = DateTime.DaysInMonth(_currentMonth.Year, _currentMonth.Month);
            var startDayOfWeek = (int)firstDayOfMonth.DayOfWeek; // 0 = Sunday

            int row = 0;
            int col = startDayOfWeek;

            for (int day = 1; day <= daysInMonth; day++)
            {
                var hasReservation = _reservationsByDay.ContainsKey(day);
                var dayFrame = CreateDayFrame(day, hasReservation);

                CalendarGrid.Add(dayFrame, col, row);

                col++;
                if (col > 6)
                {
                    col = 0;
                    row++;
                }
            }
        }

        private Frame CreateDayFrame(int day, bool hasReservation)
        {
            var frame = new Frame
            {
                Padding = 0,
                CornerRadius = 8,
                HasShadow = false,
                BackgroundColor = hasReservation ? Color.FromArgb("#FFF9C4") : Colors.White,
                BorderColor = hasReservation ? Color.FromArgb("#FBC02D") : Color.FromArgb("#E0E0E0"),
                HeightRequest = 50,
                WidthRequest = 50
            };

            var label = new Label
            {
                Text = day.ToString(),
                FontSize = 16,
                FontAttributes = hasReservation ? FontAttributes.Bold : FontAttributes.None,
                TextColor = hasReservation ? Color.FromArgb("#F57F17") : Colors.Black,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };

            frame.Content = label;

            // Add tap gesture
            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += (s, e) => OnDayTapped(day);
            frame.GestureRecognizers.Add(tapGesture);

            return frame;
        }

        private void OnDayTapped(int day)
        {
            if (_reservationsByDay.ContainsKey(day))
            {
                var reservations = _reservationsByDay[day];
                
                // Highlight the day
                HighlightDay(day);

                // Scroll to first reservation of this day in the list
                var firstReservation = reservations.FirstOrDefault();
                if (firstReservation != null)
                {
                    ReservationsCollectionView.SelectedItem = firstReservation;
                    ReservationsCollectionView.ScrollTo(firstReservation, position: ScrollToPosition.Start, animate: true);
                }
            }
        }

        private void HighlightDay(int day)
        {
            // Reset all days
            foreach (var child in CalendarGrid.Children.OfType<Frame>())
            {
                var label = child.Content as Label;
                if (label != null)
                {
                    var dayNumber = int.Parse(label.Text);
                    var hasReservation = _reservationsByDay.ContainsKey(dayNumber);
                    
                    child.BackgroundColor = hasReservation ? Color.FromArgb("#FFF9C4") : Colors.White;
                    child.BorderColor = hasReservation ? Color.FromArgb("#FBC02D") : Color.FromArgb("#E0E0E0");
                }
            }

            // Highlight selected day
            foreach (var child in CalendarGrid.Children.OfType<Frame>())
            {
                var label = child.Content as Label;
                if (label != null && int.Parse(label.Text) == day)
                {
                    child.BackgroundColor = Color.FromArgb("#FF5722");
                    child.BorderColor = Color.FromArgb("#FF5722");
                    label.TextColor = Colors.White;
                    break;
                }
            }
        }

        private void LoadMonthReservations()
        {
            var monthStart = _currentMonth;
            var monthEnd = monthStart.AddMonths(1);

            var monthReservations = _allReservations
                .Where(r => r.StartDate < monthEnd && r.EndDate >= monthStart)
                .OrderBy(r => r.StartDate)
                .ToList();

            ReservationsCollectionView.ItemsSource = monthReservations;
            EmptyStateLayout.IsVisible = monthReservations.Count == 0;
            ReservationsHeaderLabel.Text = $"Reservations ({monthReservations.Count})";
        }

        private void OnPreviousMonthClicked(object sender, EventArgs e)
        {
            var nextMonth = _currentMonth.AddMonths(-1);
            
            // Skip to previous season month if out of season
            while (!_settings.IsInSeason(new DateTime(nextMonth.Year, nextMonth.Month, 15)))
            {
                nextMonth = nextMonth.AddMonths(-1);
                
                // Prevent infinite loop - stop at 2 years back
                if (nextMonth.Year < _currentMonth.Year - 2)
                {
                    return;
                }
            }
            
            _currentMonth = nextMonth;
            LoadMonth();
        }

        private void OnNextMonthClicked(object sender, EventArgs e)
        {
            var nextMonth = _currentMonth.AddMonths(1);
            
            // Skip to next season month if out of season
            while (!_settings.IsInSeason(new DateTime(nextMonth.Year, nextMonth.Month, 15)))
            {
                nextMonth = nextMonth.AddMonths(1);
                
                // Prevent infinite loop - stop at 2 years ahead
                if (nextMonth.Year > _currentMonth.Year + 2)
                {
                    return;
                }
            }
            
            _currentMonth = nextMonth;
            LoadMonth();
        }

        private void OnReservationSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is ReservationCalendarItem selected)
            {
                // Highlight the start day of the reservation
                var day = selected.StartDate.Day;
                if (selected.StartDate.Month == _currentMonth.Month && selected.StartDate.Year == _currentMonth.Year)
                {
                    HighlightDay(day);
                }
            }
        }
    }
}
