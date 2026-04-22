using VillaRentalApp.ViewModels;

namespace VillaRentalApp.Views.Components
{
    public partial class TaxBracketSettingsView : ContentView
    {
        public TaxBracketSettingsView()
        {
            InitializeComponent();
        }

        protected override async void OnParentSet()
        {
            base.OnParentSet();

            if (Parent != null && BindingContext is TaxBracketViewModel viewModel)
            {
                await viewModel.LoadDataCommand.ExecuteAsync(null);
            }
        }
    }
}
