using System.Collections.ObjectModel;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class ExpensesByYear : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private ObservableCollection<YearExpenseData> _yearData = new();

        public ExpensesByYear(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            
            InitializeYearPickers();
        }

        private void InitializeYearPickers()
        {
            var currentYear = DateTime.Now.Year;
            var years = new List<int>();
            
            // Add years from 2020 to current year + 1
            for (int year = 2020; year <= currentYear + 1; year++)
            {
                years.Add(year);
            }
            
            FromYearPicker.ItemsSource = years;
            ToYearPicker.ItemsSource = years;
            
            // Default: From 2020 to current year
            FromYearPicker.SelectedItem = 2020;
            ToYearPicker.SelectedItem = currentYear;
        }

        private void OnYearRangeChanged(object sender, EventArgs e)
        {
            // Could auto-load here, but we'll require button click
        }

        private async void OnLoadDataClicked(object sender, EventArgs e)
        {
            try
            {
                if (FromYearPicker.SelectedItem == null || ToYearPicker.SelectedItem == null)
                {
                    await DisplayAlert("⚠️ Validation", "Please select both From and To years", "OK");
                    return;
                }

                int fromYear = (int)FromYearPicker.SelectedItem;
                int toYear = (int)ToYearPicker.SelectedItem;

                if (fromYear > toYear)
                {
                    await DisplayAlert("⚠️ Validation", "From Year must be less than or equal to To Year", "OK");
                    return;
                }

                await LoadDataAsync(fromYear, toYear);
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to load data: {ex.Message}", "OK");
            }
        }

        private async Task LoadDataAsync(int fromYear, int toYear)
        {
            try
            {
                _yearData.Clear();
                
                int rowIndex = 0;
                for (int year = fromYear; year <= toYear; year++)
                {
                    // Get Profit After Tax for year
                    var profitAfterTax = await GetProfitAfterTaxForYear(year);
                    
                    // Get Expenses for year
                    var expenses = await _sqliteService.GetTotalExpensesForYearAsync(year);
                    
                    // Calculate Final Profit
                    var finalProfit = profitAfterTax - expenses;
                    
                    // Calculate Expense Percentage
                    decimal expensePercentage = 0;
                    if (profitAfterTax > 0)
                    {
                        expensePercentage = (expenses / profitAfterTax) * 100;
                    }
                    
                    var yearData = new YearExpenseData
                    {
                        Year = year,
                        ProfitAfterTax = profitAfterTax,
                        Expenses = expenses,
                        FinalProfit = finalProfit,
                        ExpensePercentage = expensePercentage,
                        IsEvenRow = rowIndex % 2 == 0
                    };
                    
                    _yearData.Add(yearData);
                    rowIndex++;
                }
                
                DataCollectionView.ItemsSource = _yearData;
                
                // Show/hide no data message
                NoDataLabel.IsVisible = _yearData.Count == 0;
                
                // Calculate and display totals
                CalculateTotals();
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to load data: {ex.Message}", "OK");
            }
        }

        private async Task<decimal> GetProfitAfterTaxForYear(int year)
        {

           
            try
            {
                var summaryAll = await _sqliteService.GetYearReservationSummaryAsync(year, false);
                return summaryAll.Profit;
            }
            catch
            {
                return 0;
            }
        }

        private void CalculateTotals()
        {
            if (_yearData.Count == 0)
            {
                TotalProfitLabel.Text = "€0.00";
                TotalExpensesLabel.Text = "€0.00";
                TotalFinalProfitLabel.Text = "€0.00";
                TotalFinalProfitLabel.TextColor = Colors.Black;
                AvgExpensePercentageLabel.Text = "0%";
                return;
            }
            
            var totalProfit = _yearData.Sum(d => d.ProfitAfterTax);
            var totalExpenses = _yearData.Sum(d => d.Expenses);
            var totalFinalProfit = _yearData.Sum(d => d.FinalProfit);
            
            // Calculate average expense percentage
            var avgExpensePercentage = totalProfit > 0 
                ? (totalExpenses / totalProfit) * 100 
                : 0;
            
            TotalProfitLabel.Text = $"{totalProfit:N0}";
            TotalExpensesLabel.Text = $"{totalExpenses:N0}";
            TotalFinalProfitLabel.Text = $"{totalFinalProfit:N0}";
            TotalFinalProfitLabel.TextColor = totalFinalProfit >= 0 ? Color.FromArgb("#2E7D32") : Color.FromArgb("#D32F2F");
            AvgExpensePercentageLabel.Text = $"{avgExpensePercentage:F1}%";
        }
    }

    // Data model for year expense data
    public class YearExpenseData
    {
        public int Year { get; set; }
        public decimal ProfitAfterTax { get; set; }
        public decimal Expenses { get; set; }
        public decimal FinalProfit { get; set; }
        public decimal ExpensePercentage { get; set; }
        public bool IsEvenRow { get; set; }
        
        // Formatted properties
        public string ProfitAfterTaxFormatted => $"{ProfitAfterTax:N0}";
        public string ExpensesFormatted => $"{Expenses:N0}";
        public string FinalProfitFormatted => $"{FinalProfit:N0}";
        public string ExpensePercentageFormatted => $"{ExpensePercentage:F1}%";
        
        // Color properties
        public Color FinalProfitColor => FinalProfit >= 0 
            ? Color.FromArgb("#2E7D32")  // Green for positive
            : Color.FromArgb("#D32F2F");  // Red for negative
        
        public Color ExpensePercentageColor
        {
            get
            {
                if (ExpensePercentage < 25)
                    return Color.FromArgb("#4CAF50");  // Green - Good
                else if (ExpensePercentage < 40)
                    return Color.FromArgb("#FF9800");  // Orange - Warning
                else
                    return Color.FromArgb("#F44336");  // Red - High
            }
        }
    }
}
