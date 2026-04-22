using DocumentFormat.OpenXml.Vml.Spreadsheet;
using Microsoft.Identity.Client;
using System.Globalization;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public class MonthlyStats
    {
        public int Month { get; set; }
        public string MonthName { get; set; } = "";
        public int RentalDays { get; set; }
        public int AvailableDays { get; set; }
        public int TotalDays { get; set; }
        public int NumberOfRentals { get; set; }
        public decimal OccupancyPercent { get; set; }
    }

    public partial class AnalyticsPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private int _currentYear;
        private RentalSettings _settings = new();

        public AnalyticsPage(SQLiteService sqliteService)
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
                await LoadYearAnalyticsAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load analytics: {ex.Message}", "OK");
            }
        }

        private async Task LoadYearAnalyticsAsync()
        {
            YearLabel.Text = _currentYear.ToString();

            // Get reservations for the year
            var reservations = await _sqliteService.GetReservationsByYearAsync(_currentYear ,false);

            // Calculate monthly stats
            var monthlyStatsList = new List<MonthlyStats>();
            int totalRentalDays = 0;
            int totalAvailableDays = 0;
            int totalRentals = 0;
            decimal totalRevenue = 0;

            for (int month = _settings.SeasonStartMonth; month <= _settings.SeasonEndMonth; month++)
            {
                var daysInMonth = DateTime.DaysInMonth(_currentYear, month);
                var monthStart = new DateTime(_currentYear, month, 1);
                var monthEnd = new DateTime(_currentYear, month, daysInMonth);

                // Calculate rental days for this month
                int rentalDays = 0;
                int rentalsCount = 0;
                var bookedDays = new HashSet<int>();

                foreach (var res in reservations)
                {
                    if (res.EndDate >= monthStart && res.StartDate <= monthEnd)
                    {
                        var start = res.StartDate < monthStart ? monthStart : res.StartDate;
                        var end = res.EndDate > monthEnd ? monthEnd : res.EndDate;

                        for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
                        {
                            bookedDays.Add(date.Day);
                        }

                        // Count this rental if it starts in this month
                        if (res.StartDate.Month == month && res.StartDate.Year == _currentYear)
                        {
                            rentalsCount++;
                            totalRevenue += (decimal)res.Fee;
                        }
                    }
                }

                rentalDays = bookedDays.Count;
                int availableDays = daysInMonth - rentalDays;
                decimal occupancy = daysInMonth > 0 ? (rentalDays * 100.0m / daysInMonth) : 0;

                monthlyStatsList.Add(new MonthlyStats
                {
                    Month = month,
                    MonthName = new DateTime(2000, month, 1).ToString("MMMM", CultureInfo.InvariantCulture),
                    RentalDays = rentalDays,
                    AvailableDays = availableDays,
                    TotalDays = daysInMonth,
                    NumberOfRentals = rentalsCount,
                    OccupancyPercent = occupancy
                });

                totalRentalDays += rentalDays;
                totalAvailableDays += availableDays;
                totalRentals += rentalsCount;
            }

            // Get summary from DB to Update summary cards
            var summary = await _sqliteService.GetYearReservationSummaryAsync(_currentYear, false);

            if (summary == null)
            {
                TotalRentalsLabel.Text = "-";
                RentedDaysLabel.Text = "-";
            }
            else
            {
                TotalRentalsLabel.Text = summary.Rentals.ToString();
                RentedDaysLabel.Text =   summary.TotalDays.ToString();
            }

            var summaryCanceled = await _sqliteService.GetYearReservationSummaryAsync(_currentYear, true);

            if (summaryCanceled == null)
            {
                TotalRentalsLabel.Text = "-";
                RentedDaysLabel.Text = "-";
            }
            else
            {
                TotalRentalsCanLabel.Text = summaryCanceled.Rentals.ToString();
                DaysCanLabel.Text = summaryCanceled.TotalDays.ToString();
            }

            var summaryAll = await _sqliteService.GetYearReservationSummaryAsync( _currentYear,null);
            decimal LostMoney = summaryAll.Profit - summary.Profit;
            decimal expenses =  await _sqliteService.ExecuteExpensesTotalPerYear(_currentYear.ToString());



            RevenueLabel.Text = $"€{summary.NetFee:N0}";
            TaxLabel.Text = $"€{summary.CalculatedTax:N0}";
            NetProfitLabel.Text = $"€{summary.Profit:N0}";
            ExpensesLabel.Text = $"€{expenses:N0}";
            FinalProfit.Text = $"€{summary.Profit - expenses:N0}";
            LosLabel.Text =   $"€{LostMoney:N0}";
            
 

            int seasonTotalDays = totalRentalDays + totalAvailableDays;

            // Build table
            BuildTable(monthlyStatsList, totalRentalDays, totalAvailableDays, seasonTotalDays, totalRentals);
        }

        private void BuildTable(List<MonthlyStats> stats, int totalRented, int totalAvailable, int totalDays, int totalRentals)
        {
            TableContainer.Children.Clear();

            // Header Row
            var headerGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                BackgroundColor = Color.FromArgb("#512DA8"),
                Padding = new Thickness(8, 10)
            };

            AddHeaderLabel(headerGrid, 0, "Month");
            AddHeaderLabel(headerGrid, 1, "Rented");
            AddHeaderLabel(headerGrid, 2, "Available");
            AddHeaderLabel(headerGrid, 3, "Rentals");
            AddHeaderLabel(headerGrid, 4, "Occ %");

            TableContainer.Children.Add(headerGrid);

            // Data Rows
            bool alternate = false;
            foreach (var stat in stats)
            {
                var rowGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Star }
                    },
                    BackgroundColor = alternate ? Color.FromArgb("#F5F5F5") : Colors.White,
                    Padding = new Thickness(8, 10)
                };

                AddDataLabel(rowGrid, 0, stat.MonthName, true);
                AddDataLabel(rowGrid, 1, stat.RentalDays.ToString());
                AddDataLabel(rowGrid, 2, stat.AvailableDays.ToString());
                AddDataLabel(rowGrid, 3, stat.NumberOfRentals.ToString());
                AddDataLabel(rowGrid, 4, $"{stat.OccupancyPercent:F1}%");

                TableContainer.Children.Add(rowGrid);
                alternate = !alternate;
            }

            // Totals Row
            var totalGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                BackgroundColor = Color.FromArgb("#E0E0E0"),
                Padding = new Thickness(8, 12)
            };

            AddDataLabel(totalGrid, 0, "TOTAL", true, true);
            AddDataLabel(totalGrid, 1, totalRented.ToString(), false, true);
            AddDataLabel(totalGrid, 2, totalAvailable.ToString(), false, true);
            AddDataLabel(totalGrid, 3, totalRentals.ToString(), false, true);
            AddDataLabel(totalGrid, 4, totalDays > 0 ? $"{totalRented * 100.0m / totalDays:F1}%" : "0%", false, true);

            TableContainer.Children.Add(totalGrid);
        }

        private void AddHeaderLabel(Grid grid, int column, string text)
        {
            var label = new Label
            {
                Text = text,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            grid.Add(label, column, 0);
        }

        private void AddDataLabel(Grid grid, int column, string text, bool leftAlign = false, bool bold = false)
        {
            var label = new Label
            {
                Text = text,
                FontSize = 14,
                FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
                TextColor = Colors.Black,
                HorizontalOptions = leftAlign ? LayoutOptions.Start : LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            grid.Add(label, column, 0);
        }

        private void OnPreviousYearClicked(object sender, EventArgs e)
        {
            _currentYear--;
            _ = LoadYearAnalyticsAsync();
        }

        private void OnNextYearClicked(object sender, EventArgs e)
        {
            _currentYear++;
            _ = LoadYearAnalyticsAsync();
        }
    }
}
