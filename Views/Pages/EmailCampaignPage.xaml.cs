using System.Collections.ObjectModel;
using System.Linq;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class EmailCampaignPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private readonly BrevoEmailService _brevoService;
        private readonly ISecureStorageService _secureStorageService;

        private readonly ObservableCollection<CampaignTemplateListItem> _templateListItems = new();
        private readonly ObservableCollection<CampaignSelectableCustomer> _customers = new();
        private readonly ObservableCollection<CampaignSelectableGroup> _groups = new();

        private List<Customer> _allCustomers = new();
        private List<dynamic> _allReservations = new();
        private EmailTemplate? _currentTemplate;
        private EmailType? _selectedEmailType;

        public EmailCampaignPage(SQLiteService sqliteService, BrevoEmailService brevoService, ISecureStorageService secureStorageService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _brevoService = brevoService;
            _secureStorageService = secureStorageService;

            PastFromDatePicker.Date = DateTime.Today.AddYears(-1);
            PastToDatePicker.Date = DateTime.Today;

            TemplateListCollectionView.ItemsSource = _templateListItems;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            await EnsureEmailTypesAsync();
            await LoadTemplatesAsync();
            await LoadCustomersAsync();
            await LoadGroupsAsync();
            RefreshRecipientPanels();
            RefreshPreview();
        }

        private async Task EnsureEmailTypesAsync()
        {
            var types = await _sqliteService.GetEmailTypesAsync();
            if (types.Count > 0) return;

            var defaults = new[]
            {
                new EmailType { Name = "Confirmation", Description = "Booking confirmation", Icon = "✅" },
                new EmailType { Name = "Reminder", Description = "Pre-arrival reminders", Icon = "⏰" },
                new EmailType { Name = "Thank You", Description = "After checkout", Icon = "🙏" },
                new EmailType { Name = "Promotion", Description = "Offers and campaigns", Icon = "🎉" },
                new EmailType { Name = "General", Description = "General communication", Icon = "📧" }
            };

            foreach (var type in defaults)
            {
                await _sqliteService.SaveEmailTypeAsync(type);
            }
        }

        private async Task LoadTemplatesAsync()
        {
            _templateListItems.Clear();
            var types = (await _sqliteService.GetEmailTypesAsync()).ToDictionary(x => x.EmailType_ID);
            var templates = await _sqliteService.GetEmailTemplatesAsync();
            var previouslySelectedId = _currentTemplate?.Template_ID;

            foreach (var template in templates.OrderBy(x => x.Name))
            {
                types.TryGetValue(template.EmailType_ID, out var type);
                var typeName = type?.Name ?? "Unknown";
                _templateListItems.Add(new CampaignTemplateListItem(template, typeName, type));
            }

            // Reselect previous
            if (!string.IsNullOrWhiteSpace(previouslySelectedId))
            {
                var prev = _templateListItems.FirstOrDefault(x => x.Template.Template_ID == previouslySelectedId);
                if (prev != null)
                {
                    TemplateListCollectionView.SelectedItem = prev;
                    _currentTemplate = prev.Template;
                    _selectedEmailType = types.GetValueOrDefault(prev.Template.EmailType_ID);
                }
            }
            else if (_templateListItems.Count > 0)
            {
                TemplateListCollectionView.SelectedItem = _templateListItems[0];
                _currentTemplate = _templateListItems[0].Template;
                _selectedEmailType = types.GetValueOrDefault(_templateListItems[0].Template.EmailType_ID);
            }
        }

        private async Task LoadGroupsAsync()
        {
            var groups = await _sqliteService.GetRecipientGroupsAsync();
            _groups.Clear();
            foreach (var group in groups.OrderBy(x => x.GroupName))
            {
                _groups.Add(new CampaignSelectableGroup(group));
            }
            GroupsCollectionView.ItemsSource = _groups;
            UpdateRecipientsCount();
        }

        private void RefreshRecipientPanels()
        {
            var selectedIndex = GetSelectedRadioIndex();

            PastPeriodPanel.IsVisible = selectedIndex == 2;
            GroupsPanel.IsVisible = selectedIndex == 3;
            SpecificCustomersPanel.IsVisible = selectedIndex == 4;

            RecipientSummaryLabel.IsVisible = selectedIndex < 3;
            RecipientSummaryLabel.Text = selectedIndex switch
            {
                0 => "All customers will receive this email",
                1 => "Customers with active reservations will receive this email",
                2 => "Past customers in selected period will receive this email",
                _ => string.Empty
            };

            UpdateRecipientsCount();
        }

        private int GetSelectedRadioIndex()
        {
            if (RadioActiveReservations.IsChecked) return 1;
            if (RadioPastPeriod.IsChecked) return 2;
            if (RadioManualGroups.IsChecked) return 3;
            if (RadioSpecificCustomers.IsChecked) return 4;
            return 0;
        }

        private List<Customer> ResolveRecipientCustomers()
        {
            return GetSelectedRadioIndex() switch
            {
                0 => _allCustomers.ToList(),
                1 => ResolveActiveCustomers(),
                2 => ResolvePastCustomersByPeriod(),
                4 => _customers.Where(x => x.IsSelected).Select(x => x.Customer).ToList(),
                _ => new List<Customer>()
            };
        }

        private List<Customer> ResolveActiveCustomers()
        {
            var activeIds = _allReservations
                .Where(r => r.EndDate >= DateTime.Today && !r.Canceled)
                .Select(r => (string)r.Custom_ID)
                .Distinct()
                .ToHashSet();

            return _allCustomers.Where(x => activeIds.Contains(x.Custom_ID)).ToList();
        }

        private List<Customer> ResolvePastCustomersByPeriod()
        {
            var from = PastFromDatePicker.Date.Date;
            var to = PastToDatePicker.Date.Date;

            var ids = _allReservations
                .Where(r => r.EndDate.Date >= from && r.EndDate.Date <= to && !r.Canceled)
                .Select(r => (string)r.Custom_ID)
                .Distinct()
                .ToHashSet();

            return _allCustomers.Where(x => ids.Contains(x.Custom_ID)).ToList();
        }

        private List<string> ResolveRecipientEmails()
        {
            if (GetSelectedRadioIndex() == 3)
            {
                return _groups
                    .Where(x => x.IsSelected)
                    .SelectMany(x => x.Group.Emails)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            return ResolveRecipientCustomers()
                .Where(x => !string.IsNullOrWhiteSpace(x.Email))
                .Select(x => x.Email!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private Customer? GetPreviewCustomer()
        {
            return ResolveRecipientCustomers().FirstOrDefault() ?? _allCustomers.FirstOrDefault();
        }

        private Dictionary<string, string> BuildPlaceholders(Customer? customer)
        {
            customer ??= new Customer { Name = "Sample Customer", Email = "sample@example.com", Phone = "+30 69xx xxx xxx" };

            return new Dictionary<string, string>
            {
                ["CustomerName"] = customer.Name ?? string.Empty,
                ["CustomerEmail"] = customer.Email ?? string.Empty,
                ["CustomerPhone"] = customer.Phone ?? string.Empty,
                ["ReservationStartDate"] = DateTime.Today.AddDays(7).ToString("dd/MM/yyyy"),
                ["ReservationEndDate"] = DateTime.Today.AddDays(12).ToString("dd/MM/yyyy"),
                ["ReservationCode"] = "RSV-2026-001",
                ["VillaName"] = "Villa Azure",
                ["BalanceDue"] = "250.00 €",
                ["Date"] = DateTime.Now.ToString("dd/MM/yyyy"),
                ["Time"] = DateTime.Now.ToString("HH:mm"),
                ["Year"] = DateTime.Now.Year.ToString()
            };
        }

        private void RefreshPreview()
        {
            var previewCustomer = GetPreviewCustomer();
            var recipients = ResolveRecipientEmails();

            if (_currentTemplate == null)
            {
                PreviewSubjectLabel.Text = "(No template selected)";
                PreviewWebView.Source = new HtmlWebViewSource { Html = "<html><body><p style='font-family:Arial;color:#6b7280'>No template selected</p></body></html>" };
                return;
            }

            var placeholders = BuildPlaceholders(previewCustomer);
            var subject = _brevoService.ReplacePlaceholders(_currentTemplate.Subject ?? string.Empty, placeholders);
            var body = _brevoService.ReplacePlaceholders(_currentTemplate.Body ?? string.Empty, placeholders);

            PreviewSubjectLabel.Text = string.IsNullOrWhiteSpace(subject) ? "(No subject)" : subject;
            PreviewWebView.Source = new HtmlWebViewSource { Html = WrapHtml(body) };
        }

        private static string WrapHtml(string body)
        {
            var safeBody = string.IsNullOrWhiteSpace(body) ? "<p style='color:#6b7280'>No content</p>" : body;
            return $@"
<html>
<head>
<meta name='viewport' content='width=device-width, initial-scale=1.0'>
<style>
body {{ font-family: Arial, Helvetica, sans-serif; color: #1f2937; padding: 8px; line-height: 1.55; }}
a {{ color: #512DA8; }}
</style>
</head>
<body>{safeBody}</body>
</html>";
        }

        private void UpdateRecipientsCount()
        {
            var recipients = ResolveRecipientEmails();
            RecipientsCountLabel.Text = $"{recipients.Count} recipients";
        }

        private async Task<string> GetSenderEmailAsync()
        {
            var senderEmail = await _secureStorageService.GetSenderEmailAsync();
            return senderEmail ?? "villaThalia.gr@gmail.com";
        }

        private async Task<bool> SendEmailWithSelectedSenderAsync(string toEmail, string toName, string subject, string body)
        {
            var senderEmail = await GetSenderEmailAsync();
            return await _brevoService.SendEmailAsync(
                toEmail,
                toName,
                subject,
                body,
                senderEmail,
                "Villa Thalia");
        }

        private void OnTemplateSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is CampaignTemplateListItem item)
            {
                _currentTemplate = item.Template;
                _selectedEmailType = item.EmailType;
                RefreshPreview();
            }
        }

        private void OnNextToRecipientsClicked(object sender, EventArgs e)
        {
            if (_currentTemplate == null)
            {
                DisplayAlert("Validation", "Please select a template first.", "OK");
                return;
            }
            Page1Grid.IsVisible = false;
            Page2Grid.IsVisible = true;
            RefreshRecipientPanels();
        }

        private void OnBackToTemplatesClicked(object sender, EventArgs e)
        {
            Page2Grid.IsVisible = false;
            Page1Grid.IsVisible = true;
        }

        private void OnRecipientRadioChanged(object sender, CheckedChangedEventArgs e)
        {
            if (e.Value)
            {
                RefreshRecipientPanels();
            }
        }

        private async void OnSendTestToSenderClicked(object sender, EventArgs e)
        {
            if (_currentTemplate == null)
            {
                await DisplayAlert("Validation", "Επίλεξε template.", "OK");
                return;
            }

            if (!_brevoService.ValidateApiKey())
            {
                await DisplayAlert("API Key", "Δεν έχει δηλωθεί Brevo API key στο service.", "OK");
                return;
            }

            var senderEmail = await GetSenderEmailAsync();
            if (string.IsNullOrWhiteSpace(senderEmail) || !senderEmail.Contains('@'))
            {
                await DisplayAlert("Validation", "Δεν έχει οριστεί έγκυρο email αποστολέα. Ορίστε το στα Settings.", "OK");
                return;
            }

            var placeholders = BuildPlaceholders(GetPreviewCustomer());
            var subject = _brevoService.ReplacePlaceholders(_currentTemplate.Subject ?? string.Empty, placeholders);
            var body = _brevoService.ReplacePlaceholders(_currentTemplate.Body ?? string.Empty, placeholders);

            var success = await SendEmailWithSelectedSenderAsync(senderEmail, "Test Recipient", subject, body);
            await DisplayAlert(success ? "Success" : "Error", success ? "Το test email στάλθηκε στον αποστολέα." : "Αποτυχία αποστολής test email.", "OK");
        }

        private async void OnSendCampaignClicked(object sender, EventArgs e)
        {
            if (_currentTemplate == null)
            {
                await DisplayAlert("Validation", "Επίλεξε template.", "OK");
                return;
            }

            if (!_brevoService.ValidateApiKey())
            {
                await DisplayAlert("API Key", "Δεν έχει δηλωθεί Brevo API key στο service.", "OK");
                return;
            }

            var recipientCustomers = ResolveRecipientCustomers();
            var recipientEmails = ResolveRecipientEmails();
            if (recipientEmails.Count == 0)
            {
                await DisplayAlert("Validation", "Δεν βρέθηκαν αποδέκτες.", "OK");
                return;
            }

            var confirm = await DisplayAlert("Send campaign", $"Να σταλεί email σε {recipientEmails.Count} αποδέκτες;", "Send", "Cancel");
            if (!confirm) return;

            var successCount = 0;
            var failCount = 0;

            if (GetSelectedRadioIndex() == 3)
            {
                foreach (var email in recipientEmails)
                {
                    var placeholders = BuildPlaceholders(null);
                    var subject = _brevoService.ReplacePlaceholders(_currentTemplate.Subject ?? string.Empty, placeholders);
                    var body = _brevoService.ReplacePlaceholders(_currentTemplate.Body ?? string.Empty, placeholders);
                    var success = await SendEmailWithSelectedSenderAsync(email, email, subject, body);
                    if (success) successCount++; else failCount++;
                    await Task.Delay(100);
                }
            }
            else
            {
                foreach (var customer in recipientCustomers)
                {
                    if (string.IsNullOrWhiteSpace(customer.Email)) continue;

                    var placeholders = BuildPlaceholders(customer);
                    var subject = _brevoService.ReplacePlaceholders(_currentTemplate.Subject ?? string.Empty, placeholders);
                    var body = _brevoService.ReplacePlaceholders(_currentTemplate.Body ?? string.Empty, placeholders);
                    var success = await SendEmailWithSelectedSenderAsync(customer.Email!, customer.Name ?? customer.Email!, subject, body);
                    if (success) successCount++; else failCount++;
                    await Task.Delay(100);
                }
            }

            await DisplayAlert("Campaign complete", $"✅ Sent: {successCount}\n❌ Failed: {failCount}", "OK");
        }

        private async void OnSaveGroupClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(GroupNameEntry.Text))
            {
                await DisplayAlert("Validation", "Συμπλήρωσε όνομα group.", "OK");
                return;
            }

            var emails = (GroupEmailsEditor.Text ?? string.Empty)
                .Replace('\n', ',')
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x) && x.Contains('@'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (emails.Count == 0)
            {
                await DisplayAlert("Validation", "Συμπλήρωσε τουλάχιστον ένα έγκυρο email.", "OK");
                return;
            }

            var group = new RecipientGroup
            {
                GroupName = GroupNameEntry.Text.Trim(),
                Emails = emails
            };

            await _sqliteService.SaveRecipientGroupAsync(group);
            GroupPopupOverlay.IsVisible = false;
            GroupNameEntry.Text = string.Empty;
            GroupEmailsEditor.Text = string.Empty;
            await LoadGroupsAsync();
            RefreshPreview();
        }

        private async void OnDeleteGroupClicked(object sender, EventArgs e)
        {
            if (sender is not Button { CommandParameter: CampaignSelectableGroup item }) return;
            var confirm = await DisplayAlert("Delete group", $"Να διαγραφεί το group '{item.GroupName}';", "Delete", "Cancel");
            if (!confirm) return;
            await _sqliteService.DeleteRecipientGroupAsync(item.Group);
            await LoadGroupsAsync();
            RefreshPreview();
        }

        private void OnNewGroupClicked(object sender, EventArgs e) => GroupPopupOverlay.IsVisible = true;

        private void OnCancelGroupPopupClicked(object sender, EventArgs e) => GroupPopupOverlay.IsVisible = false;

        private async Task LoadCustomersAsync()
        {
            _allCustomers = (await _sqliteService.GetCustomersAsync())
                .Where(x => !string.IsNullOrWhiteSpace(x.Email))
                .OrderBy(x => x.Name)
                .ToList();

            var reservations = await _sqliteService.GetReservationsAsync();
            _allReservations = reservations.Cast<dynamic>().ToList();

            _customers.Clear();
            foreach (var customer in _allCustomers)
            {
                _customers.Add(new CampaignSelectableCustomer(customer));
            }

            CustomersCollectionView.ItemsSource = _customers;
            UpdateRecipientsCount();
        }

        private void OnRecipientFilterDateChanged(object sender, DateChangedEventArgs e)
        {
            UpdateRecipientsCount();
            RefreshPreview();
        }

        private void OnCustomerSelectionChanged(object sender, CheckedChangedEventArgs e)
        {
            UpdateRecipientsCount();
            RefreshPreview();
        }

        private void OnGroupSelectionChanged(object sender, CheckedChangedEventArgs e)
        {
            UpdateRecipientsCount();
            RefreshPreview();
        }

        private void OnSelectAllCustomersClicked(object sender, EventArgs e)
        {
            foreach (var customer in _customers)
            {
                customer.IsSelected = true;
            }
            CustomersCollectionView.ItemsSource = null;
            CustomersCollectionView.ItemsSource = _customers;
            UpdateRecipientsCount();
            RefreshPreview();
        }

        private void OnClearCustomersClicked(object sender, EventArgs e)
        {
            foreach (var customer in _customers)
            {
                customer.IsSelected = false;
            }
            CustomersCollectionView.ItemsSource = null;
            CustomersCollectionView.ItemsSource = _customers;
            UpdateRecipientsCount();
            RefreshPreview();
        }
    }

    public sealed class CampaignTemplateListItem
    {
        public CampaignTemplateListItem(EmailTemplate template, string typeName, EmailType? emailType)
        {
            Template = template;
            TypeName = typeName;
            EmailType = emailType;
        }

        public EmailTemplate Template { get; }
        public string Name => Template.Name;
        public string TypeName { get; }
        public string Subject => Template.Subject;
        public EmailType? EmailType { get; }
    }

    public sealed class CampaignSelectableCustomer
    {
        public CampaignSelectableCustomer(Customer customer)
        {
            Customer = customer;
        }

        public Customer Customer { get; }
        public string Name => Customer.Name ?? string.Empty;
        public string Email => Customer.Email ?? string.Empty;
        public bool IsSelected { get; set; }
    }

    public sealed class CampaignSelectableGroup
    {
        public CampaignSelectableGroup(RecipientGroup group)
        {
            Group = group;
        }

        public RecipientGroup Group { get; }
        public string GroupName => Group.GroupName;
        public string EmailAddresses => Group.EmailAddresses;
        public bool IsSelected { get; set; }
    }
}
