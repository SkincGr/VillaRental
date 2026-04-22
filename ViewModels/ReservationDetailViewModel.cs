using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using VillaRentalApp.Models;
using VillaRentalApp.Services;
using VillaRentalApp.Views.Pages;
using Platform = VillaRentalApp.Models.Platform;

namespace VillaRentalApp.ViewModels
{
    public class ReservationDetailViewModel : BaseViewModel
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;
        
        private string _mode = string.Empty;
        private Reservation? _reservation;
        
        // Customer Search
        private string _customerSearchText = string.Empty;
        private Customer? _selectedCustomer;
        private ObservableCollection<Customer> _allCustomers = new();
        private ObservableCollection<Customer> _customerSuggestions = new();
        private bool _showCustomerSuggestions;
        
        private Platform? _selectedPlatform;
        private DateTime _startDate = DateTime.Now;
        private DateTime _endDate = DateTime.Now.AddDays(7);
        private decimal _fee;
        private int _numOfVisitors = 2;
        private string _notes = string.Empty;

        private ObservableCollection<Platform> _platforms = new();

        public ReservationDetailViewModel(SQLiteService sqliteService, AppwriteService appwriteService)
        {
            _sqliteService = sqliteService;
            _appwriteService = appwriteService;
            
            AllCustomers = new ObservableCollection<Customer>();
            CustomerSuggestions = new ObservableCollection<Customer>();
            Platforms = new ObservableCollection<Platform>();

            SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
            CancelCommand = new Command(async () => await CancelAsync());
            LoadDataCommand = new Command(async () => await LoadPickerDataAsync());
            SearchCustomerCommand = new Command(() => FilterCustomers(CustomerSearchText));
            AddCustomerCommand = new Command(async () => await AddCustomerAsync());
        }

        public string Mode
        {
            get => _mode;
            set
            {
                SetProperty(ref _mode, value);
                Title = value == "Add" ? "Νέα Κράτηση" : "Επεξεργασία Κράτησης";
            }
        }

        public Reservation? Reservation
        {
            get => _reservation;
            set
            {
                SetProperty(ref _reservation, value);
                if (value != null)
                {
                    StartDate = value.StartDate;
                    EndDate = value.EndDate;
                    Fee = value.Fee;
                    NumOfVisitors = value.NumOfVisitors;
                    Notes = value.Notes;
                }
            }
        }

        // Customer Search Properties
        public string CustomerSearchText
        {
            get => _customerSearchText;
            set
            {
                if (SetProperty(ref _customerSearchText, value))
                {
                    FilterCustomers(value);
                }
            }
        }

        public ObservableCollection<Customer> AllCustomers
        {
            get => _allCustomers;
            set => SetProperty(ref _allCustomers, value);
        }

        public ObservableCollection<Customer> CustomerSuggestions
        {
            get => _customerSuggestions;
            set => SetProperty(ref _customerSuggestions, value);
        }

        public bool ShowCustomerSuggestions
        {
            get => _showCustomerSuggestions;
            set => SetProperty(ref _showCustomerSuggestions, value);
        }

        public ObservableCollection<Platform> Platforms
        {
            get => _platforms;
            set => SetProperty(ref _platforms, value);
        }

        public Customer? SelectedCustomer
        {
            get => _selectedCustomer;
            set => SetProperty(ref _selectedCustomer, value);
        }

        public Platform? SelectedPlatform
        {
            get => _selectedPlatform;
            set => SetProperty(ref _selectedPlatform, value);
        }

        public DateTime StartDate
        {
            get => _startDate;
            set => SetProperty(ref _startDate, value);
        }

        public DateTime EndDate
        {
            get => _endDate;
            set => SetProperty(ref _endDate, value);
        }

        public decimal Fee
        {
            get => _fee;
            set => SetProperty(ref _fee, value);
        }

        public int NumOfVisitors
        {
            get => _numOfVisitors;
            set => SetProperty(ref _numOfVisitors, value);
        }

