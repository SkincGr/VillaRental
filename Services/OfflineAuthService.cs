using System.Security.Cryptography;
using System.Text;

namespace VillaRentalApp.Services
{
    public class OfflineAuthService
    {
        private const string CRED_FILE = "offline_creds.dat";
        private readonly string _credPath;

        public OfflineAuthService()
        {
            _credPath = Path.Combine(FileSystem.AppDataDirectory, CRED_FILE);
        }

        public async Task SaveCredentialsAsync(string email, string password)
        {
            try
            {
                // Simple encryption (for demo - use SecureStorage in production)
                var encrypted = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{email}:{password}"));
                await File.WriteAllTextAsync(_credPath, encrypted);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving credentials: {ex.Message}");
            }
        }

        public async Task<(string email, string password)?> GetSavedCredentialsAsync()
        {
            try
            {
                if (!File.Exists(_credPath))
                    return null;

                var encrypted = await File.ReadAllTextAsync(_credPath);
                var decrypted = Encoding.UTF8.GetString(Convert.FromBase64String(encrypted));
                
                var parts = decrypted.Split(':');
                if (parts.Length == 2)
                {
                    return (parts[0], parts[1]);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading credentials: {ex.Message}");
            }

            return null;
        }

        public void ClearSavedCredentials()
        {
            try
            {
                if (File.Exists(_credPath))
                    File.Delete(_credPath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error clearing credentials: {ex.Message}");
            }
        }

        public bool IsOnline()
        {
            try
            {
                var current = Connectivity.NetworkAccess;
                return current == NetworkAccess.Internet;
            }
            catch
            {
                return false;
            }
        }
    }
}
