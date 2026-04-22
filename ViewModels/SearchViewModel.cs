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
    public class SearchViewModel : BaseViewModel
    {
        private readonly SQLiteService _sqliteService;
        private int? _selectedYear;
        private int? _selectedMonth;
        private Platform? _selectedPlatform;
        private Nationality? _selectedNationality;
        
        private ObservableCollection<int> _years = new();
        private ObservableCollection<int> _months = new();
        private ObservableCollection<Platform> _platforms = new();
        private ObservableCollection<Nationality> _nationalities = new();
        private ObservableCollection<ReservationDisplayItem> _results = new();

        public event EventHandler<SearchResult>? SearchExecuted;

        public SearchViewModel(SQLiteService sqliteService)
        {
            _sqliteService = sqliteService;
            Title = "Αναζήτηση";
            
            Years = new ObservableCollection<int>();
            Months = new ObservableCollection<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
            Platforms = new ObservableCollection<Platform>();
            Nationalities = new ObservableCollection<Nationality>();
            Results = new ObservableCollection<ReservationDisplayItem>();

            SearchCommand = new Command(async () => await SearchAsync());
            ClearCommand = new Command(ClearFilters);
            LoadFiltersCommand = new Command(async () => await LoadFiltersAsync());
        }

        public ObservableCollection<int> Years
        {
            get => _years;
            set => SetProperty(ref _years, value);
        }

        public ObservableCollection<int> Months
        {
            get => _months;
            set => SetProperty(ref _months, value);
        }

        public ObservableCollection<Platform> Platforms
        {
            get => _platforms;
            set => SetProperty(ref _platforms, value);
        }

        public ObservableCollection<Nationality> Nationalities
        {
            get => _nationalities;
            set => SetProperty(ref _nationalities, value);
        }

        public ObservableCollection<ReservationDisplayItem> Results
        {
            get => _results;
            set => SetProperty(ref _results, value);
        }

        public int? SelectedYear
        {
            get => _selectedYear;
            set => SetProperty(ref _selectedYear, value);
        }

        public int? SelectedMonth
        {
            get => _selectedMonth;
            set => SetProperty(ref _selectedMonth, value);
        }

        public Platform? SelectedPlatform
        {
            get => _selectedPlatform;
            set => SetProperty(ref _selectedPlatform, value);
        }

        public Nationality? SelectedNationality
        {
            get => _selectedNationality;
            set => SetProperty(ref _selectedNationality, value);
        }

        public ICommand SearchCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand LoadFiltersCommand { get; }

        public async Task LoadFiltersAsync()
        {
            try
            {
                var currentYear = DateTime.Now.Year;
                Years.Clear();
                for (int year = currentYear - 2; year <= currentYear + 2; year++)
                {
                    Years.Add(year);
                }

                var platforms = await _sqliteService.GetPlatformsAsync();
                var nationalities = await _sqliteService.GetNationalitiesAsync();

                Platforms.Clear();
                Platforms.Add(new Platform { Platform_ID = string.Empty, Name = "-- Όλες --" });  // UPDATED field name
                foreach (var platform in platforms)
                    Platforms.Add(platform);

                Nationalities.Clear();
                Nationalities.Add(new Nationality { Nat_ID = string.Empty, Nationallity = "-- Όλες --" });
                foreach (var nationality in nationalities)
                    Nationalities.Add(nationality);
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", $"Αποτυχία φόρτωσης φίλτρων: {ex.Message}", "OK");
            }
        }

        private async Task SearchAsync()
        {
            if (IsBusy) return;
            IsBusy = true;

            try
            {
                var reservations = await _sqliteService.QueryReservationsAsync(
                    year: SelectedYear,
                    month: SelectedMonth,
                    platformId: SelectedPlatform?.Platform_ID,
                    nationalityId: SelectedNationality?.Nat_ID
                );

                var customers = await _sqliteService.GetCustomersAsync();
                var nationalities = await _sqliteService.GetNationalitiesAsync();
                var platforms = await _sqliteService.GetPlatformsAsync();
                // DELETED: var houses = await _sqliteService.GetHousesAsync();

                Results.Clear();
                foreach (var reservation in reservations)
                {
                    var customer = customers.FirstOrDefault(c => c.Custom_ID == reservation.Custom_ID);
                    var nationality = nationalities.FirstOrDefault(n => n.Nat_ID == customer?.Nat_ID);
                    var platform = platforms.FirstOrDefault(p => p.Platform_ID == reservation.Platform_ID);
                    // DELETED: var house = houses.FirstOrDefault(h => h.House_ID == reservation.House_ID);

                    Results.Add(new ReservationDisplayItem
                    {
                        Reservation = reservation,
                        Reservation_ID = reservation.Reser_ID,  // Fixed: Reser_ID not Reservation_ID
                        CustomerName = customer?.Name ?? "Άγνωστος",  // UPDATED field name
                        // DELETED: HouseName
                        PlatformName = platform?.Name ?? "N/A",  // UPDATED field name
                        Nationality = nationality?.Nationallity ?? "N/A",
                        StartDate = reservation.StartDate,
                        EndDate = reservation.EndDate,
                        Fee = reservation.Fee,
                        NetProfit = reservation.Fee * (decimal)(1 - (platform?.Commission ?? 0)),  // Cast to decimal
                        NumOfVisitors = reservation.NumOfVisitors,
                        Kids = reservation.Kids
                        // MonthYear is computed property, no need to set
                    });
                }

                if (Results.Count == 0)
                {
                    await Shell.Current.DisplayAlert("Αποτελέσματα", "Δεν βρέθηκαν κρατήσεις", "OK");
                }
                else
                {
                    // Build filter description
                    var filterParts = new List<string>();
                    if (SelectedYear.HasValue) filterParts.Add($"Έτος: {SelectedYear}");
                    if (SelectedMonth.HasValue) filterParts.Add($"Μήνας: {SelectedMonth}");
                    if (SelectedPlatform != null && !string.IsNullOrEmpty(SelectedPlatform.Platform_ID))
                        filterParts.Add($"Platform: {SelectedPlatform.Name}");
                    if (SelectedNationality != null && !string.IsNullOrEmpty(SelectedNationality.Nat_ID))
                        filterParts.Add($"Εθνικότητα: {SelectedNationality.Nationallity}");

                    var filterDescription = filterParts.Count > 0 
                        ? string.Join(" | ", filterParts) 
                        : "Όλες οι κρατήσεις";

                    // Raise event with search criteria
                    SearchExecuted?.Invoke(this, new SearchResult
                    {
                        StartDate = SelectedYear.HasValue && SelectedMonth.HasValue
                            ? new DateTime(SelectedYear.Value, SelectedMonth.Value, 1)
                            : DateTime.MinValue,  // Use MinValue instead of null
                        Platform = SelectedPlatform?.Platform_ID ?? string.Empty,
                        FilterDescription = $"{filterDescription} ({Results.Count} αποτελέσματα)"
                    });
                }
            }
            catch (Exception ex)
            {
                await Shell.Current.DisplayAlert("Σφάλμα", $"Αποτυχία αναζήτησης: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ClearFilters()
        {
            SelectedYear = null;
            SelectedMonth = null;
            SelectedPlatform = null;
            SelectedNationality = null;
            Results.Clear();
        }

        public async Task InitializeAsync()
        {
            await LoadFiltersAsync();
        }
    }
}
