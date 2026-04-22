using VillaRentalApp.Models;
using VillaRentalApp.ViewModels;

namespace VillaRentalApp.Views.Pages
{
    public partial class CustomerEditPopup : ContentPage
    {
        private readonly CustomerEditViewModel _viewModel;
        private TaskCompletionSource<Customer?>? _taskCompletionSource;

        public CustomerEditPopup(CustomerEditViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;

            // Subscribe to events
            _viewModel.CustomerSaved += OnCustomerSaved;
            _viewModel.Cancelled += OnCancelled;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }

        /// <summary>
        /// Show the popup and wait for result
        /// </summary>
        public Task<Customer?> ShowAsync(Customer? customer = null)
        {
            _taskCompletionSource = new TaskCompletionSource<Customer?>();
            _viewModel.SetCustomer(customer);
            return _taskCompletionSource.Task;
        }

        private void OnCustomerSaved(object? sender, Customer customer)
        {
            _taskCompletionSource?.SetResult(customer);
            ClosePopup();
        }

        private void OnCancelled(object? sender, EventArgs e)
        {
            _taskCompletionSource?.SetResult(null);
            ClosePopup();
        }

        private async void ClosePopup()
        {
            // Unsubscribe from events
            _viewModel.CustomerSaved -= OnCustomerSaved;
            _viewModel.Cancelled -= OnCancelled;

            // Navigate back
            await Navigation.PopModalAsync();
        }

        // Handle back button
        protected override bool OnBackButtonPressed()
        {
            _viewModel.CancelCommand.Execute(null);
            return true; // Prevent default back action
        }
    }
}
