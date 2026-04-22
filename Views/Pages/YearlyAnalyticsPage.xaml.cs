using VillaRentalApp.Services;
using VillaRentalApp.Models;
using VillaRentalApp.Tools;

namespace VillaRentalApp.Views.Pages
{
    public class YearlyStats
    {
        public int Year { get; set; }
        public int Rentals { get; set; }
        public int DaysRented { get; set; }
        public decimal NetIncome { get; set; }
        public decimal TaxableAmount { get; set; }
        public decimal Tax { get; set; }
        public decimal NetProfit { get; set; }
    }

    public partial class YearlyAnalyticsPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;

        public YearlyAnalyticsPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            LoadingIndicator.IsRunning = true;

            try
            {
                // Get all reservations
                var allReservations = await _sqliteService.GetReservationsAsync();
                var allPlatforms = await _sqliteService.GetPlatformsAsync();

                // Create platform lookup dictionary
                var platformDict = allPlatforms.ToDictionary(p => p.Platform_ID ?? "", p => p);

                // Group by year
                var yearGroups = allReservations
                    .GroupBy(r => r.StartDate.Year)
                    .OrderByDescending(g => g.Key);

                var yearlyStatsList = new List<YearlyStats>();
                int totalRentals = 0;
                int totalDays = 0;

                foreach (var yearGroup in yearGroups)
                {
                    int year = yearGroup.Key;
                    var yearReservations = yearGroup.ToList();

                    // Calculate days rented
                    int daysRented = 0;
                    var allDates = new HashSet<DateTime>();

                    foreach (var res in yearReservations)
                    {
                        for (var date = res.StartDate.Date; date <= res.EndDate.Date; date = date.AddDays(1))
                        {
                            allDates.Add(date);
                        }
                    }
                    daysRented = allDates.Count;

                    // Calculate financials
                    decimal netIncome = 0;
                    decimal taxableAmount = 0;

                    foreach (var res in yearReservations)
                    {
                        // Get platform details
                        decimal commission = 0;
                        bool taxable = true;

                        if (platformDict.TryGetValue(res.Platform_ID ?? "", out var platform))
                        {
                            commission = (decimal)platform.Commission;
                            taxable = platform.TaxAble;
                        }

                        // Net Income = Fee * (1 - Commission)
                        decimal incomeAfterCommission = (decimal)res.Fee * (1 - commission);
                        netIncome += incomeAfterCommission;

                        // Taxable Amount = (Fee * (1 - Commission)) * TaxAble
                        if (taxable)
                        {
                            taxableAmount += incomeAfterCommission;
                        }
                    }

                    // Calculate tax using progressive brackets
                    decimal tax = LibraryPage.Ret_RentalTax(taxableAmount);

                    // Net Profit = Net Income - Tax
                    decimal netProfit = netIncome - tax;

                    yearlyStatsList.Add(new YearlyStats
                    {
                        Year = year,
                        Rentals = yearReservations.Count,
                        DaysRented = daysRented,
                        NetIncome = netIncome,
                        TaxableAmount = taxableAmount,
                        Tax = tax,
                        NetProfit = netProfit
                    });

                    totalRentals += yearReservations.Count;
                    totalDays += daysRented;
                }

                // Update summary cards
                int yearCount = yearlyStatsList.Count;
                TotalRentalsLabel.Text = totalRentals.ToString();
                TotalDaysLabel.Text = totalDays.ToString();
                AvgRentalsLabel.Text = yearCount > 0 ? $"{totalRentals / yearCount:F1}" : "0";
                AvgDaysLabel.Text = yearCount > 0 ? $"{totalDays / yearCount:F0}" : "0";

                // Build table
                BuildTable(yearlyStatsList);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load yearly analytics: {ex.Message}", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private void BuildTable(List<YearlyStats> stats)
        {
            TableContainer.Children.Clear();

            // Header Row
            var headerGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) }, // Year
                    new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) }, // Rentals
                    new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) }, // Days
                    new ColumnDefinition { Width = GridLength.Star }, // Net Income
                    new ColumnDefinition { Width = GridLength.Star }, // Tax
                    new ColumnDefinition { Width = GridLength.Star }  // Net Profit
                },
                BackgroundColor = Color.FromArgb("#512DA8"),
                Padding = new Thickness(8, 10)
            };

            AddHeaderLabel(headerGrid, 0, "Year");
            AddHeaderLabel(headerGrid, 1, "Rentals");
            AddHeaderLabel(headerGrid, 2, "Days");
            AddHeaderLabel(headerGrid, 3, "Income");
            AddHeaderLabel(headerGrid, 4, "Tax");
            AddHeaderLabel(headerGrid, 5, "Profit");

            TableContainer.Children.Add(headerGrid);

            // Data Rows
            bool alternate = false;
            decimal totalNetIncome = 0;
            decimal totalTax = 0;
            decimal totalNetProfit = 0;
            int totalRentals = 0;
            int totalDays = 0;

            foreach (var stat in stats)
            {
                var rowGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) },
                        new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) },
                        new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Star }
                    },
                    BackgroundColor = alternate ? Color.FromArgb("#F5F5F5") : Colors.White,
                    Padding = new Thickness(8, 10)
                };

                AddDataLabel(rowGrid, 0, stat.Year.ToString(), true);
                AddDataLabel(rowGrid, 1, stat.Rentals.ToString());
                AddDataLabel(rowGrid, 2, stat.DaysRented.ToString());
                AddDataLabel(rowGrid, 3, $"€{stat.NetIncome:N0}");
                AddDataLabel(rowGrid, 4, $"€{stat.Tax:N0}");
                AddDataLabel(rowGrid, 5, $"€{stat.NetProfit:N0}");

                TableContainer.Children.Add(rowGrid);
                alternate = !alternate;

                totalRentals += stat.Rentals;
                totalDays += stat.DaysRented;
                totalNetIncome += stat.NetIncome;
                totalTax += stat.Tax;
                totalNetProfit += stat.NetProfit;
            }

            // Totals Row
            var totalGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) },
                    new ColumnDefinition { Width = new GridLength(0.7, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                BackgroundColor = Color.FromArgb("#E0E0E0"),
                Padding = new Thickness(8, 12)
            };

            AddDataLabel(totalGrid, 0, "TOTAL", true, true);
            AddDataLabel(totalGrid, 1, totalRentals.ToString(), false, true);
            AddDataLabel(totalGrid, 2, totalDays.ToString(), false, true);
            AddDataLabel(totalGrid, 3, $"€{totalNetIncome:N0}", false, true);
            AddDataLabel(totalGrid, 4, $"€{totalTax:N0}", false, true);
            AddDataLabel(totalGrid, 5, $"€{totalNetProfit:N0}", false, true);

            TableContainer.Children.Add(totalGrid);
        }

        private void AddHeaderLabel(Grid grid, int column, string text)
        {
            var label = new Label
            {
                Text = text,
                FontSize = 12,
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
                FontSize = 13,
                FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
                TextColor = Colors.Black,
                HorizontalOptions = leftAlign ? LayoutOptions.Start : LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            grid.Add(label, column, 0);
        }
    }
}
