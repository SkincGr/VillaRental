using VillaRentalApp.ViewModels;

namespace VillaRentalApp.Views.Pages
{
    public partial class CustomerCreatePopup : ContentPage
    {
        public CustomerCreatePopup(CustomerCreateViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is CustomerCreateViewModel vm)
                await vm.InitializeAsync();
        }
    }
}
