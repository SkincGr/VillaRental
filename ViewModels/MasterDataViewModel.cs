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
    public partial class MasterDataViewModel : ObservableObject
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;

        [ObservableProperty]
        private bool isBusy;

        // Customers
        [ObservableProperty]
        private ObservableCollection<Customer> customers = new();

        [ObservableProperty]
        private Customer? selectedCustomer;

        // Nationalities
        [ObservableProperty]
        private ObservableCollection<Nationality> nationalities = new();

        [ObservableProperty]
        private Nationality? selectedNationality;

        // Platforms
        [ObservableProperty]
        private ObservableCollection<Models.Platform> platforms = new();

        [ObservableProperty]
        private Models.Platform? selectedPlatform;

        // Edit mode flags
        [ObservableProperty]
        private bool isEditingCustomer;

        [ObservableProperty]
        private bool isEditingNationality;

        [ObservableProperty]
        private bool isEditingPlatform;

        // Edit data
        [ObservableProperty]
        private string customerName = "";

        [ObservableProperty]
        private string customerEmail = "";

        [ObservableProperty]
        private string customerPhone = "";

        [ObservableProperty]
        private Nationality? customerNationality;

        [ObservableProperty]
        private string nationalityName = "";

        [ObservableProperty]
        private string platformName = "";

        [ObservableProperty]
        private float platformCommission;

        [ObservableProperty]
        private bool platformTaxAble = true;

        [ObservableProperty]
        private int platformPaymentWay;

        private string? _editingCustomerId;
        private string? _editingNationalityId;
        private string? _editingPlatformId;

        public MasterDataViewModel(SQLiteService sqliteService, AppwriteService appwriteService)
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
                var customersTask = _sqliteService.GetCustomersAsync();
                var nationalitiesTask = _sqliteService.GetNationalitiesAsync();
                var platformsTask = _sqliteService.GetPlatformsAsync();

                await Task.WhenAll(customersTask, nationalitiesTask, platformsTask);

                Customers.Clear();
                foreach (var customer in (await customersTask).OrderBy(c => c.Name))
                    Customers.Add(customer);

                Nationalities.Clear();
                foreach (var nationality in (await nationalitiesTask).OrderBy(n => n.Nationallity))
                    Nationalities.Add(nationality);

                Platforms.Clear();
                foreach (var platform in (await platformsTask).OrderBy(p => p.Name))
                    Platforms.Add(platform);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        #region Customer Commands

        [RelayCommand]
        private void AddCustomer()
        {
            CustomerName = "";
            CustomerEmail = "";
            CustomerPhone = "";
            CustomerNationality = null;
            _editingCustomerId = null;
            IsEditingCustomer = true;
        }

        [RelayCommand]
        private void EditCustomer(Customer customer)
        {
            if (customer == null) return;

            CustomerName = customer.Name;
            CustomerEmail = customer.Email ?? "";
            CustomerPhone = customer.Phone ?? "";
            CustomerNationality = Nationalities.FirstOrDefault(n => n.Nat_ID == customer.Nat_ID);
            _editingCustomerId = customer.Custom_ID;
            IsEditingCustomer = true;
        }

        [RelayCommand]
        private async Task SaveCustomerAsync()
        {
            if (string.IsNullOrWhiteSpace(CustomerName))
            {
                await Shell.Current.DisplayAlert("Validation", "Customer name is required", "OK");
                return;
            }

            try
            {
                var customer = new Customer
                {
                    Custom_ID = _editingCustomerId ?? Guid.NewGuid().ToString(),
                    Name = CustomerName,
                    Email = CustomerEmail,
                    Phone = CustomerPhone,
                    Nat_ID = CustomerNationality?.Nat_ID
                };

                // Save to SQLite first
                await _sqliteService.SaveCustomerAsync(customer);
                
                // Try to sync with Appwrite
                try
                {
                    await _appwriteService.SaveCustomerAsync(customer);
                }
                catch (Exception appwriteEx)
                {
                    // Log but don't fail - allow offline work
                    System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite sync failed: {appwriteEx.Message}");
                    await Shell.Current.DisplayAlert(
                        "⚠️ Sync Warning", 
                        "Saved locally but couldn't sync to cloud. Will sync later.", 
                        "OK"
                    );
                }

                if (_editingCustomerId == null)
                {
                    // New customer
                    Customers.Add(customer);
                }
                else
                {
                    // Update existing
                    var existing = Customers.FirstOrDefault(c => c.Custom_ID == _editingCustomerId);
                    if (existing != null)
                    {
                        existing.Name = customer.Name;
                        existing.Email = customer.Email;
                        existing.Phone = customer.Phone;
                        existing.Nat_ID = customer.Nat_ID;
                    }
                }

                IsEditingCustomer = false;
                await LoadDataAsync(); // Refresh list
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to save customer: {ex.Message}", "OK");
            }
        }

        [RelayCommand]
        private void CancelCustomerEdit()
        {
            IsEditingCustomer = false;
        }

        [RelayCommand]
        private async Task DeleteCustomerAsync(Customer customer)
        {
            if (customer == null) return;

            var confirm = await Shell.Current.DisplayAlert(
                "Confirm Delete",
                $"Delete customer '{customer.Name}'?",
                "Yes",
                "No"
            );

            if (!confirm) return;

            try
            {
                // Delete from SQLite first
                await _sqliteService.DeleteCustomerAsync(customer);
                
                // Try to delete from Appwrite
                try
                {
                    await _appwriteService.DeleteCustomerAsync(customer.Custom_ID);
                }
                catch (Exception appwriteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite delete failed: {appwriteEx.Message}");
                    // Continue - already deleted from SQLite
                }
                
                Customers.Remove(customer);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }

        #endregion

        #region Nationality Commands

        [RelayCommand]
        private void AddNationality()
        {
            NationalityName = "";
            _editingNationalityId = null;
            IsEditingNationality = true;
        }

        [RelayCommand]
        private void EditNationality(Nationality nationality)
        {
            if (nationality == null) return;

            NationalityName = nationality.Nationallity;
            _editingNationalityId = nationality.Nat_ID;
            IsEditingNationality = true;
        }

        [RelayCommand]
        private async Task SaveNationalityAsync()
        {
            if (string.IsNullOrWhiteSpace(NationalityName))
            {
                await Shell.Current.DisplayAlert("Validation", "Nationality name is required", "OK");
                return;
            }

            try
            {
                var nationality = new Nationality
                {
                    Nat_ID = _editingNationalityId ?? Guid.NewGuid().ToString(),
                    Nationallity = NationalityName
                };

                // Save to SQLite first
                await _sqliteService.SaveNationalityAsync(nationality);
                
                // Try to sync with Appwrite
                try
                {
                    await _appwriteService.SaveNationalityAsync(nationality);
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

                if (_editingNationalityId == null)
                {
                    Nationalities.Add(nationality);
                }
                else
                {
                    var existing = Nationalities.FirstOrDefault(n => n.Nat_ID == _editingNationalityId);
                    if (existing != null)
                    {
                        existing.Nationallity = nationality.Nationallity;
                    }
                }

                IsEditingNationality = false;
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to save nationality: {ex.Message}", "OK");
            }
        }

        [RelayCommand]
        private void CancelNationalityEdit()
        {
            IsEditingNationality = false;
        }

        [RelayCommand]
        private async Task DeleteNationalityAsync(Nationality nationality)
        {
            if (nationality == null) return;

            var confirm = await Shell.Current.DisplayAlert(
                "Confirm Delete",
                $"Delete nationality '{nationality.Nationallity}'?",
                "Yes",
                "No"
            );

            if (!confirm) return;

            try
            {
                // Delete from SQLite first
                await _sqliteService.DeleteNationalityAsync(nationality);
                
                // Try to delete from Appwrite
                try
                {
                    await _appwriteService.DeleteNationalityAsync(nationality.Nat_ID);
                }
                catch (Exception appwriteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite delete failed: {appwriteEx.Message}");
                }
                
                Nationalities.Remove(nationality);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }

        #endregion

        #region Platform Commands

        [RelayCommand]
        private void AddPlatform()
        {
            PlatformName = "";
            PlatformCommission = 0;
            PlatformTaxAble = true;
            PlatformPaymentWay = 0;
            _editingPlatformId = null;
            IsEditingPlatform = true;
        }

        [RelayCommand]
        private void EditPlatform(Models.Platform platform)
        {
            if (platform == null) return;

            PlatformName = platform.Name;
            PlatformCommission = (float)platform.Commission;
            PlatformTaxAble = platform.TaxAble;
            PlatformPaymentWay = platform.PaymentWay;
            _editingPlatformId = platform.Platform_ID;
            IsEditingPlatform = true;
        }

        [RelayCommand]
        private async Task SavePlatformAsync()
        {
            if (string.IsNullOrWhiteSpace(PlatformName))
            {
                await Shell.Current.DisplayAlert("Validation", "Platform name is required", "OK");
                return;
            }

            try
            {
                var platform = new Models.Platform
                {
                    Platform_ID = _editingPlatformId ?? Guid.NewGuid().ToString(),
                    Name = PlatformName,
                    Commission = (decimal)PlatformCommission,
                    TaxAble = PlatformTaxAble,
                    PaymentWay = PlatformPaymentWay
                };

                // Save to SQLite first
                await _sqliteService.SavePlatformAsync(platform);
                
                // Try to sync with Appwrite
                try
                {
                    await _appwriteService.SavePlatformAsync(platform);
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

                if (_editingPlatformId == null)
                {
                    Platforms.Add(platform);
                }
                else
                {
                    var existing = Platforms.FirstOrDefault(p => p.Platform_ID == _editingPlatformId);
                    if (existing != null)
                    {
                        existing.Name = platform.Name;
                        existing.Commission = platform.Commission;
                        existing.TaxAble = platform.TaxAble;
                        existing.PaymentWay = platform.PaymentWay;
                    }
                }

                IsEditingPlatform = false;
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to save platform: {ex.Message}", "OK");
            }
        }

        [RelayCommand]
        private void CancelPlatformEdit()
        {
            IsEditingPlatform = false;
        }

        [RelayCommand]
        private async Task DeletePlatformAsync(Models.Platform platform)
        {
            if (platform == null) return;

            var confirm = await Shell.Current.DisplayAlert(
                "Confirm Delete",
                $"Delete platform '{platform.Name}'?",
                "Yes",
                "No"
            );

            if (!confirm) return;

            try
            {
                // Delete from SQLite first
                await _sqliteService.DeletePlatformAsync(platform);
                
                // Try to delete from Appwrite
                try
                {
                    await _appwriteService.DeletePlatformAsync(platform.Platform_ID!);
                }
                catch (Exception appwriteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite delete failed: {appwriteEx.Message}");
                }
                
                Platforms.Remove(platform);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }

        #endregion

        #region Pagination Support Methods

        /// <summary>
        /// Get all customers as List for pagination
        /// </summary>
        public async Task<List<Customer>> GetAllCustomersAsync()
        {
            return await _sqliteService.GetCustomersAsync();
        }

        /// <summary>
        /// Get all nationalities as List for pagination
        /// </summary>
        public async Task<List<Nationality>> GetAllNationalitiesAsync()
        {
            return await _sqliteService.GetNationalitiesAsync();
        }

        /// <summary>
        /// Get all platforms as List for pagination
        /// </summary>
        public async Task<List<Models.Platform>> GetAllPlatformsAsync()
        {
            return await _sqliteService.GetPlatformsAsync();
        }

        /// <summary>
        /// Public save methods for pagination page
        /// </summary>
        public async Task SaveCustomerAsync(Customer customer)
        {
            await _sqliteService.SaveCustomerAsync(customer);
            
            // Try Appwrite sync
            try
            {
                await _appwriteService.SaveCustomerAsync(customer);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite sync failed: {ex.Message}");
            }
        }

        public async Task SaveNationalityAsync(Nationality nationality)
        {
            await _sqliteService.SaveNationalityAsync(nationality);
            
            // Try Appwrite sync
            try
            {
                await _appwriteService.SaveNationalityAsync(nationality);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite sync failed: {ex.Message}");
            }
        }

        public async Task SavePlatformAsync(Models.Platform platform)
        {
            await _sqliteService.SavePlatformAsync(platform);
            
            // Try Appwrite sync
            try
            {
                await _appwriteService.SavePlatformAsync(platform);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite sync failed: {ex.Message}");
            }
        }

        // Note: Delete methods already exist as [RelayCommand] private methods above
        // They are accessible via DeleteCustomerCommand, DeleteNationalityCommand, DeletePlatformCommand

        /// <summary>
        /// Public delete methods for MasterDataPage
        /// </summary>
        public async Task DeleteCustomer(Customer customer)
        {
            await DeleteCustomerAsync(customer);
        }

        public async Task DeleteNationality(Nationality nationality)
        {
            await DeleteNationalityAsync(nationality);
        }

        public async Task DeletePlatform(Models.Platform platform)
        {
            await DeletePlatformAsync(platform);
        }

        /// <summary>
        /// Convenience methods for Add/Update (using Save)
        /// </summary>
        public async Task AddCustomer(Customer customer)
        {
            await SaveCustomerAsync(customer);
        }

        public async Task UpdateCustomer(Customer customer)
        {
            await SaveCustomerAsync(customer);
        }

        public async Task AddNationality(Nationality nationality)
        {
            await SaveNationalityAsync(nationality);
        }

        public async Task UpdateNationality(Nationality nationality)
        {
            await SaveNationalityAsync(nationality);
        }

        public async Task AddPlatform(Models.Platform platform)
        {
            await SavePlatformAsync(platform);
        }

        public async Task UpdatePlatform(Models.Platform platform)
        {
            await SavePlatformAsync(platform);
        }

        #endregion
    }
}
