using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using VillaRentalApp.Services;

namespace VillaRentalApp.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly AppwriteService _appwriteService;
        private readonly ISecureStorageService _secureStorage;
        private string _email = string.Empty;
        private string _password = string.Empty;
        private string _name = string.Empty;
        private string _errorMessage = string.Empty;
        private bool _isSignupMode = false;
        private bool _isOfflineMode = false;

        public LoginViewModel(AppwriteService appwriteService, ISecureStorageService secureStorage)
        {
            _appwriteService = appwriteService;
            _secureStorage = secureStorage;
            Title = "Σύνδεση";
            LoginCommand = new Command(async () => await LoginAsync(), () => !IsBusy);
            SignupCommand = new Command(async () => await SignupAsync(), () => !IsBusy);
            ToggleModeCommand = new Command(ToggleMode);
            OfflineLoginCommand = new Command(async () => await OfflineLoginAsync(), () => !IsBusy);
            
            // Check if saved credentials exist
            CheckSavedCredentialsAsync();
        }

        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public bool IsSignupMode
        {
            get => _isSignupMode;
            set
            {
                SetProperty(ref _isSignupMode, value);
                OnPropertyChanged(nameof(IsLoginMode));
                OnPropertyChanged(nameof(FormTitle));
                OnPropertyChanged(nameof(ToggleText));
                OnPropertyChanged(nameof(ToggleLinkText));
            }
        }

        public bool IsOfflineMode
        {
            get => _isOfflineMode;
            set => SetProperty(ref _isOfflineMode, value);
        }

        public bool IsLoginMode => !_isSignupMode;
        public string FormTitle => _isSignupMode ? "Εγγραφή" : "Σύνδεση";
        public string ToggleText => _isSignupMode ? "Έχεις ήδη λογαριασμό;" : "Δεν έχεις λογαριασμό;";
        public string ToggleLinkText => _isSignupMode ? "Σύνδεση" : "Εγγραφή";

        public ICommand LoginCommand { get; }
        public ICommand SignupCommand { get; }
        public ICommand ToggleModeCommand { get; }
        public ICommand OfflineLoginCommand { get; }

        private async void CheckSavedCredentialsAsync()
        {
            IsOfflineMode = await _secureStorage.HasSavedCredentialsAsync();
        }

        private void ToggleMode()
        {
            IsSignupMode = !IsSignupMode;
            ErrorMessage = string.Empty;
        }

        private async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Παρακαλώ συμπληρώστε email και κωδικό";
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                // Try online login first
                await _appwriteService.LoginAsync(Email, Password);

                // Save credentials for offline use
                await _secureStorage.SaveCredentialsAsync(Email, Password);
                IsOfflineMode = true;

                // Try to sync data (optional - won't crash if collections are empty)
                try
                {
                    var sqliteService = new SQLiteService();
                    await sqliteService.SyncFromAppwriteAsync(_appwriteService);
                }
                catch (Exception syncEx)
                {
                    // Sync failed but login succeeded - that's OK
                    System.Diagnostics.Debug.WriteLine($"Sync warning: {syncEx.Message}");
                }

                // Navigate to main app
                await NavigateToMainApp();
            }
            catch (System.Net.Http.HttpRequestException)
            {
                // No internet connection - try offline login
                ErrorMessage = "❌ No internet connection.\n✅ Use 'Offline Login' button if you have saved credentials.";
                IsOfflineMode = await _secureStorage.HasSavedCredentialsAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Σφάλμα σύνδεσης: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task OfflineLoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Παρακαλώ συμπληρώστε email και κωδικό";
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                // Get saved credentials
                var (savedEmail, savedPassword) = await _secureStorage.GetCredentialsAsync();

                if (savedEmail == null || savedPassword == null)
                {
                    ErrorMessage = "❌ No saved credentials found.\nPlease login online first.";
                    return;
                }

                // Verify entered credentials match saved ones
                if (Email == savedEmail && Password == savedPassword)
                {
                    System.Diagnostics.Debug.WriteLine("✅ Offline login successful!");
                    ErrorMessage = "✅ Offline login successful! Using local data only.";
                    
                    // Wait a moment to show success message
                    await Task.Delay(1000);
                    
                    // Navigate to main app with offline mode
                    await NavigateToMainApp();
                }
                else
                {
                    ErrorMessage = "❌ Invalid credentials.\nCredentials don't match saved login.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Σφάλμα offline login: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task SignupAsync()
        {
            if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Παρακαλώ συμπληρώστε όλα τα πεδία";
                return;
            }

            if (Password.Length < 8)
            {
                ErrorMessage = "Ο κωδικός πρέπει να έχει τουλάχιστον 8 χαρακτήρες";
                return;
            }

            IsBusy = true;
            ErrorMessage = string.Empty;

            try
            {
                await _appwriteService.SignupAsync(Email, Password, Name);
                await _appwriteService.LoginAsync(Email, Password);

                // Save credentials for offline use
                await _secureStorage.SaveCredentialsAsync(Email, Password);
                IsOfflineMode = true;

                // Try to sync data (optional)
                try
                {
                    var sqliteService = new SQLiteService();
                    await sqliteService.SyncFromAppwriteAsync(_appwriteService);
                }
                catch (Exception syncEx)
                {
                    // Sync failed but signup succeeded - that's OK
                    System.Diagnostics.Debug.WriteLine($"Sync warning: {syncEx.Message}");
                }

                await NavigateToMainApp();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Σφάλμα εγγραφής: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task NavigateToMainApp()
        {
            // Set MainPage to AppShell after successful login
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (Application.Current != null)
                {
                    Application.Current.MainPage = new AppShell();
                }
            });
        }
    }
}
