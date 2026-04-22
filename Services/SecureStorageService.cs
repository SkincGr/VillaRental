using System.Security.Cryptography;
using System.Text;

namespace VillaRentalApp.Services
{
    public interface ISecureStorageService
    {
        Task SaveCredentialsAsync(string username, string password);
        Task<(string? username, string? password)> GetCredentialsAsync();
        Task ClearCredentialsAsync();
        Task<bool> HasSavedCredentialsAsync();
        Task SaveSenderEmailAsync(string email);
        Task<string?> GetSenderEmailAsync();
    }

    public class SecureStorageService : ISecureStorageService
    {
        private const string USERNAME_KEY = "app_username";
        private const string PASSWORD_KEY = "app_password_encrypted";
        private const string ENCRYPTION_KEY = "app_encryption_key";
        
        private bool _initialized = false;
        private readonly SemaphoreSlim _initLock = new SemaphoreSlim(1, 1);

        public SecureStorageService()
        {
            // DON'T initialize here - causes UI thread blocking!
            // Will initialize lazily when needed
        }

        private async Task EnsureInitializedAsync()
        {
            if (_initialized) return;
            
            await _initLock.WaitAsync();
            try
            {
                if (_initialized) return;
                
                var existingKey = await SecureStorage.GetAsync(ENCRYPTION_KEY);
                if (string.IsNullOrEmpty(existingKey))
                {
                    // Generate a random encryption key
                    var key = GenerateRandomKey();
                    await SecureStorage.SetAsync(ENCRYPTION_KEY, key);
                }
                
                _initialized = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Encryption key init error: {ex.Message}");
            }
            finally
            {
                _initLock.Release();
            }
        }

        public async Task SaveCredentialsAsync(string username, string password)
        {
            await EnsureInitializedAsync();
            
            try
            {
                // Save username (not encrypted)
                await SecureStorage.SetAsync(USERNAME_KEY, username);

                // Encrypt and save password
                var encryptedPassword = await EncryptPasswordAsync(password);
                await SecureStorage.SetAsync(PASSWORD_KEY, encryptedPassword);

                System.Diagnostics.Debug.WriteLine($"✅ Credentials saved for offline use: {username}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error saving credentials: {ex.Message}");
                throw;
            }
        }

        public async Task<(string? username, string? password)> GetCredentialsAsync()
        {
            await EnsureInitializedAsync();
            
            try
            {
                var username = await SecureStorage.GetAsync(USERNAME_KEY);
                var encryptedPassword = await SecureStorage.GetAsync(PASSWORD_KEY);

                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(encryptedPassword))
                {
                    return (null, null);
                }

                var password = await DecryptPasswordAsync(encryptedPassword);
                return (username, password);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error getting credentials: {ex.Message}");
                return (null, null);
            }
        }

        public async Task ClearCredentialsAsync()
        {
            try
            {
                SecureStorage.Remove(USERNAME_KEY);
                SecureStorage.Remove(PASSWORD_KEY);
                System.Diagnostics.Debug.WriteLine("✅ Credentials cleared");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error clearing credentials: {ex.Message}");
            }
            await Task.CompletedTask;
        }

        public async Task<bool> HasSavedCredentialsAsync()
        {
            await EnsureInitializedAsync();
            
            try
            {
                var username = await SecureStorage.GetAsync(USERNAME_KEY);
                return !string.IsNullOrEmpty(username);
            }
            catch
            {
                return false;
            }
        }

        private const string SENDER_EMAIL_KEY = "sender_email";

        public async Task SaveSenderEmailAsync(string email)
        {
            try
            {
                await SecureStorage.SetAsync(SENDER_EMAIL_KEY, email);
                System.Diagnostics.Debug.WriteLine($"✅ Sender email saved: {email}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error saving sender email: {ex.Message}");
                throw;
            }
        }

        public async Task<string?> GetSenderEmailAsync()
        {
            try
            {
                var email = await SecureStorage.GetAsync(SENDER_EMAIL_KEY);
                return email;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error getting sender email: {ex.Message}");
                return null;
            }
        }

        private async Task<string> EncryptPasswordAsync(string password)
        {
            await EnsureInitializedAsync();
            
            try
            {
                var key = await SecureStorage.GetAsync(ENCRYPTION_KEY);
                if (string.IsNullOrEmpty(key))
                {
                    throw new InvalidOperationException("Encryption key not found");
                }

                // Simple XOR encryption (for demo - use AES in production)
                var passwordBytes = Encoding.UTF8.GetBytes(password);
                var keyBytes = Encoding.UTF8.GetBytes(key);
                var encrypted = new byte[passwordBytes.Length];

                for (int i = 0; i < passwordBytes.Length; i++)
                {
                    encrypted[i] = (byte)(passwordBytes[i] ^ keyBytes[i % keyBytes.Length]);
                }

                return Convert.ToBase64String(encrypted);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Encryption error: {ex.Message}");
                throw;
            }
        }

        private async Task<string> DecryptPasswordAsync(string encryptedPassword)
        {
            await EnsureInitializedAsync();
            
            try
            {
                var key = await SecureStorage.GetAsync(ENCRYPTION_KEY);
                if (string.IsNullOrEmpty(key))
                {
                    throw new InvalidOperationException("Encryption key not found");
                }

                var encryptedBytes = Convert.FromBase64String(encryptedPassword);
                var keyBytes = Encoding.UTF8.GetBytes(key);
                var decrypted = new byte[encryptedBytes.Length];

                for (int i = 0; i < encryptedBytes.Length; i++)
                {
                    decrypted[i] = (byte)(encryptedBytes[i] ^ keyBytes[i % keyBytes.Length]);
                }

                return Encoding.UTF8.GetString(decrypted);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Decryption error: {ex.Message}");
                throw;
            }
        }

        private string GenerateRandomKey()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            return Convert.ToBase64String(bytes);
        }
    }
}
