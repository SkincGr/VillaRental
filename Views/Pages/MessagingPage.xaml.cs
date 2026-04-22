using System.Collections.ObjectModel;
using System.Web;
using VillaRentalApp.Models;
using VillaRentalApp.Services;
using VillaRentalApp.Helpers;

namespace VillaRentalApp.Views.Pages
{
    public partial class MessagingPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private List<Customer> _customers = new();
        private List<ReservationQueryResult> _reservations = new();
        private Customer? _selectedCustomer;
        private ReservationQueryResult? _selectedReservation;
        private string _selectedApp = ""; // "WhatsApp" or "Viber"
        private string _selectedType = ""; // Customer or Group
        public MessagingPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            
            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                // Load customers
                _customers = await _sqliteService.GetCustomersAsync();
                CustomerPicker.ItemsSource = _customers;
                CustomerPicker.ItemDisplayBinding = new Binding("Name");

                // Load reservations - get current year
                var currentYear = DateTime.Now.Year;
                var allReservations = await _sqliteService.ExecuteReservationsQueryAsync(currentYear.ToString(), null, null);
                _reservations = allReservations.OrderByDescending(r => r.StartDate).ToList();
                ReservationPicker.ItemsSource = _reservations;
                ReservationPicker.ItemDisplayBinding = new Binding("DateRangeWithDays");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
        }

        private void OnWhatsAppSelected(object sender, EventArgs e)
        {
            _selectedApp = "WhatsApp";
            WhatsAppButton.BackgroundColor = Color.FromArgb("#25D366"); // Bright green
            ViberButton.BackgroundColor = Color.FromArgb("#B0A0E2"); // Muted purple
            SelectedAppLabel.Text = "✅ WhatsApp Selected";
            SelectedAppLabel.TextColor = Color.FromArgb("#25D366");
            
            UpdateGroupLabelForApp();
            MainContent.IsVisible = true;
        }

        private void OnViberSelected(object sender, EventArgs e)
        {
            _selectedApp = "Viber";
            ViberButton.BackgroundColor = Color.FromArgb("#7360F2"); // Bright purple
            WhatsAppButton.BackgroundColor = Color.FromArgb("#90D8A0"); // Muted green
            SelectedAppLabel.Text = "✅ Viber Selected";
            SelectedAppLabel.TextColor = Color.FromArgb("#7360F2");
            
            UpdateGroupLabelForApp();
            MainContent.IsVisible = true;
        }

        private void UpdateGroupLabelForApp()
        {
            if (_selectedApp == "WhatsApp")
            {
                GroupLinkLabel.Text = "Enter WhatsApp Group Invite Link:";
                GroupTipLabel.Text = "💡 WhatsApp → Group Info → Invite via Link";
            }
            else if (_selectedApp == "Viber")
            {
                GroupLinkLabel.Text = "Enter Viber Community/Group Link:";
                GroupTipLabel.Text = "💡 Viber → Community Info → Share → Copy Link";
            }
        }

        private void OnGroupSelected(object sender, EventArgs e)
        {
            CustomerSection.IsVisible = true;
            GroupSection.IsVisible = false;
            _selectedType = "Group";  
        }
        private void onPersonSelected(object sender, EventArgs e)
        {
            CustomerSection.IsVisible = false;
            GroupSection.IsVisible = true;
            _selectedType = "Customer";  
        }


         




         
        private void OnCustomerSelected(object sender, EventArgs e)
        {
            _selectedCustomer = CustomerPicker.SelectedItem as Customer;
            if (_selectedCustomer != null)
            {
                PhoneEntry.Text = _selectedCustomer.Phone;
            }
        }
         


        private void OnReservationSelected(object sender, EventArgs e)
        {
            _selectedReservation = ReservationPicker.SelectedItem as ReservationQueryResult;
            
            // If template is already selected, update message
            if (TemplatePicker.SelectedIndex > 0)
            {
                OnTemplateSelected(sender, e);
            }
        }

        private void OnTemplateSelected(object sender, EventArgs e)
        {
            var template = TemplatePicker.SelectedItem as string;
            
            if (template == "Custom Message")
            {
                MessageEditor.Text = "";
                return;
            }

            var customerName = _selectedCustomer?.Name ?? "[Customer Name]";
            var villaName = "Villa Rental";
            var dates = _selectedReservation?.DateRangeWithDays ?? "[Dates]";
            var price = _selectedReservation != null ? $"€{_selectedReservation.Fee:F2}" : "[Price]";
            
            MessageEditor.Text = template switch
            {
                "Booking Confirmation" => 
                    $"🏡 {villaName}\n\n" +
                    $"Hello {customerName}!\n\n" +
                    $"✅ Your booking is CONFIRMED!\n\n" +
                    $"📅 Dates: {dates}\n" +
                    $"💰 Total: {price}\n\n" +
                    $"We're looking forward to welcoming you! 🌟\n\n" +
                    $"If you have any questions, feel free to ask!",

                "Check-in Reminder" =>
                    $"🏡 {villaName}\n\n" +
                    $"Hi {customerName}!\n\n" +
                    $"🎉 Just a friendly reminder that your check-in is tomorrow!\n\n" +
                    $"📍 Address: [Your Villa Address]\n" +
                    $"🕒 Check-in time: 3:00 PM\n\n" +
                    $"See you soon! 😊",

                "Check-out Reminder" =>
                    $"🏡 {villaName}\n\n" +
                    $"Hello {customerName}!\n\n" +
                    $"⏰ This is a reminder that check-out is tomorrow at 11:00 AM\n\n" +
                    $"Please ensure:\n" +
                    $"✓ All keys are returned\n" +
                    $"✓ AC/lights are turned off\n" +
                    $"✓ Doors/windows are closed\n\n" +
                    $"Thank you for staying with us! 🙏",

                "Payment Reminder" =>
                    $"🏡 {villaName}\n\n" +
                    $"Hi {customerName}!\n\n" +
                    $"💳 Friendly reminder about your payment:\n\n" +
                    $"📅 Booking: {dates}\n" +
                    $"💰 Amount: {price}\n\n" +
                    $"Please let us know if you have any questions!",

                "Welcome Message" =>
                    $"🏡 {villaName}\n\n" +
                    $"Welcome {customerName}! 🎉\n\n" +
                    $"We hope you're settling in nicely!\n\n" +
                    $"📶 WiFi Password: [Your WiFi Password]\n\n" +
                    $"If you need anything, don't hesitate to reach out. Enjoy your stay! ☀️",

                "Thank You Message" =>
                    $"🏡 {villaName}\n\n" +
                    $"Dear {customerName},\n\n" +
                    $"Thank you so much for staying with us! 🙏\n\n" +
                    $"We hope you had a wonderful time and made great memories! 🌟\n\n" +
                    $"We'd love to welcome you back in the future!\n\n" +
                    $"Safe travels! ✈️",

                "House Rules" =>
                    $"🏡 {villaName} - House Rules\n\n" +
                    $"Hi {customerName}!\n\n" +
                    $"📋 Please note:\n" +
                    $"• Check-in: 3:00 PM | Check-out: 11:00 AM\n" +
                    $"• Quiet hours: 11:00 PM - 8:00 AM\n" +
                    $"• No smoking indoors\n" +
                    $"• Please respect neighbors\n" +
                    $"• Report any damages immediately\n\n" +
                    $"Thank you for your cooperation! 😊",

                "WiFi and Amenities Info" =>
                    $"🏡 {villaName}\n\n" +
                    $"Hi {customerName}!\n\n" +
                    $"📶 WiFi Info:\n" +
                    $"Network: [WiFi Name]\n" +
                    $"Password: [WiFi Password]\n\n" +
                    $"🏊 Amenities:\n" +
                    $"• Pool (open 8AM-10PM)\n" +
                    $"• Air Conditioning\n" +
                    $"• Full Kitchen\n" +
                    $"• BBQ Area\n\n" +
                    $"Enjoy! 🌟",

                _ => ""
            };
        }

        private void OnMessageChanged(object sender, TextChangedEventArgs e)
        {
            var charCount = MessageEditor.Text?.Length ?? 0;
            CharCountLabel.Text = $"{charCount} characters";
        }

        private async void OnInsertCustomerName(object sender, EventArgs e)
        {
            if (_selectedCustomer != null)
            {
                InsertTextAtCursor(_selectedCustomer.Name);
            }
            else
            {
                await DisplayAlert("⚠️ No Customer", "Please select a customer first", "OK");
            }
        }

        private async void OnInsertDates(object sender, EventArgs e)
        {
            if (_selectedReservation != null)
            {
                InsertTextAtCursor(_selectedReservation.DateRangeWithDays);
            }
            else
            {
                await DisplayAlert("⚠️ No Reservation", "Please select a reservation first", "OK");
            }
        }

        private async void OnInsertPrice(object sender, EventArgs e)
        {
            if (_selectedReservation != null)
            {
                InsertTextAtCursor($"€{_selectedReservation.Fee:F2}");
            }
            else
            {
                await DisplayAlert("⚠️ No Reservation", "Please select a reservation first", "OK");
            }
        }

        private void OnInsertAddress(object sender, EventArgs e)
        {
            InsertTextAtCursor("[Your Villa Address - Update in Settings]");
        }

        private void InsertTextAtCursor(string text)
        {
            var currentText = MessageEditor.Text ?? "";
            var cursorPosition = MessageEditor.CursorPosition;
            
            var newText = currentText.Insert(cursorPosition, text);
            MessageEditor.Text = newText;
            MessageEditor.CursorPosition = cursorPosition + text.Length;
        }

        /*
        private async void OnSendClicked(object sender, EventArgs e)
        {
            try
            {
                // Validation
                if (string.IsNullOrEmpty(_selectedApp))
                {
                    await DisplayAlert("⚠️ Select App", "Please select WhatsApp or Viber first", "OK");
                    return;
                }

                if (string.IsNullOrWhiteSpace(MessageEditor.Text))
                {
                    await DisplayAlert("⚠️ Empty Message", "Please type a message", "OK");
                    return;
                }

                var recipientType = RecipientTypePicker.SelectedItem as string;
                string url = "";

                if (recipientType == "Customer")
                {
                    // Customer/Individual message
                    if (string.IsNullOrWhiteSpace(PhoneEntry.Text))
                    {
                        await DisplayAlert("⚠️ No Phone", "Please enter a phone number", "OK");
                        return;
                    }

                    var phone = PhoneEntry.Text.Trim();
                    var message = HttpUtility.UrlEncode(MessageEditor.Text);

                    if (_selectedApp == "WhatsApp")
                    {
                        // WhatsApp individual: whatsapp://send?phone=NUMBER&text=MESSAGE
                        url = $"whatsapp://send?phone={phone}&text={message}";
                    }
                    else if (_selectedApp == "Viber")
                    {
                        // Viber individual: viber://forward?text=MESSAGE
                        url = $"viber://forward?text={message}";
                    }
                }
                else if (recipientType == "Group")
                {
                    // Group message
                    if (string.IsNullOrWhiteSpace(GroupLinkEntry.Text))
                    {
                        await DisplayAlert("⚠️ No Group Link", "Please enter a group invite link", "OK");
                        return;
                    }

                    var groupLink = GroupLinkEntry.Text.Trim();

                    // For groups, just open the link and copy message to clipboard
                    url = groupLink;

                    // Copy message to clipboard
                    await Clipboard.SetTextAsync(MessageEditor.Text);
                    await DisplayAlert("📋 Message Copied", "The message has been copied to clipboard. Paste it in the group chat!", "OK");
                }

                // Open the app
                if (!string.IsNullOrEmpty(url))
                {
                    var canOpen = await Launcher.CanOpenAsync(url);
                    if (canOpen)
                    {
                        await Launcher.OpenAsync(url);
                    }
                    else
                    {
                        await DisplayAlert("❌ Error", $"{_selectedApp} is not installed on this device", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to send: {ex.Message}", "OK");
            }
        }
        */

        private async void OnSendClicked(object sender, EventArgs e)
        {
            try
            {
                // Validation
                if (string.IsNullOrEmpty(_selectedApp))
                {
                    await DisplayAlert("⚠️ Select App", "Please select WhatsApp or Viber first", "OK");
                    return;
                }

                if (string.IsNullOrWhiteSpace(MessageEditor.Text))
                {
                    await DisplayAlert("⚠️ Empty Message", "Please type a message", "OK");
                    return;
                }

                var recipientType = _selectedType;
                string messageText = MessageEditor.Text;
                string encodedMessage = HttpUtility.UrlEncode(messageText);
                string url = "";

                if (recipientType == "Customer")
                {
                    // Customer/Individual message
                    if (string.IsNullOrWhiteSpace(PhoneEntry.Text))
                    {
                        await DisplayAlert("⚠️ No Phone", "Please enter a phone number", "OK");
                        return;
                    }

                    // Clean the phone number (remove +, spaces, dashes, parentheses to prevent URI breaks)
                    string cleanPhone = new string(PhoneEntry.Text.Where(char.IsDigit).ToArray());

                    if (_selectedApp == "WhatsApp")
                    {
                        // Direct send to individual via wa.me (Most reliable, no copy-paste needed)
                        url = $"https://wa.me/{cleanPhone}?text={encodedMessage}";
                    }
                    else if (_selectedApp == "Viber")
                    {
                        // Direct send to Viber chat with draft text (No copy-paste needed)
                        url = $"viber://chat?number={cleanPhone}&draft={encodedMessage}";
                    }
                }
                else if (recipientType == "Group")
                {
                    // Group message
                    if (string.IsNullOrWhiteSpace(GroupLinkEntry.Text))
                    {
                        await DisplayAlert("⚠️ No Group Link", "Please enter a group invite link", "OK");
                        return;
                    }

                    // NOTE: App restrictions prevent pre-filling text into group links directly.
                    // We MUST copy to clipboard as a fallback so the user only has to tap 'Paste'.
                    await Clipboard.SetTextAsync(messageText);
                    url = GroupLinkEntry.Text.Trim();

                    await DisplayAlert("📋 Group Mode", "App restrictions prevent auto-filling group chats. Message copied! The group will open, just paste and send.", "OK");
                }

                // Open the app or browser fallback
                if (!string.IsNullOrEmpty(url))
                {
                    // Note: We skip CanOpenAsync for WhatsApp because https://wa.me works universally 
                    // by routing through the browser into the app, avoiding Android 11+ package visibility issues.
                    await Launcher.OpenAsync(new Uri(url));
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to send via {_selectedApp}: {ex.Message}", "OK");
            }
        }
    }
}
