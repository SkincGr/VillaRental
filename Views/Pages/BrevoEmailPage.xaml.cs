using VillaRentalApp.Services;
using VillaRentalApp.Models;
using System.Collections.ObjectModel;

namespace VillaRentalApp.Views.Pages
{
    public partial class BrevoEmailPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private readonly BrevoEmailService _brevoService;
        
        private ObservableCollection<SelectableCustomer> _customers = new();
        private ObservableCollection<EmailType> _emailTypes = new();
        private ObservableCollection<EmailTemplate> _templates = new();
        private ObservableCollection<EmailTemplate> _allTemplates = new();

        private EmailTemplate? _currentTemplate;

        public BrevoEmailPage(SQLiteService sqliteService, BrevoEmailService brevoService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _brevoService = brevoService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            LoadingIndicator.IsRunning = true;

            try
            {
                // Load customers
                var customers = await _sqliteService.GetCustomersAsync();
                _customers.Clear();
                foreach (var customer in customers.Where(c => !string.IsNullOrEmpty(c.Email)))
                {
                    _customers.Add(new SelectableCustomer { Customer = customer, IsSelected = false });
                }
                CustomersCollectionView.ItemsSource = _customers;

                // Load email types
                var types = await _sqliteService.GetEmailTypesAsync();
                if (types.Count == 0)
                {
                    // Create default types
                    await CreateDefaultEmailTypesAsync();
                    types = await _sqliteService.GetEmailTypesAsync();
                }
                _emailTypes = new ObservableCollection<EmailType>(types);
                EmailTypePicker.ItemsSource = _emailTypes;

                // Load all templates
                _allTemplates = new ObservableCollection<EmailTemplate>(await _sqliteService.GetEmailTemplatesAsync());
                TemplatesCollectionView.ItemsSource = _allTemplates;

                // Load types for types panel
                TypesCollectionView.ItemsSource = _emailTypes;

                UpdateSelectedCount();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private async Task CreateDefaultEmailTypesAsync()
        {
            var defaultTypes = new[]
            {
                new EmailType { Name = "Confirmation", Description = "Booking confirmation emails", Icon = "✅" },
                new EmailType { Name = "Reminder", Description = "Reminder emails before arrival", Icon = "⏰" },
                new EmailType { Name = "Thank You", Description = "Thank you after checkout", Icon = "🙏" },
                new EmailType { Name = "Promotion", Description = "Special offers and promotions", Icon = "🎉" },
                new EmailType { Name = "General", Description = "General communication", Icon = "📧" }
            };

            foreach (var type in defaultTypes)
            {
                await _sqliteService.SaveEmailTypeAsync(type);
            }
        }

        #region Tab Navigation

        private void OnSendEmailTabClicked(object sender, EventArgs e)
        {
            SendEmailTab.BackgroundColor = Color.FromArgb("#512DA8");
            SendEmailTab.TextColor = Colors.White;
            TemplatesTab.BackgroundColor = Color.FromArgb("#E0E0E0");
            TemplatesTab.TextColor = Color.FromArgb("#424242");
            TypesTab.BackgroundColor = Color.FromArgb("#E0E0E0");
            TypesTab.TextColor = Color.FromArgb("#424242");

            SendEmailPanel.IsVisible = true;
            TemplatesPanel.IsVisible = false;
            TypesPanel.IsVisible = false;
        }

        private void OnTemplatesTabClicked(object sender, EventArgs e)
        {
            SendEmailTab.BackgroundColor = Color.FromArgb("#E0E0E0");
            SendEmailTab.TextColor = Color.FromArgb("#424242");
            TemplatesTab.BackgroundColor = Color.FromArgb("#512DA8");
            TemplatesTab.TextColor = Colors.White;
            TypesTab.BackgroundColor = Color.FromArgb("#E0E0E0");
            TypesTab.TextColor = Color.FromArgb("#424242");

            SendEmailPanel.IsVisible = false;
            TemplatesPanel.IsVisible = true;
            TypesPanel.IsVisible = false;
        }

        private void OnTypesTabClicked(object sender, EventArgs e)
        {
            SendEmailTab.BackgroundColor = Color.FromArgb("#E0E0E0");
            SendEmailTab.TextColor = Color.FromArgb("#424242");
            TemplatesTab.BackgroundColor = Color.FromArgb("#E0E0E0");
            TemplatesTab.TextColor = Color.FromArgb("#424242");
            TypesTab.BackgroundColor = Color.FromArgb("#512DA8");
            TypesTab.TextColor = Colors.White;

            SendEmailPanel.IsVisible = false;
            TemplatesPanel.IsVisible = false;
            TypesPanel.IsVisible = true;
        }

        #endregion

        #region Customer Selection

        private void OnCustomerSelectionChanged(object sender, CheckedChangedEventArgs e)
        {
            UpdateSelectedCount();
            UpdatePreview();
        }

        private void OnSelectAllClicked(object sender, EventArgs e)
        {
            foreach (var customer in _customers)
            {
                customer.IsSelected = true;
            }
            CustomersCollectionView.ItemsSource = null;
            CustomersCollectionView.ItemsSource = _customers;
            UpdateSelectedCount();
        }

        private void OnDeselectAllClicked(object sender, EventArgs e)
        {
            foreach (var customer in _customers)
            {
                customer.IsSelected = false;
            }
            CustomersCollectionView.ItemsSource = null;
            CustomersCollectionView.ItemsSource = _customers;
            UpdateSelectedCount();
        }

        private void UpdateSelectedCount()
        {
            var count = _customers.Count(c => c.IsSelected);
            SelectedCountLabel.Text = $"({count} selected)";
        }

        #endregion

        #region Email Type & Template Selection

        private async void OnEmailTypeChanged(object sender, EventArgs e)
        {
            if (EmailTypePicker.SelectedItem is EmailType selectedType)
            {
                var templates = await _sqliteService.GetEmailTemplatesByTypeAsync(selectedType.EmailType_ID);
                _templates = new ObservableCollection<EmailTemplate>(templates);
                TemplatePicker.ItemsSource = _templates;
                TemplatePicker.SelectedIndex = -1;
            }
        }

        private void OnTemplateChanged(object sender, EventArgs e)
        {
            if (TemplatePicker.SelectedItem is EmailTemplate template)
            {
                _currentTemplate = template;
                UpdatePreview();
            }
        }

        private void UpdatePreview()
        {
            if (_currentTemplate == null)
            {
                SubjectPreview.Text = "(No template selected)";
                BodyPreview.Text = "(No template selected)";
                return;
            }

            // Get first selected customer for preview
            var firstCustomer = _customers.FirstOrDefault(c => c.IsSelected);
            if (firstCustomer == null)
            {
                SubjectPreview.Text = _currentTemplate.Subject;
                BodyPreview.Text = _currentTemplate.Body;
                return;
            }

            // Replace placeholders with sample data
            var placeholders = new Dictionary<string, string>
            {
                { "CustomerName", firstCustomer.Customer.Name },
                { "CustomerEmail", firstCustomer.Customer.Email },
                { "CustomerPhone", firstCustomer.Customer.Phone },
                { "Date", DateTime.Now.ToString("dd/MM/yyyy") },
                { "Time", DateTime.Now.ToString("HH:mm") },
                { "Year", DateTime.Now.Year.ToString() }
            };

            SubjectPreview.Text = _brevoService.ReplacePlaceholders(_currentTemplate.Subject, placeholders);
            BodyPreview.Text = _brevoService.ReplacePlaceholders(_currentTemplate.Body, placeholders);
        }

        #endregion

        #region Send Email

        private async void OnSendEmailsClicked(object sender, EventArgs e)
        {
            var selectedCustomers = _customers.Where(c => c.IsSelected).ToList();

            if (selectedCustomers.Count == 0)
            {
                await DisplayAlert("No Customers", "Please select at least one customer", "OK");
                return;
            }

            if (_currentTemplate == null)
            {
                await DisplayAlert("No Template", "Please select an email template", "OK");
                return;
            }

            // Validate API key
            if (!_brevoService.ValidateApiKey())
            {
                await DisplayAlert("API Key Missing", 
                    "Please configure your Brevo API key in the BrevoEmailService.cs file.\n\n" +
                    "Get your API key from: https://app.brevo.com/settings/keys/api", 
                    "OK");
                return;
            }

            var confirm = await DisplayAlert(
                "Send Emails?",
                $"Send email to {selectedCustomers.Count} customer(s)?\n\nTemplate: {_currentTemplate.Name}",
                "Send",
                "Cancel");

            if (!confirm) return;

            LoadingIndicator.IsRunning = true;

            try
            {
                var successCount = 0;
                var failCount = 0;

                foreach (var selectableCustomer in selectedCustomers)
                {
                    var customer = selectableCustomer.Customer;

                    // Replace placeholders for this customer
                    var placeholders = new Dictionary<string, string>
                    {
                        { "CustomerName", customer.Name },
                        { "CustomerEmail", customer.Email },
                        { "CustomerPhone", customer.Phone },
                        { "Date", DateTime.Now.ToString("dd/MM/yyyy") },
                        { "Time", DateTime.Now.ToString("HH:mm") },
                        { "Year", DateTime.Now.Year.ToString() }
                    };

                    var subject = _brevoService.ReplacePlaceholders(_currentTemplate.Subject, placeholders);
                    var body = _brevoService.ReplacePlaceholders(_currentTemplate.Body, placeholders);

                    // Send email
                    var success = await _brevoService.SendEmailAsync(
                        customer.Email,
                        customer.Name,
                        subject,
                        body);

                    if (success)
                        successCount++;
                    else
                        failCount++;

                    // Small delay to avoid rate limiting
                    await Task.Delay(100);
                }

                await DisplayAlert(
                    "Email Sending Complete",
                    $"✅ Sent: {successCount}\n❌ Failed: {failCount}",
                    "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to send emails: {ex.Message}", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        #endregion

        #region Template Management

        private async void OnNewTemplateClicked(object sender, EventArgs e)
        {
            await ShowTemplateEditorAsync(null);
        }

        private async void OnEditTemplateClicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is EmailTemplate template)
            {
                await ShowTemplateEditorAsync(template);
            }
        }

        private async void OnDeleteTemplateClicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is EmailTemplate template)
            {
                var confirm = await DisplayAlert(
                    "Delete Template?",
                    $"Delete template '{template.Name}'?",
                    "Delete",
                    "Cancel");

                if (confirm)
                {
                    await _sqliteService.DeleteEmailTemplateAsync(template);
                    _allTemplates.Remove(template);
                    await DisplayAlert("Success", "Template deleted", "OK");
                }
            }
        }

        private async Task ShowTemplateEditorAsync(EmailTemplate? template)
        {
            var isEdit = template != null;
            template ??= new EmailTemplate();

            EditorContent.Children.Clear();

            // Title
            EditorContent.Children.Add(new Label
            {
                Text = isEdit ? "✏️ Edit Template" : "📝 New Template",
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#512DA8")
            });

            // Name
            EditorContent.Children.Add(new Label { Text = "Name", FontAttributes = FontAttributes.Bold });
            var nameEntry = new Entry { Text = template.Name, Placeholder = "Template name" };
            EditorContent.Children.Add(nameEntry);

            // Email Type
            EditorContent.Children.Add(new Label { Text = "Email Type", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 10, 0, 0) });
            var typePicker = new Picker { ItemsSource = _emailTypes.ToList(), ItemDisplayBinding = new Binding("Name") };
            if (!string.IsNullOrEmpty(template.EmailType_ID))
            {
                var selectedType = _emailTypes.FirstOrDefault(t => t.EmailType_ID == template.EmailType_ID);
                if (selectedType != null)
                    typePicker.SelectedItem = selectedType;
            }
            EditorContent.Children.Add(typePicker);

            // Subject
            EditorContent.Children.Add(new Label { Text = "Subject", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 10, 0, 0) });
            var subjectEntry = new Entry { Text = template.Subject, Placeholder = "Email subject" };
            EditorContent.Children.Add(subjectEntry);

