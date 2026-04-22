using System.Collections.ObjectModel;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class DataEditPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private ObservableCollection<CustomerFull> _customers = new();
        private bool _isLoading = false;
        private Customer? _selectedCustomer;

        // ✅ BindableProperty for popup (Android-friendly!)
        public static readonly BindableProperty IsPopupVisibleProperty = 
            BindableProperty.Create(nameof(IsPopupVisible), typeof(bool), typeof(DataEditPage), false);

        public bool IsPopupVisible
        {
            get => (bool)GetValue(IsPopupVisibleProperty);
            set => SetValue(IsPopupVisibleProperty, value);
        }

        // ✅ BindableProperty for empty state
        public static readonly BindableProperty IsEmptyProperty = 
            BindableProperty.Create(nameof(IsEmpty), typeof(bool), typeof(DataEditPage), false);

        public bool IsEmpty
        {
            get => (bool)GetValue(IsEmptyProperty);
            set => SetValue(IsEmptyProperty, value);
        }

        public DataEditPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            BindingContext = this;
            
            _ = LoadCustomersAsync();
        }

        private async Task LoadCustomersAsync()
        {
            if (_isLoading) return;

            try
            {
                _isLoading = true;

                var results = await _sqliteService.GetCustomersFullAsync();
                _customers = new ObservableCollection<CustomerFull>(results);

                CustomerCollectionView.ItemsSource = _customers;
                TotalItemsLabel.Text = $"Customers: {_customers.Count} items";
                
                IsEmpty = _customers.Count == 0;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load customers: {ex.Message}", "OK");
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void OnEditClicked(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                // ❌ WRONG - Looking for Customer
                // var customer = button?.BindingContext as Customer;

                // ✅ CORRECT - BindingContext is CustomerFull!
                var customerFull = button?.BindingContext as CustomerFull;

                if (customerFull != null)
                {
                    // Convert CustomerFull to Customer for editing
                    var customer = new Customer
                    {
                        Custom_ID = customerFull.Custom_ID.ToString(),
                        Name = customerFull.Name,
                        Email = customerFull.Email,
                        Phone = customerFull.Phone,
                        Nat_ID = customerFull.Nat_ID
                    };

                    _selectedCustomer = customer;
                    ShowEditPopup(customer);
                }
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", ex.Message, "OK");
            }
        }
        private void ShowEditPopup(Customer customer)
        {
            PopupTitle.Text = "Edit Customer";
            PopupName.Text = customer.Name;
            PopupEmail.Text = customer.Email;
            PopupPhone.Text = customer.Phone;
            
            IsPopupVisible = true;
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var customer = button?.BindingContext as Customer;
                
                if (customer != null)
                {
                    bool confirm = await DisplayAlert(
                        "⚠️ Confirm Delete",
                        $"Are you sure you want to delete:\n\n👤 {customer.Name}\n📧 {customer.Email}?\n\nThis action CANNOT be undone!",
                        "Yes, Delete",
                        "Cancel");

                    if (confirm)
                    {
                        await _sqliteService.DeleteCustomerAsync(customer);
                        await LoadCustomersAsync();
                        await DisplayAlert("✅ Success", "Customer deleted!", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", ex.Message, "OK");
            }
        }

        private async void OnSavePopupClicked(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PopupName.Text))
                {
                    await DisplayAlert("⚠️ Validation", "Name is required", "OK");
                    return;
                }

                var customer = new Customer
                {
                    Custom_ID = _selectedCustomer?.Custom_ID ?? Guid.NewGuid().ToString(),
                    Name = PopupName.Text.Trim(),
                    Email = PopupEmail.Text?.Trim() ?? "",
                    Phone = PopupPhone.Text?.Trim() ?? "",
                    Nat_ID = _selectedCustomer?.Nat_ID ?? ""
                };

                await _sqliteService.SaveCustomerAsync(customer);
                IsPopupVisible = false;
                _selectedCustomer = null;
                await LoadCustomersAsync();
                await DisplayAlert("✅ Success", "Customer saved!", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", ex.Message, "OK");
            }
        }

        private void OnCancelPopupClicked(object sender, EventArgs e)
        {
            IsPopupVisible = false;
            _selectedCustomer = null;
        }

        private void OnPopupBackgroundTapped(object sender, EventArgs e)
        {
            IsPopupVisible = false;
            _selectedCustomer = null;
        }

        private void OnClosePopupClicked(object sender, EventArgs e)
        {
            IsPopupVisible = false;
            _selectedCustomer = null;
        }

        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            await LoadCustomersAsync();
        }
    }
}