        public string Notes
        {
            get => _notes;
            set => SetProperty(ref _notes, value);
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand LoadDataCommand { get; }
        public ICommand SearchCustomerCommand { get; }
        public ICommand AddCustomerCommand { get; }

        public async Task LoadPickerDataAsync()
        {
            try
            {
                var customers = await _sqliteService.GetCustomersAsync();
                var platforms = await _sqliteService.GetPlatformsAsync();

                AllCustomers.Clear();
                foreach (var customer in customers)
                    AllCustomers.Add(customer);

                Platforms.Clear();
                foreach (var platform in platforms)
                    Platforms.Add(platform);

                if (Reservation != null)
                {
                    SelectedCustomer = AllCustomers.FirstOrDefault(c => c.Custom_ID == Reservation.Custom_ID) ?? null;
                    if (SelectedCustomer != null)
                    {
                        CustomerSearchText = SelectedCustomer.Name;
                    }
                    SelectedPlatform = Platforms.FirstOrDefault(p => p.Platform_ID == Reservation.Platform_ID) ?? null;
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", $"Αποτυχία φόρτωσης: {ex.Message}", "OK");
            }
        }

        public void FilterCustomers(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
            {
                ShowCustomerSuggestions = false;
                CustomerSuggestions.Clear();
                return;
            }

            var filtered = AllCustomers
                .Where(c => c.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                           c.Phone.Contains(searchText, StringComparison.OrdinalIgnoreCase))
                .Take(5)
                .ToList();

            CustomerSuggestions.Clear();
            foreach (var customer in filtered)
                CustomerSuggestions.Add(customer);

            ShowCustomerSuggestions = filtered.Any();
        }

        public void SelectCustomer(Customer customer)
        {
            SelectedCustomer = customer;
            CustomerSearchText = customer.Name;
            ShowCustomerSuggestions = false;
        }

        private async Task AddCustomerAsync()
        {
            try
            {
                var vm = new CustomerCreateViewModel(_sqliteService, _appwriteService);
                
                // Pre-fill name if searched
                if (!string.IsNullOrWhiteSpace(CustomerSearchText))
                {
                    vm.Name = CustomerSearchText;
                }

                var popup = new CustomerCreatePopup(vm);
                await Application.Current!.MainPage!.Navigation.PushModalAsync(popup);

                // Reload customers after popup closes
                await Task.Delay(500); // Give time for popup to close
                await LoadPickerDataAsync();

                // Select the newly created customer
                if (vm.CreatedCustomer != null)
                {
                    SelectCustomer(vm.CreatedCustomer);
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", $"Αποτυχία: {ex.Message}", "OK");
            }
        }

        private async Task SaveAsync()
        {
            if (SelectedCustomer == null || SelectedPlatform == null)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", "Παρακαλώ συμπληρώστε πελάτη και πλατφόρμα", "OK");
                return;
            }

            if (EndDate <= StartDate)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", "Η ημερομηνία λήξης πρέπει να είναι μετά την έναρξη", "OK");
                return;
            }

            if (NumOfVisitors <= 0)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", "Ο αριθμός επισκεπτών πρέπει να είναι τουλάχιστον 1", "OK");
                return;
            }

            IsBusy = true;

            try
            {
                var reservation = Reservation ?? new Reservation();
                reservation.Custom_ID = SelectedCustomer.Custom_ID;
                reservation.Platform_ID = SelectedPlatform.Platform_ID ?? string.Empty;
                reservation.StartDate = StartDate;
                reservation.EndDate = EndDate;
                reservation.Fee = Fee;
                reservation.NumOfVisitors = NumOfVisitors;
                reservation.Notes = Notes;

                // Save to SQLite first
                await _sqliteService.SaveReservationAsync(reservation);

                // Try Appwrite sync
                try
                {
                    if (Mode == "Add")
                    {
                        await _appwriteService.CreateReservationAsync(reservation);
                    }
                    else
                    {
                        await _appwriteService.UpdateReservationAsync(reservation);
                    }
                }
                catch (Exception appwriteEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Appwrite sync failed: {appwriteEx.Message}");
                    // Don't show alert - just log. User data is safe in SQLite.
                }

                await Shell.Current.DisplayAlert("Επιτυχία", "Η κράτηση αποθηκεύτηκε", "OK");
                await Shell.Current.GoToAsync("..");
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", $"Αποτυχία αποθήκευσης: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CancelAsync()
        {
            await Shell.Current.GoToAsync("..");
        }

        public async Task InitializeAsync()
        {
            await LoadPickerDataAsync();
        }
    }
}
