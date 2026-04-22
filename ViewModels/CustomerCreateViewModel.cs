using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.ViewModels
{
    public class CustomerCreateViewModel : BaseViewModel
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;
        
        private string _name = string.Empty;
        private string _email = string.Empty;
        private string _phone = string.Empty;
        private string _errorMessage = string.Empty;
        private Nationality? _selectedNationality;
        private ObservableCollection<Nationality> _nationalities = new();

        public Customer? CreatedCustomer { get; private set; }

        public CustomerCreateViewModel(SQLiteService sqliteService, AppwriteService appwriteService)
        {
            _sqliteService = sqliteService;
            _appwriteService = appwriteService;
            Title = "Νέος Πελάτης";

            SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
            CancelCommand = new Command(async () => await CancelAsync());
            AddNationalityCommand = new Command(async () => await AddNationalityAsync());
        }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string Phone
        {
            get => _phone;
            set => SetProperty(ref _phone, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public ObservableCollection<Nationality> Nationalities
        {
            get => _nationalities;
            set => SetProperty(ref _nationalities, value);
        }

        public Nationality? SelectedNationality
        {
            get => _selectedNationality;
            set => SetProperty(ref _selectedNationality, value);
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand AddNationalityCommand { get; }

        public async Task InitializeAsync()
        {
            await LoadNationalitiesAsync();
        }

        private async Task LoadNationalitiesAsync()
        {
            try
            {
                var nationalities = await _sqliteService.GetNationalitiesAsync();
                Nationalities.Clear();
                foreach (var nationality in nationalities)
                    Nationalities.Add(nationality);
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Σφάλμα φόρτωσης: {ex.Message}";
            }
        }

        private async Task AddNationalityAsync()
        {
            var result = await Application.Current!.MainPage!.DisplayPromptAsync(
                "Νέα Εθνικότητα",
                "Όνομα εθνικότητας (π.χ. Greek, British):",
                "Αποθήκευση",
                "Ακύρωση",
                placeholder: "π.χ. Greek");

            if (!string.IsNullOrWhiteSpace(result))
            {
                try
                {
                    var nationality = new Nationality
                    {
                        Nat_ID = Guid.NewGuid().ToString(),
                        Nationallity = result.Trim(),
                        Symbol = string.Empty
                    };

                    await _sqliteService.SaveNationalityAsync(nationality);
                    
                    try
                    {
                        await _appwriteService.CreateNationalityAsync(nationality);
                    }
                    catch { /* Appwrite optional */ }

                    await LoadNationalitiesAsync();
                    SelectedNationality = nationality;

                    await Application.Current.MainPage.DisplayAlert("Επιτυχία", "Η εθνικότητα προστέθηκε", "OK");
                }
                catch (Exception ex)
                {
                    ErrorMessage = $"Σφάλμα: {ex.Message}";
                }
            }
        }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                ErrorMessage = "Το όνομα είναι υποχρεωτικό";
                return;
            }

            if (SelectedNationality == null)
            {
                ErrorMessage = "Η εθνικότητα είναι υποχρεωτική";
                return;
            }

            if (string.IsNullOrWhiteSpace(Phone))
            {
                ErrorMessage = "Το τηλέφωνο είναι υποχρεωτικό";
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                var customer = new Customer
                {
                    Custom_ID = Guid.NewGuid().ToString(),
                    Name = Name.Trim(),
                    Nat_ID = SelectedNationality.Nat_ID,
                    Email = Email?.Trim() ?? string.Empty,
                    Phone = Phone.Trim()
                };

                await _sqliteService.SaveCustomerAsync(customer);

                try
                {
                    await _appwriteService.CreateCustomerAsync(customer);
                }
                catch { /* Appwrite optional */ }

                CreatedCustomer = customer;

                await Application.Current!.MainPage!.DisplayAlert("Επιτυχία", "Ο πελάτης προστέθηκε", "OK");
                await Application.Current.MainPage.Navigation.PopModalAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Σφάλμα: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CancelAsync()
        {
            await Application.Current!.MainPage!.Navigation.PopModalAsync();
        }
    }
}
