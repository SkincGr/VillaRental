using VillaRentalApp.Models;
using VillaRentalApp.ViewModels;

namespace VillaRentalApp.Views.Pages
{
    [QueryProperty(nameof(Mode), "Mode")]
    [QueryProperty(nameof(Reservation), "Reservation")]
    public partial class ReservationDetailPage : ContentPage
    {
        private ReservationDetailViewModel? _viewModel;

        public string? Mode { get; set; }
        public Reservation? Reservation { get; set; }

        public ReservationDetailPage(ReservationDetailViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (_viewModel != null)
            {
                if (!string.IsNullOrEmpty(Mode))
                    _viewModel.Mode = Mode;

                if (Reservation != null)
                    _viewModel.Reservation = Reservation;

                await _viewModel.InitializeAsync();
            }
        }

        private void OnCustomerSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.FilterCustomers(e.NewTextValue);
            }
        }

        private void OnCustomerSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is Customer customer && _viewModel != null)
            {
                _viewModel.SelectCustomer(customer);
            }
        }

        private void OnCustomerTapped(object sender, EventArgs e)
        {
            if (sender is Frame frame && frame.BindingContext is Customer customer && _viewModel != null)
            {
                _viewModel.SelectCustomer(customer);
            }
        }
    }
}
