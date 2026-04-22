using System.Collections.ObjectModel;
using VillaRentalApp.Models;
using VillaRentalApp.Services;
using VillaRentalApp.Helpers;

namespace VillaRentalApp.Views.Pages
{
    public partial class ExpensesPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private ObservableCollection<Expense> _expenses = new();
        private ObservableCollection<ExpenseCategorySummary> _categorySummaries = new();
        private Expense? _selectedExpense;
        private int _selectedYear;

        public ExpensesPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            
            InitializeYearPicker();
            PopupDate.Date = DateTime.Today;
            PopupCategory.SelectedIndexChanged += OnPopupCategoryChanged;
            
            _ = LoadExpensesAsync();
        }

        private void InitializeYearPicker()
        {
            // Add years from 2020 to current year + 1
            var currentYear = DateTime.Now.Year;
            var years = new List<int>();
            
            for (int year = 2020; year <= currentYear + 1; year++)
            {
                years.Add(year);
            }
            
            YearPicker.ItemsSource = years;
            YearPicker.SelectedItem = currentYear;
            _selectedYear = currentYear;
        }

        private async Task LoadExpensesAsync()
        {
            try
            {
                // Load all expenses for selected year
                var allExpenses = await _sqliteService.GetExpensesAsync();
                var yearExpenses = allExpenses
                    .Where(e => e.Year == _selectedYear)
                    .OrderByDescending(e => e.Date)
                    .ToList();
                
                _expenses.Clear();
                foreach (var expense in yearExpenses)
                {
                    _expenses.Add(expense);
                }
                
                ExpensesCollectionView.ItemsSource = _expenses;
                
                // Update empty state
                EmptyState.IsVisible = _expenses.Count == 0;
                
                // Calculate summaries
                CalculateSummaries();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load expenses: {ex.Message}", "OK");
            }
        }

        private void CalculateSummaries()
        {
            // Calculate category summaries
            var categories = new[] { "Ρεύμα", "Νερό", "Καθαρισμός", "Κήπος", "Καθαριστήριο", "Εξοπλισμός" };
            
            _categorySummaries.Clear();
            
            foreach (var category in categories)
            {
                var categoryExpenses = _expenses.Where(e => e.Category == category).ToList();
                
                if (categoryExpenses.Any())
                {
                    var total = categoryExpenses.Sum(e => e.Amount);
                    var count = categoryExpenses.Count;
                    
                    _categorySummaries.Add(new ExpenseCategorySummary
                    {
                        Category = category,
                        Total = total,
                        Count = count,
                        Icon = categoryExpenses.First().CategoryIcon,
                        Color = categoryExpenses.First().CategoryColor
                    });
                }
            }
            
            // Add "Other" category for custom categories
            var otherExpenses = _expenses
                .Where(e => !categories.Contains(e.Category))
                .ToList();
            
            if (otherExpenses.Any())
            {
                _categorySummaries.Add(new ExpenseCategorySummary
                {
                    Category = "Other",
                    Total = otherExpenses.Sum(e => e.Amount),
                    Count = otherExpenses.Count,
                    Icon = "📝",
                    Color = "#9E9E9E"
                });
            }
            
            CategorySummaryCollectionView.ItemsSource = _categorySummaries;
            
            // Update total
            var totalAmount = _expenses.Sum(e => e.Amount);
            TotalAmountLabel.Text = $"€{totalAmount:F2}";
           // sos TotalCountLabel.Text = $"{_expenses.Count} {(_expenses.Count == 1 ? "expense" : "expenses")}";
        }

        private void OnYearChanged(object sender, EventArgs e)
        {
            if (YearPicker.SelectedItem is int year)
            {
                _selectedYear = year;
                _ = LoadExpensesAsync();
            }
        }

        private void OnAddExpense(object sender, EventArgs e)
        {
            _selectedExpense = null;
            PopupTitle.Text = "Add Expense";
            PopupCategory.SelectedIndex = -1;
            PopupCustomCategory.Text = "";
            PopupCustomCategory.IsVisible = false;
            PopupDescription.Text = "";
            PopupDate.Date = DateTime.Today;
            PopupAmount.Text = "";
            
            ExpensePopup.IsVisible = true;
        }

        private void OnEditExpense(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var expense = button?.BindingContext as Expense;
                
                if (expense != null)
                {
                    _selectedExpense = expense;
                    PopupTitle.Text = "Edit Expense";
                    
                    // Set category
                    var categoryIndex = PopupCategory.Items.IndexOf(expense.Category);
                    if (categoryIndex >= 0)
                    {
                        PopupCategory.SelectedIndex = categoryIndex;
                    }
                    else
                    {
                        // Custom category
                        PopupCategory.SelectedIndex = PopupCategory.Items.Count - 1; // "Custom"
                        PopupCustomCategory.Text = expense.Category;
                        PopupCustomCategory.IsVisible = true;
                    }
                    
                    PopupDescription.Text = expense.Description;
                    PopupDate.Date = expense.Date;
                    PopupAmount.Text = expense.Amount.ToString("F2");
                    
                    ExpensePopup.IsVisible = true;
                }
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", ex.Message, "OK");
            }
        }

        private async void OnDeleteExpense(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var expense = button?.BindingContext as Expense;
                
                if (expense != null)
                {
                    bool confirm = await DisplayAlert(
                        "⚠️ Confirm Delete",
                        $"Delete expense:\n\n{expense.Description}\n€{expense.Amount:F2}?\n\nThis action cannot be undone!",
                        "Yes, Delete",
                        "Cancel");

                    if (confirm)
                    {
                        await _sqliteService.DeleteExpenseAsync(expense);
                        await LoadExpensesAsync();
                        await DisplayAlert("✅ Deleted", "Expense deleted successfully", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }

        private void OnPopupCategoryChanged(object sender, EventArgs e)
        {
            // Show custom category field if "Custom" is selected
            PopupCustomCategory.IsVisible = PopupCategory.SelectedItem as string == "Custom";
        }

        private async void OnSaveExpense(object sender, EventArgs e)
        {
            try
            {
                // Validation
                var category = PopupCategory.SelectedItem as string;
                
                if (string.IsNullOrWhiteSpace(category))
                {
                    await DisplayAlert("⚠️ Validation", "Please select a category", "OK");
                    return;
                }
                
                // If custom category, get the custom value
                if (category == "Custom")
                {
                    if (string.IsNullOrWhiteSpace(PopupCustomCategory.Text))
                    {
                        await DisplayAlert("⚠️ Validation", "Please enter a custom category name", "OK");
                        return;
                    }
                    category = PopupCustomCategory.Text.Trim();
                }
                
                if (string.IsNullOrWhiteSpace(PopupDescription.Text))
                {
                    await DisplayAlert("⚠️ Validation", "Please enter a description", "OK");
                    return;
                }
                
                if (!decimal.TryParse(PopupAmount.Text, out decimal amount) || amount <= 0)
                {
                    await DisplayAlert("⚠️ Validation", "Please enter a valid amount", "OK");
                    return;
                }

                // Create expense object
                var expense = new Expense
                {
                    Expense_ID = _selectedExpense?.Expense_ID ?? Guid.NewGuid().ToString(),
                    Category = category,
                    Description = PopupDescription.Text.Trim(),
                    Date = PopupDate.Date,
                    Amount = amount
                };

                // Save
                await _sqliteService.SaveExpenseAsync(expense);
                
                // Close popup
                ExpensePopup.IsVisible = false;
                
                // Reload
                await LoadExpensesAsync();
                
                // Success message
                var message = _selectedExpense == null ? "Expense added successfully!" : "Expense updated successfully!";
                await DisplayAlert("✅ Success", message, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to save: {ex.Message}", "OK");
            }
        }

        private void OnCloseExpensePopup(object sender, EventArgs e)
        {
            ExpensePopup.IsVisible = false;
        }
    }
}
