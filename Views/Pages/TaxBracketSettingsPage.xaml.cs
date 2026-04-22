using System.Collections.ObjectModel;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class TaxBracketSettingsPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private ObservableCollection<TaxBracketDisplay> _brackets = new();
        private List<int> _availableYears = new();
        private int _selectedYear;
        private TaxBracket? _selectedBracket;

        public TaxBracketSettingsPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            
            // ✅ CRITICAL: Set ItemsSource in constructor
            BracketsCollectionView.ItemsSource = _brackets;
            
            _ = LoadAvailableYearsAsync();
        }

        private async Task LoadAvailableYearsAsync()
        {
            try
            {
                // Get all tax brackets
                var allBrackets = await _sqliteService.GetAllTaxBracketsAsync();
                
                // DEBUG: Show count
                System.Diagnostics.Debug.WriteLine($"Found {allBrackets.Count} total brackets");
                
                // Get distinct years, sorted
                _availableYears = allBrackets
                    .Select(b => b.ValidFromYear)
                    .Distinct()
                    .OrderBy(y => y)
                    .ToList();
                
                System.Diagnostics.Debug.WriteLine($"Found {_availableYears.Count} distinct years");
                
                // If no years exist, default to current year
                if (_availableYears.Count == 0)
                {
                    _availableYears.Add(DateTime.Now.Year);
                }
                
                // Create year buttons
                CreateYearButtons();
                
                // Select first year (earliest year, e.g., 2015)
                _selectedYear = _availableYears.First();
                await LoadBracketsForYearAsync(_selectedYear);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load years: {ex.Message}", "OK");
            }
        }

        private void CreateYearButtons()
        {
            YearButtonsContainer.Children.Clear();
            
            foreach (var year in _availableYears)
            {
                var button = new Button
                {
                    Text = year.ToString(),
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    CornerRadius = 8,
                    HeightRequest = 45,
                    WidthRequest = 80,
                    BackgroundColor = Color.FromArgb("#E0E0E0"),
                    TextColor = Color.FromArgb("#333333")
                };
                
                button.Clicked += async (s, e) =>
                {
                    await OnYearButtonClicked(year);
                };
                
                YearButtonsContainer.Children.Add(button);
            }
            
            // Highlight the first button
            if (YearButtonsContainer.Children.Count > 0 && YearButtonsContainer.Children[0] is Button firstButton)
            {
                firstButton.BackgroundColor = Color.FromArgb("#6750A4");
                firstButton.TextColor = Colors.White;
            }
        }

        private async Task OnYearButtonClicked(int year)
        {
            _selectedYear = year;
            
            // Update button styles
            foreach (var child in YearButtonsContainer.Children)
            {
                if (child is Button button)
                {
                    if (button.Text == year.ToString())
                    {
                        button.BackgroundColor = Color.FromArgb("#6750A4");
                        button.TextColor = Colors.White;
                    }
                    else
                    {
                        button.BackgroundColor = Color.FromArgb("#E0E0E0");
                        button.TextColor = Color.FromArgb("#333333");
                    }
                }
            }
            
            await LoadBracketsForYearAsync(year);
        }

        private async Task LoadBracketsForYearAsync(int year)
        {
            try
            {
                SelectedYearLabel.Text = $"Year: {year}";
                
                // Load brackets for selected year
                var brackets = await _sqliteService.GetTaxBracketsAsync( ); // sos year

                System.Diagnostics.Debug.WriteLine($"Found {brackets.Count} brackets for year {year}");
                
                // Sort by UpperLimit (ascending) OR DisplayOrder
                brackets = brackets.OrderBy(b => b.UpperLimit).ToList();
                
                // ✅ CRITICAL: Clear and rebuild observable collection
                _brackets.Clear();
                
                for (int i = 0; i < brackets.Count; i++)
                {
                    var previousLimit = i > 0 ? brackets[i - 1].UpperLimit : 0;
                    var display = new TaxBracketDisplay(brackets[i], previousLimit);
                    
                    System.Diagnostics.Debug.WriteLine($"Adding bracket: {display.BracketName} - {display.RangeFormatted}");
                    
                    _brackets.Add(display);
                }
                
                System.Diagnostics.Debug.WriteLine($"ObservableCollection now has {_brackets.Count} items");
                
                // Show/hide no data message
                NoBracketsLabel.IsVisible = _brackets.Count == 0;
                BracketsCollectionView.IsVisible = _brackets.Count > 0;
                
                // ✅ FORCE REFRESH (if needed)
                await Task.Delay(50);
                BracketsCollectionView.ItemsSource = null;
                BracketsCollectionView.ItemsSource = _brackets;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load brackets: {ex.Message}\n\nStack: {ex.StackTrace}", "OK");
            }
        }

        private async void OnAddNewYearClicked(object sender, EventArgs e)
        {
            try
            {
                var result = await DisplayPromptAsync(
                    "Add New Tax Year",
                    "Enter the year:",
                    placeholder: DateTime.Now.Year.ToString(),
                    keyboard: Keyboard.Numeric,
                    maxLength: 4);
                
                if (string.IsNullOrWhiteSpace(result))
                    return;
                
                if (!int.TryParse(result, out int year) || year < 2000 || year > 2100)
                {
                    await DisplayAlert("⚠️ Invalid Year", "Please enter a valid year (2000-2100)", "OK");
                    return;
                }
                
                // Check if year already exists
                if (_availableYears.Contains(year))
                {
                    await DisplayAlert("⚠️ Year Exists", $"Year {year} already exists. Select it from the buttons above.", "OK");
                    return;
                }
                
                // Add year to list
                _availableYears.Add(year);
                _availableYears = _availableYears.OrderBy(y => y).ToList();
                
                // Recreate buttons
                CreateYearButtons();
                
                // Select the new year
                await OnYearButtonClicked(year);
                
                await DisplayAlert("✅ Success", $"Year {year} added. Now add tax brackets for this year.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to add year: {ex.Message}", "OK");
            }
        }

        private void OnAddBracketClicked(object sender, EventArgs e)
        {
            _selectedBracket = null;
            PopupTitle.Text = "Add Tax Bracket";
            PopupBracketName.Text = "";
            PopupMinIncome.Text = "";
            PopupMaxIncome.Text = "";
            PopupRate.Text = "";
            
            BracketPopup.IsVisible = true;
        }

        private void OnEditBracketClicked(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var bracketDisplay = button?.CommandParameter as TaxBracketDisplay;
                
                if (bracketDisplay != null)
                {
                    _selectedBracket = bracketDisplay.Bracket;
                    PopupTitle.Text = "Edit Tax Bracket";
                    
                    // For cumulative model, show the upper limit
                    PopupBracketName.Text = bracketDisplay.BracketName;
                    PopupMinIncome.Text = bracketDisplay.PreviousLimit.ToString();
                    PopupMaxIncome.Text = bracketDisplay.Bracket.UpperLimit.ToString();
                    PopupRate.Text = bracketDisplay.Bracket.TaxRate.ToString();
                    
                    BracketPopup.IsVisible = true;
                }
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", ex.Message, "OK");
            }
        }

        private async void OnDeleteBracketClicked(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var bracketDisplay = button?.CommandParameter as TaxBracketDisplay;
                
                if (bracketDisplay != null)
                {
                    bool confirm = await DisplayAlert(
                        "⚠️ Confirm Delete",
                        $"Delete tax bracket:\n\n{bracketDisplay.BracketName}\n{bracketDisplay.RangeFormatted} @ {bracketDisplay.RateFormatted}",
                        "Delete",
                        "Cancel");
                    
                    if (confirm)
                    {
                        await _sqliteService.DeleteTaxBracketAsync(bracketDisplay.Bracket);
                        await LoadBracketsForYearAsync(_selectedYear);
                        await DisplayAlert("✅ Deleted", "Tax bracket deleted successfully", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }

        private async void OnSaveBracketClicked(object sender, EventArgs e)
        {
            try
            {
                // For cumulative model, we only need UpperLimit
                if (string.IsNullOrWhiteSpace(PopupMaxIncome.Text) || !decimal.TryParse(PopupMaxIncome.Text, out decimal upperLimit))
                {
                    await DisplayAlert("⚠️ Validation", "Please enter a valid upper limit", "OK");
                    return;
                }
                
                if (upperLimit <= 0)
                {
                    await DisplayAlert("⚠️ Validation", "Upper limit must be greater than 0", "OK");
                    return;
                }
                
                if (string.IsNullOrWhiteSpace(PopupRate.Text) || !decimal.TryParse(PopupRate.Text, out decimal rate))
                {
                    await DisplayAlert("⚠️ Validation", "Please enter a valid tax rate", "OK");
                    return;
                }
                
                if (rate < 0 || rate > 100)
                {
                    await DisplayAlert("⚠️ Validation", "Tax rate must be between 0 and 100", "OK");
                    return;
                }
                
                // Get current brackets to calculate DisplayOrder
                var existingBrackets = await _sqliteService.GetTaxBracketsAsync(); //sos _selectedYear
                var nextDisplayOrder = existingBrackets.Any() ? existingBrackets.Max(b => b.DisplayOrder) + 1 : 0;
                
                // Create or update bracket
                var bracket = _selectedBracket ?? new TaxBracket();
                bracket.ValidFromYear = _selectedYear;
                bracket.UpperLimit = upperLimit;
                bracket.TaxRate = rate;
                
                // If new bracket, assign display order
                if (_selectedBracket == null)
                {
                    bracket.DisplayOrder = nextDisplayOrder;
                    bracket.Bracket_ID = Guid.NewGuid().ToString();
                }
                
                await _sqliteService.SaveTaxBracketAsync(bracket);
                
                // Close popup
                BracketPopup.IsVisible = false;
                
                // Reload data
                await LoadBracketsForYearAsync(_selectedYear);
                
                // Success message
                var message = _selectedBracket == null ? "Tax bracket added successfully!" : "Tax bracket updated successfully!";
                await DisplayAlert("✅ Success", message, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to save: {ex.Message}", "OK");
            }
        }

        private void OnCloseBracketPopup(object sender, EventArgs e)
        {
            BracketPopup.IsVisible = false;
        }
    }

    // Display wrapper for TaxBracket (cumulative model)
    public class TaxBracketDisplay
    {
        public TaxBracket Bracket { get; set; }
        public decimal PreviousLimit { get; set; }

        public TaxBracketDisplay(TaxBracket bracket, decimal previousLimit)
        {
            Bracket = bracket;
            PreviousLimit = previousLimit;
        }

        public string BracketName
        {
            get
            {
                if (PreviousLimit == 0)
                    return $"0-{Bracket.UpperLimit / 1000}K";
                else if (Bracket.UpperLimit >= 999999999)
                    return $"{PreviousLimit / 1000}K+";
                else
                    return $"{PreviousLimit / 1000}K-{Bracket.UpperLimit / 1000}K";
            }
        }
        
        public string RangeFormatted
        {
            get
            {
                if (PreviousLimit == 0)
                    return $"€0 - €{Bracket.UpperLimit:N0}";
                else if (Bracket.UpperLimit >= 999999999)
                    return $"€{PreviousLimit:N0}+";
                else
                    return $"€{PreviousLimit:N0} - €{Bracket.UpperLimit:N0}";
            }
        }
        
        public string RateFormatted => $"{Bracket.TaxRate}%";
        
        public Color RateColor
        {
            get
            {
                // Color-code based on rate
                if (Bracket.TaxRate < 15)
                    return Color.FromArgb("#4CAF50");  // Green - Low
                else if (Bracket.TaxRate < 25)
                    return Color.FromArgb("#2196F3");  // Blue - Medium
                else if (Bracket.TaxRate < 35)
                    return Color.FromArgb("#FF9800");  // Orange - High
                else
                    return Color.FromArgb("#F44336");  // Red - Very High
            }
        }
    }
}
