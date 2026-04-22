using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.ViewModels
{
    public partial class CustomerEditViewModel : ObservableObject
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;
        private Customer? _originalCustomer;

        [ObservableProperty]
        private string customerId = string.Empty;

        [ObservableProperty]
        private string name = string.Empty;

        [ObservableProperty]
        private string email = string.Empty;

        [ObservableProperty]
        private string phone = string.Empty;

        [ObservableProperty]
        private string selectedNationalityId = string.Empty;

        [ObservableProperty]
        private List<Nationality> nationalities = new();

        [ObservableProperty]
        private bool isLoading;

        [ObservableProperty]
        private bool isEditMode;

        [ObservableProperty]
        private string title = "Add Customer";

        [ObservableProperty]
        private string nameError = string.Empty;

        [ObservableProperty]
        private bool hasNameError;

        public event EventHandler<Customer>? CustomerSaved;
        public event EventHandler? Cancelled;

        public CustomerEditViewModel(SQLiteService sqliteService, AppwriteService appwriteService)
        {
            _sqliteService = sqliteService;
            _appwriteService = appwriteService;
        }

        [RelayCommand]
        private async Task LoadAsync()
        {
            IsLoading = true;
            try
            {
                // Load nationalities
                Nationalities = await _sqliteService.GetNationalitiesAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading data: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
            }
        }

        public void SetCustomer(Customer? customer)
        {
            if (customer == null)
            {
                // Add new customer
                IsEditMode = false;
                Title = "Add New Customer";
                CustomerId = Guid.NewGuid().ToString();
                Name = string.Empty;
                Email = string.Empty;
                Phone = string.Empty;
                SelectedNationalityId = string.Empty;
            }
            else
            {
                // Edit existing customer
                IsEditMode = true;
                Title = "Edit Customer";
                _originalCustomer = customer;
                CustomerId = customer.Custom_ID;
                Name = customer.Name;
                Email = customer.Email ?? string.Empty;
                Phone = customer.Phone ?? string.Empty;
                SelectedNationalityId = customer.Nat_ID ?? string.Empty;
            }

            ClearErrors();
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (!ValidateInputs())
                return;

            IsLoading = true;
            try
            {
                var customer = new Customer
                {
                    Custom_ID = CustomerId,
                    Name = Name.Trim(),
                    Email = Email.Trim(),
                    Phone = Phone.Trim(),
                    Nat_ID = SelectedNationalityId
                };

                // Save to SQLite
                await _sqliteService.SaveCustomerAsync(customer);

                // Save to Appwrite (optional - based on settings)
                try
                {
                    await _appwriteService.SaveCustomerAsync(customer);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Appwrite sync error: {ex.Message}");
                }

                // Notify success
                CustomerSaved?.Invoke(this, customer);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Save error: {ex.Message}");
                // Show error to user
                await Shell.Current.DisplayAlert("Error", $"Failed to save customer: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void Cancel()
        {
            Cancelled?.Invoke(this, EventArgs.Empty);
        }

        private bool ValidateInputs()
        {
            ClearErrors();
            bool isValid = true;

            // Validate name (required)
            if (string.IsNullOrWhiteSpace(Name))
            {
                NameError = "Name is required";
                HasNameError = true;
                isValid = false;
            }
            else if (Name.Trim().Length < 2)
            {
                NameError = "Name must be at least 2 characters";
                HasNameError = true;
                isValid = false;
            }

            return isValid;
        }

        private void ClearErrors()
        {
            NameError = string.Empty;
            HasNameError = false;
        }

        partial void OnNameChanged(string value)
        {
            // Clear error when user starts typing
            if (!string.IsNullOrWhiteSpace(value))
            {
                ClearErrors();
            }
        }
    }
}