            // Placeholders hint
            EditorContent.Children.Add(new Frame
            {
                BackgroundColor = Color.FromArgb("#E3F2FD"),
                Padding = 10,
                Margin = new Thickness(0, 10, 0, 0),
                Content = new Label
                {
                    Text = "💡 Available placeholders:\n{CustomerName}, {CustomerEmail}, {CustomerPhone}, {Date}, {Time}, {Year}",
                    FontSize = 12,
                    TextColor = Color.FromArgb("#1976D2")
                }
            });

            // Body
            EditorContent.Children.Add(new Label { Text = "Body (HTML supported)", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 10, 0, 0) });
            var bodyEditor = new Editor
            {
                Text = template.Body,
                Placeholder = "Email body...",
                HeightRequest = 200,
                AutoSize = EditorAutoSizeOption.Disabled
            };
            EditorContent.Children.Add(bodyEditor);

            // Buttons
            var buttonsLayout = new HorizontalStackLayout { Spacing = 10, Margin = new Thickness(0, 20, 0, 0) };
            
            var saveButton = new Button
            {
                Text = "💾 Save",
                BackgroundColor = Color.FromArgb("#4CAF50"),
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.FillAndExpand
            };
            saveButton.Clicked += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(nameEntry.Text))
                {
                    await DisplayAlert("Error", "Please enter a template name", "OK");
                    return;
                }

                if (typePicker.SelectedItem is not EmailType selectedType)
                {
                    await DisplayAlert("Error", "Please select an email type", "OK");
                    return;
                }

                template.Name = nameEntry.Text;
                template.EmailType_ID = selectedType.EmailType_ID;
                template.Subject = subjectEntry.Text ?? "";
                template.Body = bodyEditor.Text ?? "";
                template.AvailablePlaceholders = "CustomerName,CustomerEmail,CustomerPhone,Date,Time,Year";

                await _sqliteService.SaveEmailTemplateAsync(template);

                if (!isEdit)
                    _allTemplates.Add(template);

                EditorOverlay.IsVisible = false;
                await DisplayAlert("Success", "Template saved", "OK");
            };

            var cancelButton = new Button
            {
                Text = "Cancel",
                BackgroundColor = Color.FromArgb("#9E9E9E"),
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.FillAndExpand
            };
            cancelButton.Clicked += (s, e) => EditorOverlay.IsVisible = false;

            buttonsLayout.Children.Add(cancelButton);
            buttonsLayout.Children.Add(saveButton);
            EditorContent.Children.Add(buttonsLayout);

            EditorOverlay.IsVisible = true;
        }

        #endregion

        #region Type Management

        private async void OnNewTypeClicked(object sender, EventArgs e)
        {
            await ShowTypeEditorAsync(null);
        }

        private async void OnEditTypeClicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is EmailType type)
            {
                await ShowTypeEditorAsync(type);
            }
        }

        private async void OnDeleteTypeClicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.CommandParameter is EmailType type)
            {
                var confirm = await DisplayAlert(
                    "Delete Email Type?",
                    $"Delete type '{type.Name}'?\n\nAll templates of this type will remain but won't be categorized.",
                    "Delete",
                    "Cancel");

                if (confirm)
                {
                    await _sqliteService.DeleteEmailTypeAsync(type);
                    _emailTypes.Remove(type);
                    await DisplayAlert("Success", "Email type deleted", "OK");
                }
            }
        }

        private async Task ShowTypeEditorAsync(EmailType? type)
        {
            var isEdit = type != null;
            type ??= new EmailType();

            EditorContent.Children.Clear();

            // Title
            EditorContent.Children.Add(new Label
            {
                Text = isEdit ? "✏️ Edit Email Type" : "🏷️ New Email Type",
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#512DA8")
            });

            // Icon
            EditorContent.Children.Add(new Label { Text = "Icon (Emoji)", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 10, 0, 0) });
            var iconEntry = new Entry { Text = type.Icon, Placeholder = "📧" };
            EditorContent.Children.Add(iconEntry);

            // Name
            EditorContent.Children.Add(new Label { Text = "Name", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 10, 0, 0) });
            var nameEntry = new Entry { Text = type.Name, Placeholder = "Type name" };
            EditorContent.Children.Add(nameEntry);

            // Description
            EditorContent.Children.Add(new Label { Text = "Description", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 10, 0, 0) });
            var descEntry = new Entry { Text = type.Description, Placeholder = "Description" };
            EditorContent.Children.Add(descEntry);

            // Buttons
            var buttonsLayout = new HorizontalStackLayout { Spacing = 10, Margin = new Thickness(0, 20, 0, 0) };
            
            var saveButton = new Button
            {
                Text = "💾 Save",
                BackgroundColor = Color.FromArgb("#4CAF50"),
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.FillAndExpand
            };
            saveButton.Clicked += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(nameEntry.Text))
                {
                    await DisplayAlert("Error", "Please enter a type name", "OK");
                    return;
                }

                type.Icon = iconEntry.Text ?? "📧";
                type.Name = nameEntry.Text;
                type.Description = descEntry.Text ?? "";

                await _sqliteService.SaveEmailTypeAsync(type);

                if (!isEdit)
                    _emailTypes.Add(type);

                EditorOverlay.IsVisible = false;
                await DisplayAlert("Success", "Email type saved", "OK");
            };

            var cancelButton = new Button
            {
                Text = "Cancel",
                BackgroundColor = Color.FromArgb("#9E9E9E"),
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.FillAndExpand
            };
            cancelButton.Clicked += (s, e) => EditorOverlay.IsVisible = false;

            buttonsLayout.Children.Add(cancelButton);
            buttonsLayout.Children.Add(saveButton);
            EditorContent.Children.Add(buttonsLayout);

            EditorOverlay.IsVisible = true;
        }

        #endregion
    }
}
