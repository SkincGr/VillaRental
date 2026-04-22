using System.Collections.ObjectModel;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class ReservationsPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private ObservableCollection<ReservationQueryResult> _reservations = new();
        private List<ReservationQueryResult> _allLoadedReservations = new();  // full results before hide-cancelled filter
        private string? _filterYear  = null;
        private string? _filterMonth = null;
        private bool _isLoading      = false;
        private bool _hideCancelled  = false;   // ✨ toggle state

        private ReservationQueryResult? _selectedReservation;

        // ── BindableProperty for popup visibility ──────────────────────────────
        public static readonly BindableProperty IsPopupVisibleProperty =
            BindableProperty.Create(nameof(IsPopupVisible), typeof(bool), typeof(ReservationsPage), false);

        public bool IsPopupVisible
        {
            get => (bool)GetValue(IsPopupVisibleProperty);
            set => SetValue(IsPopupVisibleProperty, value);
        }

        // ──────────────────────────────────────────────────────────────────────
        public ReservationsPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            BindingContext = this;

            // Default to current year/month
            YearEntry.Text  = DateTime.Now.Year.ToString();
            MonthEntry.Text = "1 - 12";
            YearEntry.Placeholder = DateTime.Now.Year.ToString();
            YearEntry.Placeholder = "1 - 12";

            _ = LoadReservationsAsync();
        }

        // ══════════════════════════════════════════════════════════════════════
        //  LOAD DATA
        // ══════════════════════════════════════════════════════════════════════
        private async Task LoadReservationsAsync(string? year = null, string? month = null)
        {
            if (_isLoading) return;

            try
            {
                _isLoading = true;
                RefreshView.IsRefreshing = true;

                var results = await _sqliteService.ExecuteReservationsQueryAsync(year, month,null );
                _allLoadedReservations = results.ToList();

                ApplyFiltersAndRefresh();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load reservations: {ex.Message}", "OK");
            }
            finally
            {
                RefreshView.IsRefreshing = false;
                _isLoading = false;
            }
        }

        // Apply the hide-cancelled filter to already-loaded data and update UI
        private void ApplyFiltersAndRefresh()
        {
            var visible = _hideCancelled
                ? _allLoadedReservations.Where(r => !r.Canceled).ToList()
                : _allLoadedReservations;

            _reservations = new ObservableCollection<ReservationQueryResult>(visible);

            // Totals (only active reservations)
            var active       = _allLoadedReservations.Where(r => !r.Canceled).ToList();
            decimal totalFee = active.Sum(x => x.Fee);
            int     cancelled = _allLoadedReservations.Count(r => r.Canceled);

            string msg = $"Reservations: {active.Count}";
            if (cancelled > 0)
                msg += $"   🚫 {cancelled} cancelled";
            Messages.Text = msg;

            ReservationsCollectionView.ItemsSource = _reservations;
            UpdateFilterDisplay();
        }

        // ══════════════════════════════════════════════════════════════════════
        //  FILTER DISPLAY
        // ══════════════════════════════════════════════════════════════════════
        private void UpdateFilterDisplay()
        {
            // (placeholder — extend as needed)
        }

        // ══════════════════════════════════════════════════════════════════════
        //  SEARCH / CLEAR
        // ══════════════════════════════════════════════════════════════════════
        private async void OnSearchClicked(object sender, EventArgs e)
        {
            try
            {
                string? year  = null;
                string? month = null;

                if (!string.IsNullOrWhiteSpace(YearEntry.Text))
                {
                    if (int.TryParse(YearEntry.Text, out int y) && y >= 2000 && y <= 2100)
                        year = y.ToString();
                    else
                    {
                        await DisplayAlert("Σφάλμα", "Το έτος πρέπει να είναι μεταξύ 2000-2100", "OK");
                        return;
                    }
                }

                if (!string.IsNullOrWhiteSpace(MonthEntry.Text))
                {
                    if (int.TryParse(MonthEntry.Text, out int m) && m >= 1 && m <= 12)
                        month = m.ToString();
                    else
                    {
                        await DisplayAlert("Σφάλμα", "Ο μήνας πρέπει να είναι μεταξύ 1-12", "OK");
                        return;
                    }
                }

                _filterYear  = year;
                _filterMonth = month;
                await LoadReservationsAsync(year, month);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        private async void OnClearFilterClicked(object sender, EventArgs e)
        {
            _filterYear  = null;
            _filterMonth = null;
            YearEntry.Text  = string.Empty;
            MonthEntry.Text = string.Empty;
            await LoadReservationsAsync();
        }

        private async void OnRefreshing(object sender, EventArgs e)
        {
            if (!_isLoading)
                await LoadReservationsAsync(_filterYear, _filterMonth);
            else
                RefreshView.IsRefreshing = false;
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ✨ HIDE CANCELLED TOGGLE
        // ══════════════════════════════════════════════════════════════════════
        private void OnToggleHideCancelled(object sender, EventArgs e)
        {
            _hideCancelled = !_hideCancelled;

            // Update button appearance to reflect current state
            BtnHideCancelled.Text            = _hideCancelled ? "👁 Show Cancelled" : "🚫 Hide Cancelled";
            BtnHideCancelled.BackgroundColor = _hideCancelled
                ? Color.FromArgb("#E53935")   // red = active filter
                : Color.FromArgb("#9E9E9E");   // grey = inactive

            // No network call needed — just re-filter what we already have
            ApplyFiltersAndRefresh();
        }

        // ══════════════════════════════════════════════════════════════════════
        //  SELECTION → POPUP
        // ══════════════════════════════════════════════════════════════════════
        private void OnReservationSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is ReservationQueryResult item)
            {
                _selectedReservation = item;
                ShowReservationPopup(item);
                ReservationsCollectionView.SelectedItem = null;
            }
        }

        private void ShowReservationPopup(ReservationQueryResult item)
        {
            PopupHeaderFrame.Text = item.DisplayCustomerName;   // includes 🚫 prefix if cancelled
            PopupMonthYear.Text    = item.MonthYearStr;
            PopupDateRange.Text    = item.DateRangeWithDays;
            PopupPlatform.Text     = item.PlatformName;
            PopupGuests.Text       = item.PersonsInfo;
            PopupNetProfit.Text    = item.NetProfit.ToString("C");
            PopupComments.Text     = item.DetailInfo;
            PopupFee.Text          = item.Fee.ToString("C");

            // Tint the popup header red if this reservation is cancelled
            PopupHeaderFrame.BackgroundColor = item.Canceled
         ? Color.FromArgb("#C62828")   // σκούρο κόκκινο αν ακυρωμένη
         : (Color)Application.Current!.Resources["Primary"];

            IsPopupVisible = true;

            IsPopupVisible = true;
        }

        private void OnClosePopupClicked(object sender, EventArgs e)
        {
            IsPopupVisible       = false;
            _selectedReservation = null;
        }

        private void OnPopupBackgroundTapped(object sender, EventArgs e)
        {
            IsPopupVisible       = false;
            _selectedReservation = null;
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ✨ NEW — passes Mode="Add" so the form is not empty
        // ══════════════════════════════════════════════════════════════════════
        private async void OnNewRecPopupClicked(object sender, EventArgs e)
        {
            IsPopupVisible = false;

            var navParams = new ShellNavigationQueryParameters
            {
                { "Mode", "Add" }
            };
            await Shell.Current.GoToAsync("reservationdetail", navParams);
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ✨ EDIT — loads the full Reservation object and passes it
        // ══════════════════════════════════════════════════════════════════════
        private async void OnEditPopupClicked(object sender, EventArgs e)
        {
            if (_selectedReservation == null) return;
            IsPopupVisible = false;

            try
            {
                // Load the full Reservation entity (not just the query result)
                var reservation = await _sqliteService.GetReservationAsync(_selectedReservation.Reservation_ID);

                if (reservation == null)
                {
                    await DisplayAlert("Σφάλμα", "Δεν βρέθηκε η κράτηση.", "OK");
                    return;
                }

                // Pass both the object AND the mode — QueryProperty handles both
                var navParams = new ShellNavigationQueryParameters
                {
                    { "Reservation", reservation },
                    { "Mode",        "Edit" }
                };
                await Shell.Current.GoToAsync("reservationdetail", navParams);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Σφάλμα", ex.Message, "OK");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ✨ CANCEL — marks as cancelled (NOT delete) so history is kept
        // ══════════════════════════════════════════════════════════════════════
        private async void OnCancelReservationClicked(object sender, EventArgs e)
        {
            if (_selectedReservation == null) return;

            // Already cancelled? Allow un-cancel
            if (_selectedReservation.Canceled)
            {
                bool restore = await DisplayAlert(
                    "Επαναφορά",
                    $"Επαναφορά κράτησης για {_selectedReservation.CustomerName};",
                    "Ναι", "Όχι");

                if (restore)
                {
                    await _sqliteService.SetReservationCancelledAsync(_selectedReservation.Reservation_ID, false);
                    IsPopupVisible       = false;
                    _selectedReservation = null;
                    await LoadReservationsAsync(_filterYear, _filterMonth);
                }
                return;
            }

            bool confirm = await DisplayAlert(
                "⚠️ Ακύρωση Κράτησης",
                $"Ακύρωση κράτησης για:\n\n" +
                $"👤 {_selectedReservation.CustomerName}\n" +
                $"📅 {_selectedReservation.DateRangeWithDays}\n\n" +
                $"Η κράτηση θα επισημανθεί ως ακυρωμένη (δεν διαγράφεται).",
                "Ναι, Ακύρωση",
                "Όχι");

            if (confirm)
            {
                try
                {
                    await _sqliteService.SetReservationCancelledAsync(_selectedReservation.Reservation_ID, true);

                    IsPopupVisible       = false;
                    _selectedReservation = null;

                    await LoadReservationsAsync(_filterYear, _filterMonth);
                    await DisplayAlert("✅ Έγινε", "Η κράτηση ακυρώθηκε.", "OK");
                }
                catch (Exception ex)
                {
                    await DisplayAlert("❌ Σφάλμα", $"Αποτυχία ακύρωσης: {ex.Message}", "OK");
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  SWIPE DELETE (hard delete — keep as fallback)
        // ══════════════════════════════════════════════════════════════════════
        private async void OnDeleteReservation(object sender, EventArgs e)
        {
            try
            {
                if (sender is SwipeItem swipeItem &&
                    swipeItem.BindingContext is ReservationQueryResult item)
                {
                    bool confirm = await DisplayAlert(
                        "Επιβεβαίωση",
                        $"Οριστική διαγραφή κράτησης για {item.CustomerName};\n{item.DateRangeWithDays}",
                        "Διαγραφή", "Άκυρο");

                    if (confirm)
                    {
                        var res = new Reservation { Reser_ID = item.Reservation_ID };
                        await _sqliteService.DeleteReservationAsync(res);
                        await LoadReservationsAsync(_filterYear, _filterMonth);
                        await DisplayAlert("Επιτυχία", "Η κράτηση διαγράφηκε", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }
    }
}
