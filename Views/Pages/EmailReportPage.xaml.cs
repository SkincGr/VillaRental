using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using VillaRentalApp.Helpers;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    // Wrapper classes for selection
    public class SelectableCustomer
    {
        public Customer Customer { get; set; } = null!;
        public string Name => Customer.Name;
        public string Email => Customer.Email;
        public bool IsSelected { get; set; }
    }

    public class SelectableRecipientGroup
    {
        public RecipientGroup Group { get; set; } = null!;
        public string GroupName => Group.GroupName;
        public string EmailAddresses => Group.EmailAddresses;
        public bool IsSelected { get; set; }
    }

    public partial class EmailReportPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private List<ReservationQueryResult> _reservations = new();
        private ObservableCollection<SelectableCustomer> _selectableCustomers = new();
        private ObservableCollection<SelectableRecipientGroup> _selectableGroups = new();

        public EmailReportPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            
            // Set default date range (today to 1 month)
            FromDatePicker.Date = DateTime.Today;
            ToDatePicker.Date = DateTime.Today.AddMonths(1);
            
            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                // Load recipient groups
                await LoadRecipientGroupsAsync();
                
                // Load reservations for the date range
                await LoadReservationsAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
        }

        private async Task LoadRecipientGroupsAsync()
        {
            try
            {
                var groups = await _sqliteService.GetRecipientGroupsAsync();
                _selectableGroups.Clear();
                
                foreach (var group in groups)
                {
                    _selectableGroups.Add(new SelectableRecipientGroup { Group = group, IsSelected = false });
                }
                
                RecipientGroupsCollectionView.ItemsSource = _selectableGroups;
                UpdateTotalRecipients();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load recipient groups: {ex.Message}", "OK");
            }
        }

        private async Task LoadReservationsAsync()
        {
            try
            {
                var fromDate = FromDatePicker.Date;
                var toDate = ToDatePicker.Date;
                
                // Get current year for the query
                var currentYear = DateTime.Now.Year;
                var allReservations = await _sqliteService.ExecuteReservationsQueryAsync(currentYear.ToString(), null, null);
                
                _reservations = allReservations
                    .Where(r => r.StartDate >= fromDate && r.StartDate <= toDate)
                    .OrderBy(r => r.StartDate)
                    .ToList();
                
                ReservationsCountLabel.Text = $"{_reservations.Count} reservations found";
                
                // Load all customers from database for email sending
                await LoadAllCustomersAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load reservations: {ex.Message}", "OK");
            }
        }

        private async Task LoadAllCustomersAsync()
        {
            try
            {
                // Get all customers from database
                var allCustomers = await _sqliteService.GetCustomersAsync();
                
                // Filter to only customers who have reservations in the selected date range
                var customerNamesInReservations = _reservations
                    .Select(r => r.CustomerName)
                    .Distinct()
                    .ToList();
                
                _selectableCustomers.Clear();
                
                foreach (var customer in allCustomers)
                {
                    // Include customer if their name matches a reservation
                    if (customerNamesInReservations.Contains(customer.Name) && 
                        !string.IsNullOrWhiteSpace(customer.Email))
                    {
                        _selectableCustomers.Add(new SelectableCustomer 
                        { 
                            Customer = customer, 
                            IsSelected = false 
                        });
                    }
                }
                
              
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load customers: {ex.Message}", "OK");
            }
        }

        private void OnDateRangeChanged(object sender, DateChangedEventArgs e)
        {
            _ = LoadReservationsAsync();
        }

        private void OnSelectAllFields(object sender, EventArgs e)
        {
            CheckDates.IsChecked = true;
            CheckCustomer.IsChecked = true;
            CheckPhone.IsChecked = true;
            CheckEmail.IsChecked = true;
            CheckPlatform.IsChecked = true;
            CheckPrice.IsChecked = true;
            CheckGuests.IsChecked = true;
            CheckNights.IsChecked = true;
        }

        private void OnSendToCustomersChanged(object sender, CheckedChangedEventArgs e)
        {
            
            UpdateTotalRecipients();
        }

        private void OnCustomerSelectionChanged(object sender, CheckedChangedEventArgs e)
        {
            UpdateTotalRecipients();
        }

        private void OnRecipientGroupSelectionChanged(object sender, CheckedChangedEventArgs e)
        {
            UpdateTotalRecipients();
        }

        private void UpdateTotalRecipients()
        {
            int count = 0;
            
            // Count selected customers
            
            
            // Count emails in selected groups
            foreach (var group in _selectableGroups.Where(g => g.IsSelected))
            {
                count += group.Group.Emails.Count;
            }
            
            TotalRecipientsLabel.Text = $"Total: {count} recipients";
        }

        private void OnAddRecipientGroup(object sender, EventArgs e)
        {
            PopupGroupName.Text = "";
            PopupEmails.Text = "";
            RecipientGroupPopup.IsVisible = true;
        }

        private void OnCloseRecipientGroupPopup(object sender, EventArgs e)
        {
            RecipientGroupPopup.IsVisible = false;
        }

        private async void OnSaveRecipientGroup(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PopupGroupName.Text))
                {
                    await DisplayAlert("⚠️ Validation", "Please enter a group name", "OK");
                    return;
                }

                if (string.IsNullOrWhiteSpace(PopupEmails.Text))
                {
                    await DisplayAlert("⚠️ Validation", "Please enter at least one email address", "OK");
                    return;
                }

                // Parse emails (support both comma and newline separation)
                var emailText = PopupEmails.Text.Replace('\n', ',');
                var emails = emailText.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(e => e.Trim())
                    .Where(e => !string.IsNullOrWhiteSpace(e) && e.Contains('@'))
                    .Distinct()
                    .ToList();

                if (emails.Count == 0)
                {
                    await DisplayAlert("⚠️ Validation", "Please enter valid email addresses", "OK");
                    return;
                }

                var group = new RecipientGroup
                {
                    GroupName = PopupGroupName.Text.Trim(),
                    Emails = emails
                };

                await _sqliteService.SaveRecipientGroupAsync(group);
                
                RecipientGroupPopup.IsVisible = false;
                await LoadRecipientGroupsAsync();
                
                await DisplayAlert("✅ Success", $"Recipient group '{group.GroupName}' created with {emails.Count} email(s)", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to save group: {ex.Message}", "OK");
            }
        }

        private async void OnDeleteRecipientGroup(object sender, EventArgs e)
        {
            try
            {
                var button = sender as Button;
                var selectableGroup = button?.BindingContext as SelectableRecipientGroup;
                
                if (selectableGroup != null)
                {
                    bool confirm = await DisplayAlert(
                        "⚠️ Confirm Delete",
                        $"Delete recipient group '{selectableGroup.GroupName}'?",
                        "Delete",
                        "Cancel");

                    if (confirm)
                    {
                        await _sqliteService.DeleteRecipientGroupAsync(selectableGroup.Group);
                        await LoadRecipientGroupsAsync();
                        await DisplayAlert("✅ Deleted", "Recipient group deleted", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to delete: {ex.Message}", "OK");
            }
        }

        private void OnGeneratePreview(object sender, EventArgs e)
        {
            var emailHtml = GenerateEmailHtml();
            PreviewLabel.Text = emailHtml;
        }

        private string GenerateEmailHtml()
        {
            var sb = new StringBuilder();
            
            sb.AppendLine("Subject: Upcoming Villa Reservations");
            sb.AppendLine();
            sb.AppendLine("=====================================");
            sb.AppendLine($"RESERVATIONS FROM {FromDatePicker.Date:dd MMM yyyy} TO {ToDatePicker.Date:dd MMM yyyy}");
            sb.AppendLine($"Total: {_reservations.Count} reservations");
            sb.AppendLine("=====================================");
            sb.AppendLine();

            foreach (var reservation in _reservations)
            {
                sb.AppendLine("─────────────────────────────────────");
                
                if (CheckDates.IsChecked)
                {
                    // sb.AppendLine($"📅 Dates: {reservation.DateRangeWithDays}");

                    sb.AppendLine($"📅 Ημερομηνίες: {reservation.StartDate.ToString("ddd dd/MM/yyyy", new CultureInfo("el-GR"))} - {reservation.EndDate.ToString("ddd dd/MM/yyyy", new CultureInfo("el-GR"))} ({reservation.Days} ημέρες)");



                }
                
                if (CheckCustomer.IsChecked)
                {
                    sb.AppendLine($"👤 Customer: {reservation.CustomerName}");
                }
                
                // Phone and Email from Customer database (if available)
                if (CheckPhone.IsChecked)
                {
                    var customer = _selectableCustomers.FirstOrDefault(c => c.Name == reservation.CustomerName);
                    if (customer != null && !string.IsNullOrWhiteSpace(customer.Customer.Phone))
                    {
                        sb.AppendLine($"📞 Phone: {customer.Customer.Phone}");
                    }
                }
                
                if (CheckEmail.IsChecked)
                {
                    var customer = _selectableCustomers.FirstOrDefault(c => c.Name == reservation.CustomerName);
                    if (customer != null && !string.IsNullOrWhiteSpace(customer.Customer.Email))
                    {
                        sb.AppendLine($"📧 Email: {customer.Customer.Email}");
                    }
                }
                
                if (CheckPlatform.IsChecked)
                {
                    sb.AppendLine($"🏢 Platform: {reservation.PlatformName}");
                }
                
                if (CheckPrice.IsChecked)
                {
                    sb.AppendLine($"💰 Price: €{reservation.Fee:F2}");
                }
                
                if (CheckGuests.IsChecked)
                {
                    var adults = reservation.NumOfVisitors - reservation.Kids;
                    sb.AppendLine($"👥 Guests: {adults} adults, {reservation.Kids} kids");
                }
                
                if (CheckNights.IsChecked)
                {
                    sb.AppendLine($"🌙 Nights: {reservation.Days}");
                }
                
                sb.AppendLine();
            }
            
            sb.AppendLine("=====================================");
            sb.AppendLine($"Generated on {DateTime.Now:dd MMM yyyy HH:mm}");
            
            return sb.ToString();
        }

        private List<string> CollectAllRecipients()
        {
            var allEmails = new List<string>();
            
            // Add selected customers
           
            
            // Add selected recipient groups
            var groupEmails = _selectableGroups
                .Where(g => g.IsSelected)
                .SelectMany(g => g.Group.Emails)
                .ToList();
            
            allEmails.AddRange(groupEmails);
            
            // Remove duplicates and return
            return allEmails.Distinct().ToList();
        }

        private async void OnSendEmailClicked(object sender, EventArgs e)
        {
            try
            {
                // Validate
                if (_reservations.Count == 0)
                {
                    await DisplayAlert("⚠️ No Data", "No reservations found for the selected date range", "OK");
                    return;
                }

                var recipients = CollectAllRecipients();
                
                if (recipients.Count == 0)
                {
                    await DisplayAlert("⚠️ No Recipients", "Please select at least one recipient", "OK");
                    return;
                }

                // Generate email content
                var emailBody = GenerateEmailHtml();
                var subject = $"Villa Reservations {FromDatePicker.Date:dd MMM} - {ToDatePicker.Date:dd MMM yyyy}";

                // Confirm send
                bool confirm = await DisplayAlert(
                    "📧 Send Email",
                    $"Send report to {recipients.Count} recipient(s)?\n\nRecipients:\n{string.Join("\n", recipients.Take(5))}" +
                    (recipients.Count > 5 ? $"\n... and {recipients.Count - 5} more" : ""),
                    "Send",
                    "Cancel");

                if (!confirm) return;

                // Option 1: Use mailto (opens default email client)
                var mailto = $"mailto:{string.Join(",", recipients)}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(emailBody)}";
                
                var canOpen = await Launcher.CanOpenAsync(mailto);
                if (canOpen)
                {
                    await Launcher.OpenAsync(mailto);
                    await DisplayAlert("✅ Email Opened", "Email client opened with the report. Review and send!", "OK");
                }
                else
                {
                    // Fallback: Copy to clipboard
                    var fullEmail = $"To: {string.Join(", ", recipients)}\nSubject: {subject}\n\n{emailBody}";
                    await Clipboard.SetTextAsync(fullEmail);
                    await DisplayAlert("📋 Copied", "Email content copied to clipboard. Paste into your email client!", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to send: {ex.Message}", "OK");
            }
        }
    }
}
