using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.ViewModels
{
    public partial class TaxBracketViewModel : ObservableObject
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;

        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private ObservableCollection<TaxBracket> taxBrackets = new();

        [ObservableProperty]
        private bool isEditing;

        // Edit fields
        [ObservableProperty]
        private int validFromYear = DateTime.Now.Year;

        [ObservableProperty]
        private string upperLimit = "10000";

        [ObservableProperty]
        private string taxRate = "15";

        private string? _editingBracketId;

        public TaxBracketViewModel(SQLiteService sqliteService, AppwriteService appwriteService)
        {
            _sqliteService = sqliteService;
            _appwriteService = appwriteService;
        }

        [RelayCommand]
        public async Task LoadDataAsync()
        {
            if (IsBusy) return;
            IsBusy = true;

            try
            {
                var brackets = await _sqliteService.GetTaxBracketsAsync();
                TaxBrackets.Clear();
                foreach (var bracket in brackets)
                    TaxBrackets.Add(bracket);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to load tax brackets: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void AddBracket()
        {
            ValidFromYear = DateTime.Now.Year;
            UpperLimit = "10000";
            TaxRate = "15";
            _editingBracketId = null;
            IsEditing = true;
        }

        [RelayCommand]
        private void EditBracket(TaxBracket bracket)
        {
            if (bracket == null) return;

            ValidFromYear = bracket.ValidFromYear;
            UpperLimit = bracket.UpperLimit.ToString();
            TaxRate = bracket.TaxRate.ToString();
            _editingBracketId = bracket.Bracket_ID;
            IsEditing = true;
        }

        [RelayCommand]
        private async Task SaveBracketAsync()
        {
            // Validation
            if (!decimal.TryParse(UpperLimit, out decimal limit) || limit <= 0)
            {
                await Shell.Current.DisplayAlert("Validation", "Invalid upper limit (must be > 0)", "OK");
                return;
            }

            if (!decimal.TryParse(TaxRate, out decimal rate) || rate < 0 || rate > 100)
            {
                await Shell.Current.DisplayAlert("Validation", "Tax rate must be between 0 and 100", "OK");
                return;
            }

            try
            {
                var bracket = new TaxBracket
                {
                    Bracket_ID = _editingBracketId ?? Guid.NewGuid().ToString(),
                    ValidFromYear = ValidFromYear,
                    UpperLimit = limit,
                    TaxRate = rate,
                    DisplayOrder = TaxBrackets.Count
                };

                // Save to SQLite first
                await _sqliteService.SaveTaxBracketAsync(bracket);

                // Try Appwrite sync
                try
                {
                    await _appwriteService.SaveTaxBracketAsync(bracket);
                }
                catch (Exception appwriteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite sync failed: {appwriteEx.Message}");
                    await Shell.Current.DisplayAlert(
                        "⚠️ Sync Warning",
                        "Saved locally but couldn't sync to cloud. Will sync later.",
                        "OK"
                    );
                }

                IsEditing = false;
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to save: {ex.Message}", "OK");
            }
        }

        [RelayCommand]
        private void CancelEdit()
        {
            IsEditing = false;
        }

        [RelayCommand]
        private async Task DeleteBracketAsync(TaxBracket bracket)
        {
            if (bracket == null) return;

            var confirm = await Shell.Current.DisplayAlert(
                "Confirm Delete",
                $"Delete tax bracket €{bracket.UpperLimit:N0} at {bracket.TaxRate}%?",
                "Yes",
                "No"
            );

            if (!confirm) return;

            try
            {
                // Delete from SQLite first
                await _sqliteService.DeleteTaxBracketAsync(bracket);
                
                // Try Appwrite delete
                try
                {
                    await _appwriteService.DeleteTaxBracketAsync(bracket.Bracket_ID);
                }
                catch (Exception appwriteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite delete failed: {appwriteEx.Message}");
                }

                TaxBrackets.Remove(bracket);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }

        [RelayCommand]
        private async Task CreateDefaultBracketsAsync()
        {
            var confirm = await Shell.Current.DisplayAlert(
                "Create Default Brackets",
                "Create default Greek tax brackets for 2024+?\n\n" +
                "€0-€10,000: 15%\n" +
                "€10,000-€20,000: 25%\n" +
                "€20,000-€30,000: 35%\n" +
                "€30,000+: 45%",
                "Yes",
                "No"
            );

            if (!confirm) return;

            try
            {
                // Greek short-term rental tax brackets 2024+
                // Format: (UpperLimit, TaxRate)
                var defaultBrackets = new[]
                {
                    new TaxBracket
                    {
                        Bracket_ID = Guid.NewGuid().ToString(),
                        ValidFromYear = 2024,
                        UpperLimit = 10000,
                        TaxRate = 15,
                        DisplayOrder = 0
                    },
                    new TaxBracket
                    {
                        Bracket_ID = Guid.NewGuid().ToString(),
                        ValidFromYear = 2024,
                        UpperLimit = 20000,
                        TaxRate = 25,
                        DisplayOrder = 1
                    },
                    new TaxBracket
                    {
                        Bracket_ID = Guid.NewGuid().ToString(),
                        ValidFromYear = 2024,
                        UpperLimit = 30000,
                        TaxRate = 35,
                        DisplayOrder = 2
                    },
                    new TaxBracket
                    {
                        Bracket_ID = Guid.NewGuid().ToString(),
                        ValidFromYear = 2024,
                        UpperLimit = 40000,
                        TaxRate = 45,
                        DisplayOrder = 3
                    }
                };

                foreach (var bracket in defaultBrackets)
                {
                    await _sqliteService.SaveTaxBracketAsync(bracket);
                }

                await LoadDataAsync();
                await Shell.Current.DisplayAlert("Success", "Default tax brackets created!\n\nLast bracket (€40,000+) applies to all income above €40,000.", "OK");
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to create defaults: {ex.Message}", "OK");
            }
        }

        [RelayCommand]
        private async Task CalculateSampleTaxAsync()
        {
            var income = await Shell.Current.DisplayPromptAsync(
                "Calculate Tax",
                "Enter annual income:",
                "Calculate",
                "Cancel",
                "25000",
                keyboard: Keyboard.Numeric
            );

            if (string.IsNullOrWhiteSpace(income)) return;

            if (!decimal.TryParse(income, out decimal incomeAmount))
            {
                await Shell.Current.DisplayAlert("Error", "Invalid income amount", "OK");
                return;
            }

            var year = DateTime.Now.Year;
            var tax = await _sqliteService.CalculateTaxAsync(incomeAmount, year);

            await Shell.Current.DisplayAlert(
                "Tax Calculation",
                $"Income: €{incomeAmount:N2}\nYear: {year}\nTax: €{tax:N2}\nNet: €{(incomeAmount - tax):N2}",
                "OK"
            );
        }
    }
}
