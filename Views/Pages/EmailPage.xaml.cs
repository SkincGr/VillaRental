using VillaRentalApp.Services;
using VillaRentalApp.Models;

namespace VillaRentalApp.Views.Pages
{
    public partial class EmailPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private List<Customer> _selectedCustomers = new();

        public EmailPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
        }

        private void OnEmailTypeClicked(object sender, EventArgs e)
        {
            if (sender == InformationalBtn)
            {
                EmailTypeLabel.Text = "✅ Ενημερωτικά Emails Selected";
                InformationalBtn.BackgroundColor = Color.FromArgb("#2196F3");
                PromotionalBtn.BackgroundColor = Colors.Gray;
            }
            else if (sender == PromotionalBtn)
            {
                EmailTypeLabel.Text = "✅ Προωθητικά Emails Selected";
                PromotionalBtn.BackgroundColor = Color.FromArgb("#4CAF50");
                InformationalBtn.BackgroundColor = Colors.Gray;
            }
        }

        private async void OnRecipientsChanged(object sender, EventArgs e)
        {
            try
            {
                var selectedIndex = RecipientsPicker.SelectedIndex;
                var allCustomers = await _sqliteService.GetCustomersAsync();
                var allReservations = await _sqliteService.GetReservationsAsync();

                switch (selectedIndex)
                {
                    case 0: // All Customers
                        _selectedCustomers = allCustomers;
                        break;

                    case 1: // Customers with Active Reservations
                        var activeReservations = allReservations
                            .Where(r => r.EndDate >= DateTime.Now && !r.Canceled)
                            .Select(r => r.Custom_ID)
                            .Distinct()
                            .ToList();
                        _selectedCustomers = allCustomers
                            .Where(c => activeReservations.Contains(c.Custom_ID))
                            .ToList();
                        break;

                    case 2: // Past Customers (Last Year)
                        var pastYear = DateTime.Now.AddYears(-1);
                        var pastCustomerIds = allReservations
                            .Where(r => r.EndDate >= pastYear && r.EndDate < DateTime.Now)
                            .Select(r => r.Custom_ID)
                            .Distinct()
                            .ToList();
                        _selectedCustomers = allCustomers
                            .Where(c => pastCustomerIds.Contains(c.Custom_ID))
                            .ToList();
                        break;

                    case 3: // Select Specific (would open selection page)
                        await DisplayAlert("Info", "Specific customer selection coming soon!", "OK");
                        _selectedCustomers = new List<Customer>();
                        break;

                    default:
                        _selectedCustomers = new List<Customer>();
                        break;
                }

                var validEmails = _selectedCustomers.Count(c => !string.IsNullOrWhiteSpace(c.Email));
                RecipientsCountLabel.Text = $"Recipients: {validEmails} customers with email";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load recipients: {ex.Message}", "OK");
            }
        }

        private void OnTemplateClicked(object sender, EventArgs e)
        {
            if (sender is Button button)
            {
                switch (button.Text)
                {
                    case "Welcome":
                        SubjectEntry.Text = "Welcome to Villa Rental!";
                        MessageEditor.Text = "Dear {CustomerName},\n\nThank you for choosing our villa! We look forward to hosting you.\n\nBest regards,\nVilla Rental Team";
                        break;

                    case "Reminder":
                        SubjectEntry.Text = "Upcoming Reservation Reminder";
                        MessageEditor.Text = "Dear {CustomerName},\n\nThis is a reminder about your upcoming reservation starting soon.\n\nWe're excited to welcome you!\n\nBest regards,\nVilla Rental Team";
                        break;

                    case "Thank You":
                        SubjectEntry.Text = "Thank You for Your Stay";
                        MessageEditor.Text = "Dear {CustomerName},\n\nThank you for staying with us! We hope you had a wonderful time.\n\nWe'd love to welcome you back soon!\n\nBest regards,\nVilla Rental Team";
                        break;

                    case "Special Offer":
                        SubjectEntry.Text = "🎉 Special Offer - Limited Time!";
                        MessageEditor.Text = "Dear {CustomerName},\n\nWe have a special offer just for you! Book now and save 15% on your next stay.\n\nDon't miss out on this limited-time offer!\n\nBest regards,\nVilla Rental Team";
                        break;
                }
            }
        }

        private async void OnSendEmailsClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SubjectEntry.Text) || string.IsNullOrWhiteSpace(MessageEditor.Text))
            {
                await DisplayAlert("Validation Error", "Please enter subject and message", "OK");
                return;
            }

            if (_selectedCustomers.Count == 0)
            {
                await DisplayAlert("Validation Error", "Please select recipients", "OK");
                return;
            }

            try
            {
                var customersWithEmail = _selectedCustomers
                    .Where(c => !string.IsNullOrWhiteSpace(c.Email))
                    .ToList();

                if (customersWithEmail.Count == 0)
                {
                    await DisplayAlert("No Recipients", "None of the selected customers have email addresses", "OK");
                    return;
                }

                var confirmed = await DisplayAlert(
                    "Confirm Send",
                    $"Send email to {customersWithEmail.Count} customers?",
                    "Send",
                    "Cancel"
                );

                if (!confirmed)
                    return;

                // For now, open default email client with first customer
                // In production, use an email service API for bulk sending
                var firstCustomer = customersWithEmail.First();
                var personalizedMessage = MessageEditor.Text.Replace("{CustomerName}", firstCustomer.Name);

                if (Email.Default.IsComposeSupported)
                {
                    var message = new EmailMessage
                    {
                        Subject = SubjectEntry.Text,
                        Body = personalizedMessage,
                        To = new List<string> { firstCustomer.Email ?? "" }
                    };

                    await Email.Default.ComposeAsync(message);

                    await DisplayAlert("Info",
                        $"Email client opened for first customer.\n\n" +
                        $"For bulk sending to {customersWithEmail.Count} customers, " +
                        $"consider using an email service API (SendGrid, Mailchimp, etc.)",
                        "OK");
                }
                else
                {
                    await DisplayAlert("Not Supported", "Email composition is not supported on this device", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to send email: {ex.Message}", "OK");
            }
        }
    }
}
