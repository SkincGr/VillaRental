using System.Collections.ObjectModel;
using VillaRentalApp.Models;
using VillaRentalApp.Services;
using Platform = VillaRentalApp.Models.Platform;

namespace VillaRentalApp.Views.Pages
{
    public partial class DataPlatformPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private ObservableCollection<Platform> _platforms = new();
        private bool _isLoading = false;
        private Platform? _selectedPlatform;

        // ✅ BindableProperty for popup (Android-friendly!)
        public static readonly BindableProperty IsPopupVisibleProperty = 
            BindableProperty.Create(nameof(IsPopupVisible), typeof(bool), typeof(DataPlatformPage), false);

        public bool IsPopupVisible
        {
            get => (bool)GetValue(IsPopupVisibleProperty);
            set => SetValue(IsPopupVisibleProperty, value);
        }

        // ✅ BindableProperty for empty state
        public static readonly BindableProperty IsEmptyProperty = 
            BindableProperty.Create(nameof(IsEmpty), typeof(bool), typeof(DataPlatformPage), false);

        public bool IsEmpty
        {
            get => (bool)GetValue(IsEmptyProperty);
            set => SetValue(IsEmptyProperty, value);
        }

        public DataPlatformPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            BindingContext = this;
            
            _ = LoadPlatformsAsync();
        }

        private async Task LoadPlatformsAsync()
        {
            if (_isLoading) return;

            try
            {
                _isLoading = true;

                var results = await _sqliteService.ExecutePlatformsQueryAsync();
                _platforms = new ObservableCollection<Platform>(results);

                PlatformCollectionView.ItemsSource = _platforms;
                TotalItemsLabel.Text = $"Platforms: {_platforms.Count} items";
                
                IsEmpty = _platforms.Count == 0;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load platforms: {ex.Message}", "OK");
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void OnEditClicked(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var platform = button?.BindingContext as Platform;
                
                if (platform != null)
                {
                    _selectedPlatform = platform;
                    ShowEditPopup(platform);
                }
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", ex.Message, "OK");
            }
        }

        private void ShowEditPopup(Platform platform)
        {
            PopupTitle.Text = "Edit Platform";
            PopupName.Text = platform.Name;
            PopupCommission.Text = platform.Commission.ToString();
            PopupTaxAble.Text = platform.TaxAble.ToString();
            PopupPaymentWay.Text = platform.PaymentWay.ToString();
            
            IsPopupVisible = true;
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var platform = button?.BindingContext as Platform;
                
                if (platform != null)
                {
                    bool confirm = await DisplayAlert(
                        "⚠️ Confirm Delete",
                        $"Are you sure you want to delete:\n\n🏢 {platform.Name}\n💰 Commission: {platform.Commission:F2}%?\n\nThis action CANNOT be undone!",
                        "Yes, Delete",
                        "Cancel");

                    if (confirm)
                    {
                        await _sqliteService.DeletePlatformAsync(platform);
                        await LoadPlatformsAsync();
                        await DisplayAlert("✅ Success", "Platform deleted!", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", ex.Message, "OK");
            }
        }

        private async void OnSavePopupClicked(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PopupName.Text))
                {
                    await DisplayAlert("⚠️ Validation", "Platform name is required", "OK");
                    return;
                }

                // Parse commission
                if (!decimal.TryParse(PopupCommission.Text, out decimal commission))
                {
                    await DisplayAlert("⚠️ Validation", "Invalid commission value", "OK");
                    return;
                }

                // Parse taxable
                bool taxAble = false;
                if (!string.IsNullOrWhiteSpace(PopupTaxAble.Text))
                {
                    var taxAbleStr = PopupTaxAble.Text.Trim().ToLower();
                    taxAble = taxAbleStr == "true" || taxAbleStr == "yes" || taxAbleStr == "1";
                }

                var platform = new Platform
                {
                    Platform_ID = _selectedPlatform?.Platform_ID ?? Guid.NewGuid().ToString(),
                    Name = PopupName.Text.Trim(),
                    Commission = commission,
                    TaxAble = taxAble,
                    PaymentWay =   VillaRentalApp.Tools.LibraryPage.stringToInt(PopupPaymentWay.Text,-1) 
                };

                await _sqliteService.SavePlatformAsync(platform);
                IsPopupVisible = false;
                _selectedPlatform = null;
                await LoadPlatformsAsync();
                await DisplayAlert("✅ Success", "Platform saved!", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", ex.Message, "OK");
            }
        }

        private void OnCancelPopupClicked(object sender, EventArgs e)
        {
            IsPopupVisible = false;
            _selectedPlatform = null;
        }

        private void OnPopupBackgroundTapped(object sender, EventArgs e)
        {
            IsPopupVisible = false;
            _selectedPlatform = null;
        }

        private void OnClosePopupClicked(object sender, EventArgs e)
        {
            IsPopupVisible = false;
            _selectedPlatform = null;
        }

        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            await LoadPlatformsAsync();
        }
    }
}
