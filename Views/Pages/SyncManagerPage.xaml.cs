using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class SyncManagerPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;

        public SyncManagerPage(SQLiteService sqliteService, AppwriteService appwriteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _appwriteService = appwriteService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await RefreshStatsAsync();
        }

        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            await RefreshStatsAsync();
        }

        private async void OnTestConnectionClicked(object sender, EventArgs e)
        {
            LoadingIndicator.IsRunning = true;
            
            try
            {
                // Try to get a simple list from Appwrite
                var result = await _appwriteService.GetCustomersAsync();
                
                await DisplayAlert(
                    "✅ Connection Successful!",
                    $"Appwrite is configured correctly!\n\n" +
                    $"Found {result.Count} customers in cloud.\n\n" +
                    $"Sync should work now.",
                    "OK"
                );
            }
            catch (Exception ex)
            {
                var errorMessage = ex.Message;
                var helpMessage = "";

                // Provide specific help based on error
                if (errorMessage.Contains("YOUR_") || errorMessage.Contains("endpoint") || errorMessage.Contains("Endpoint"))
                {
                    helpMessage = "\n\n❌ CREDENTIALS NOT SET!\n\n" +
                                "Open AppwriteService.cs and update:\n" +
                                "• ENDPOINT (line 23)\n" +
                                "• PROJECT_ID (line 24)\n" +
                                "• DATABASE_ID (line 25)\n\n" +
                                "See APPWRITE_SYNC_TROUBLESHOOTING.md for details.";
                }
                else if (errorMessage.Contains("Database") || errorMessage.Contains("database"))
                {
                    helpMessage = "\n\n❌ DATABASE NOT FOUND!\n\n" +
                                "1. Create database in Appwrite Console\n" +
                                "2. Copy Database ID\n" +
                                "3. Update DATABASE_ID in AppwriteService.cs";
                }
                else if (errorMessage.Contains("Collection") || errorMessage.Contains("collection"))
                {
                    helpMessage = "\n\n❌ COLLECTION NOT FOUND!\n\n" +
                                "Create 'customers' collection in Appwrite:\n" +
                                "1. Go to your database\n" +
                                "2. Create Collection\n" +
                                "3. Collection ID: customers\n" +
                                "4. Add attributes (see docs)";
                }
                else if (errorMessage.Contains("network") || errorMessage.Contains("timeout"))
                {
                    helpMessage = "\n\n❌ NETWORK ERROR!\n\n" +
                                "Check:\n" +
                                "1. Internet connection\n" +
                                "2. Firewall settings\n" +
                                "3. ENDPOINT is correct";
                }
                else if (errorMessage.Contains("Unauthorized") || errorMessage.Contains("permission"))
                {
                    helpMessage = "\n\n❌ PERMISSION ERROR!\n\n" +
                                "In Appwrite Console:\n" +
                                "1. Go to customers collection\n" +
                                "2. Settings → Permissions\n" +
                                "3. Role: Any\n" +
                                "4. Enable: Create, Read, Update, Delete";
                }

                await DisplayAlert(
                    "❌ Connection Failed",
                    $"Error: {errorMessage}{helpMessage}",
                    "OK"
                );
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private async Task RefreshStatsAsync()
        {
            LoadingIndicator.IsRunning = true;

            try
            {
                // Get SQLite counts
                var sqliteReservations = await _sqliteService.GetReservationsAsync();
                var sqliteCustomers = await _sqliteService.GetCustomersAsync();
                var sqlitePlatforms = await _sqliteService.GetPlatformsAsync();

                SQLiteCountLabel.Text = sqliteReservations.Count.ToString();
                SQLiteCustomersLabel.Text = sqliteCustomers.Count.ToString();
                SQLitePlatformsLabel.Text = sqlitePlatforms.Count.ToString();

                // Get Appwrite counts
                try
                {
                    var appwriteReservations = await _appwriteService.GetReservationsAsync();
                    var Customers = await _appwriteService.GetCustomersAsync();
                    var Platforms = await _appwriteService.GetPlatformsAsync();

                    AppwriteCountLabel.Text = appwriteReservations.Count.ToString();
                    // sos SQLiteCustomersLabel.Text = Customers.Count.ToString();
                    // sos SQLitePlatformsLabel.Text = Platforms.Count.ToString();

                    // Compare and show status
                    var reservationDiff = Math.Abs(sqliteReservations.Count - appwriteReservations.Count);
                    var customerDiff = Math.Abs(sqliteCustomers.Count - Customers.Count);
                    var platformDiff = Math.Abs(sqlitePlatforms.Count - Platforms.Count);

                    if (reservationDiff == 0 && customerDiff == 0 && platformDiff == 0)
                    {
                        // Perfect sync
                        StatusLabel.Text = "✅ Perfectly synced! All data matches.";
                        StatusFrame.BackgroundColor = Color.FromArgb("#E8F5E9");
                        StatusFrame.BorderColor = Color.FromArgb("#4CAF50");
                        StatusLabel.TextColor = Color.FromArgb("#2E7D32");
                    }
                    else
                    {
                        // Out of sync
                        var issues = new List<string>();
                        if (reservationDiff > 0)
                            issues.Add($"{reservationDiff} reservation(s)");
                        if (customerDiff > 0)
                            issues.Add($"{customerDiff} customer(s)");
                        if (platformDiff > 0)
                            issues.Add($"{platformDiff} platform(s)");

                        StatusLabel.Text = $"⚠️ Out of sync!\nDifference: {string.Join(", ", issues)}\n\nUse sync buttons below to fix.";
                        StatusFrame.BackgroundColor = Color.FromArgb("#FFF3E0");
                        StatusFrame.BorderColor = Color.FromArgb("#FFB74D");
                        StatusLabel.TextColor = Color.FromArgb("#E65100");
                    }
                }
                catch (Exception ex)
                {
                    AppwriteCountLabel.Text = "Error";
                    SQLiteCustomersLabel.Text = "Error";
                    SQLitePlatformsLabel.Text = "Error";

                    StatusLabel.Text = $"❌ Cannot connect to Appwrite\n\n{ex.Message}";
                    StatusFrame.BackgroundColor = Color.FromArgb("#FFEBEE");
                    StatusFrame.BorderColor = Color.FromArgb("#EF5350");
                    StatusLabel.TextColor = Color.FromArgb("#C62828");
                }
                
                // Load and display last sync time
                try
                {
                    var syncSettings = await _sqliteService.GetSyncSettingsAsync();
                    if (syncSettings.LastSyncTime > DateTime.MinValue)
                    {
                        var timeSince = DateTime.UtcNow - syncSettings.LastSyncTime;
                        string timeAgo;
                        if (timeSince.TotalMinutes < 1)
                            timeAgo = "just now";
                        else if (timeSince.TotalHours < 1)
                            timeAgo = $"{(int)timeSince.TotalMinutes} minutes ago";
                        else if (timeSince.TotalDays < 1)
                            timeAgo = $"{(int)timeSince.TotalHours} hours ago";
                        else
                            timeAgo = $"{(int)timeSince.TotalDays} days ago";
                        
                        LastSyncLabel.Text = $"Last sync: {timeAgo}\n{syncSettings.LastSyncStatus}\nTotal syncs: {syncSettings.TotalSyncCount}";
                    }
                    else
                    {
                        LastSyncLabel.Text = "Last sync: Never\nUse sync buttons to get started";
                    }
                }
                catch
                {
                    LastSyncLabel.Text = "Last sync: Unknown";
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load statistics: {ex.Message}", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private async void OnSyncFromAppwriteClicked(object sender, EventArgs e)
        {
            var confirm = await DisplayAlert(
                "Sync from Appwrite",
                "This will download ALL data from Appwrite and overwrite local SQLite data.\n\nContinue?",
                "Yes, Sync",
                "Cancel");

            if (!confirm) return;

            LoadingIndicator.IsRunning = true;

            try
            {
                await _sqliteService.SyncFromAppwriteAsync(_appwriteService);

                await DisplayAlert("Success", "Data synced from Appwrite to SQLite successfully!", "OK");
                await RefreshStatsAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Sync failed:\n\n{ex.Message}", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private async void OnIncrementalSyncClicked(object sender, EventArgs e)
        {
            LoadingIndicator.IsRunning = true;
            var syncedCount = 0;

            try
            {
                var syncSettings = await _sqliteService.GetSyncSettingsAsync();
                var lastSync = syncSettings.LastReservationSync;
                
                // Show what we're doing
                var timeSince = DateTime.UtcNow - lastSync;
                var message = lastSync > DateTime.MinValue 
                    ? $"Syncing changes from last {(int)timeSince.TotalHours} hours..."
                    : "First sync - downloading all data...";
                
                StatusLabel.Text = $"⚡ {message}";
                StatusFrame.BackgroundColor = Color.FromArgb("#FFF3E0");
                
                // 1. Sync Nationalities (usually small, rarely changes)
                var lastNatSync = await _sqliteService.GetLastSyncTimeAsync("Nationalities");
                var modifiedNationalities = await _appwriteService.GetModifiedNationalitiesAsync(lastNatSync);
                
                if (modifiedNationalities.Count > 0)
                {
                    foreach (var nat in modifiedNationalities)
                    {
                        await _sqliteService.SaveNationalityAsync(nat);
                    }
                    await _sqliteService.UpdateLastSyncTimeAsync("Nationalities", DateTime.UtcNow, modifiedNationalities.Count);
                    syncedCount += modifiedNationalities.Count;
                }
                
                // 2. Sync Platforms (small, rarely changes)
                var lastPlatSync = await _sqliteService.GetLastSyncTimeAsync("Platforms");
                var modifiedPlatforms = await _appwriteService.GetModifiedPlatformsAsync(lastPlatSync);
                
                if (modifiedPlatforms.Count > 0)
                {
                    foreach (var plat in modifiedPlatforms)
                    {
                        await _sqliteService.SavePlatformAsync(plat);
                    }
                    await _sqliteService.UpdateLastSyncTimeAsync("Platforms", DateTime.UtcNow, modifiedPlatforms.Count);
                    syncedCount += modifiedPlatforms.Count;
                }
                
                // 3. Sync Customers
                var lastCustSync = await _sqliteService.GetLastSyncTimeAsync("Customers");
                var modifiedCustomers = await _appwriteService.GetModifiedCustomersAsync(lastCustSync);
                
                if (modifiedCustomers.Count > 0)
                {
                    StatusLabel.Text = $"⚡ Syncing {modifiedCustomers.Count} customers...";
                    foreach (var cust in modifiedCustomers)
                    {
                        await _sqliteService.SaveCustomerAsync(cust);
                    }
                    await _sqliteService.UpdateLastSyncTimeAsync("Customers", DateTime.UtcNow, modifiedCustomers.Count);
                    syncedCount += modifiedCustomers.Count;
                }
                
                // 4. Sync Reservations (usually the most changes)
                var lastResSync = await _sqliteService.GetLastSyncTimeAsync("Reservations");
                var modifiedReservations = await _appwriteService.GetModifiedReservationsAsync(lastResSync);
                
                if (modifiedReservations.Count > 0)
                {
                    StatusLabel.Text = $"⚡ Syncing {modifiedReservations.Count} reservations...";
                    foreach (var res in modifiedReservations)
                    {
                        await _sqliteService.SaveReservationAsync(res);
                    }
                    await _sqliteService.UpdateLastSyncTimeAsync("Reservations", DateTime.UtcNow, modifiedReservations.Count);
                    syncedCount += modifiedReservations.Count;
                }
                
                // Success!
                if (syncedCount > 0)
                {
                    await DisplayAlert(
                        "✅ Incremental Sync Complete!", 
                        $"Synced {syncedCount} modified records.\n\n" +
                        $"• Nationalities: {modifiedNationalities.Count}\n" +
                        $"• Platforms: {modifiedPlatforms.Count}\n" +
                        $"• Customers: {modifiedCustomers.Count}\n" +
                        $"• Reservations: {modifiedReservations.Count}\n\n" +
                        $"Much faster than full sync! ⚡", 
                        "OK");
                }
                else
                {
                    await DisplayAlert(
                        "✅ Already Up to Date!", 
                        "No changes since last sync.\n\nEverything is synchronized! 🎉", 
                        "OK");
                }
                
                await RefreshStatsAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Incremental sync failed:\n\n{ex.Message}\n\nTry full sync instead.", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private async void OnSyncToAppwriteClicked(object sender, EventArgs e)
        {
            var confirm = await DisplayAlert(
                "⚠️ Sync to Appwrite",
                "This will upload ALL local data to Appwrite.\n\nThis can create duplicates if data already exists!\n\nAre you sure?",
                "Yes, Upload",
                "Cancel");

            if (!confirm) return;

            LoadingIndicator.IsRunning = true;
            var errors = new List<string>();

            try
            {
                // Get all local data
                var reservations = await _sqliteService.GetReservationsAsync();
                var customers = await _sqliteService.GetCustomersAsync();
                var platforms = await _sqliteService.GetPlatformsAsync();
                var nationalities = await _sqliteService.GetNationalitiesAsync();

                int uploaded = 0;
                int failed = 0;

                // Upload nationalities first
                foreach (var nationality in nationalities)
                {
                    try
                    {
                        await _appwriteService.SaveNationalityAsync(nationality);
                        uploaded++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        errors.Add($"Nationality '{nationality.Nationallity}': {ex.Message}");
                        System.Diagnostics.Debug.WriteLine($"❌ Nationality sync failed: {ex.Message}");
                    }
                }

                // Upload platforms
                foreach (var platform in platforms)
                {
                    try
                    {
                        await _appwriteService.SavePlatformAsync(platform);
                        uploaded++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        errors.Add($"Platform '{platform.Name}': {ex.Message}");
                        System.Diagnostics.Debug.WriteLine($"❌ Platform sync failed: {ex.Message}");
                    }
                }

                // Upload customers
                foreach (var customer in customers)
                {
                    try
                    {
                        await _appwriteService.SaveCustomerAsync(customer);
                        uploaded++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        errors.Add($"Customer '{customer.Name}': {ex.Message}");
                        System.Diagnostics.Debug.WriteLine($"❌ Customer sync failed: {ex.Message}");
                    }
                }

                // Upload reservations
                foreach (var reservation in reservations)
                {
                    try
                    {
                        await _appwriteService.SaveReservationAsync(reservation);
                        uploaded++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        errors.Add($"Reservation {reservation.Reser_ID}: {ex.Message}");
                        System.Diagnostics.Debug.WriteLine($"❌ Reservation sync failed: {ex.Message}");
                    }
                }

                // Show detailed results
                var message = $"✅ Uploaded: {uploaded}\n❌ Failed: {failed}";
                
                if (errors.Count > 0 && errors.Count <= 5)
                {
                    message += "\n\nErrors:\n" + string.Join("\n", errors.Take(5));
                }
                else if (errors.Count > 5)
                {
                    message += $"\n\nShowing first 5 of {errors.Count} errors:\n" + string.Join("\n", errors.Take(5));
                    message += "\n\nCheck AppwriteService.cs:\n- ENDPOINT\n- PROJECT_ID\n- DATABASE_ID";
                }

                await DisplayAlert(
                    uploaded > 0 ? "Sync Complete" : "Sync Failed", 
                    message, 
                    "OK"
                );
                
                await RefreshStatsAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Sync failed:\n\n{ex.Message}\n\nCheck:\n1. AppwriteService.cs credentials\n2. Internet connection\n3. Appwrite collections exist", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private async void OnClearSQLiteClicked(object sender, EventArgs e)
        {
            var confirm1 = await DisplayAlert(
                "⚠️ WARNING",
                "This will DELETE ALL local data!\n\nThis action CANNOT be undone!\n\nAre you absolutely sure?",
                "Yes, Delete All",
                "Cancel");

            if (!confirm1) return;

            var confirm2 = await DisplayAlert(
                "⚠️ FINAL WARNING",
                "Last chance to cancel!\n\nDelete ALL local data?",
                "Delete Everything",
                "Cancel");

            if (!confirm2) return;

            LoadingIndicator.IsRunning = true;

            try
            {
                // Delete all data
                var reservations = await _sqliteService.GetReservationsAsync();
                foreach (var r in reservations)
                    await _sqliteService.DeleteReservationAsync(r);

                var customers = await _sqliteService.GetCustomersAsync();
                foreach (var c in customers)
                    await _sqliteService.DeleteCustomerAsync(c);

                var platforms = await _sqliteService.GetPlatformsAsync();
                foreach (var p in platforms)
                    await _sqliteService.DeletePlatformAsync(p);

                var nationalities = await _sqliteService.GetNationalitiesAsync();
                foreach (var n in nationalities)
                    await _sqliteService.DeleteNationalityAsync(n);

                await DisplayAlert("Success", "All local data cleared!", "OK");
                await RefreshStatsAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to clear data:\n\n{ex.Message}", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }
    }
}
