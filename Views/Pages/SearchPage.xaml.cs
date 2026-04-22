using VillaRentalApp.ViewModels;
using VillaRentalApp.Models;

namespace VillaRentalApp.Views.Pages
{
    public partial class SearchPage : ContentPage
    {
        private readonly SearchViewModel _viewModel;
        public event EventHandler<SearchResult>? SearchCompleted;

        public SearchPage(SearchViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = _viewModel;

            // Subscribe to ViewModel's search command
            _viewModel.SearchExecuted += OnViewModelSearchExecuted;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.InitializeAsync();
        }

        private void OnViewModelSearchExecuted(object? sender, SearchResult e)
        {
            // Bubble up the event
            SearchCompleted?.Invoke(this, e);
        }

        private void OnCancelClicked(object sender, EventArgs e)
        {
            // Close without search
            SearchCompleted?.Invoke(this, new SearchResult { FilterDescription = "" });
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel.SearchExecuted -= OnViewModelSearchExecuted;
        }
    }
}
