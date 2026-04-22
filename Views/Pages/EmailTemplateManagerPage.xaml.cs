using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using VillaRentalApp.Models;
using VillaRentalApp.Services;

namespace VillaRentalApp.Views.Pages
{
    public partial class EmailTemplateManagerPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private readonly BrevoEmailService _brevoService;

        private readonly ObservableCollection<EmailType> _emailTypes = new();
        private readonly ObservableCollection<TemplateListItem> _templateItems = new();
        private readonly ObservableCollection<FilterTypeOption> _filterOptions = new();
        private List<EmailTemplate> _allTemplates = new();
        private EmailTemplate? _editingTemplate;
        private EmailType? _selectedFilterType;

        private readonly List<TemplateToken> _tokens = new()
        {
            new("CustomerName", "Όνομα πελάτη"),
            new("CustomerEmail", "Email πελάτη"),
            new("CustomerPhone", "Τηλέφωνο"),
            new("ReservationStartDate", "Check-in"),
            new("ReservationEndDate", "Check-out"),
            new("ReservationCode", "Κωδικός κράτησης"),
            new("VillaName", "Βίλα"),
            new("BalanceDue", "Υπόλοιπο"),
            new("Date", "Σημερινή ημερομηνία"),
            new("Time", "Τρέχουσα ώρα"),
            new("Year", "Έτος")
        };

        public EmailTemplateManagerPage(SQLiteService sqliteService, BrevoEmailService brevoService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            _brevoService = brevoService;
            ShowTab("Templates");
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            await EnsureEmailTypesAsync();
            await LoadTypesAsync();
            await LoadTemplatesAsync();
            BuildTokenButtons();
            PrepareEditorForNew();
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

        private async Task LoadTypesAsync()
        {
            _emailTypes.Clear();
            var types = await _sqliteService.GetEmailTypesAsync();
            foreach (var type in types.OrderBy(t => t.Name))
            {
                _emailTypes.Add(type);
            }

            EditorTypePicker.ItemsSource = _emailTypes;
            FilterOptionsCollectionView.ItemsSource = _filterOptions;
        }

        private async Task LoadTemplatesAsync()
        {
            _allTemplates = await _sqliteService.GetEmailTemplatesAsync();
            BuildFilterOptions();
            ApplyTemplateFilter();
        }

        private void ApplyTemplateFilter()
        {
            var typeMap = _emailTypes.ToDictionary(x => x.EmailType_ID, x => x.Name);

            IEnumerable<EmailTemplate> templates = _allTemplates.OrderBy(x => x.Name);
            if (_selectedFilterType != null)
            {
                templates = templates.Where(x => x.EmailType_ID == _selectedFilterType.EmailType_ID);
            }

            _templateItems.Clear();
            foreach (var template in templates)
            {
                typeMap.TryGetValue(template.EmailType_ID ?? string.Empty, out var typeName);
                _templateItems.Add(new TemplateListItem(template, typeName ?? "Χωρίς κατηγορία"));
            }

            TemplatesCollectionView.ItemsSource = _templateItems;
        }

        private void BuildFilterOptions()
        {
            var countByTypeId = _allTemplates
                .GroupBy(x => x.EmailType_ID ?? string.Empty)
                .ToDictionary(x => x.Key, x => x.Count());

            _filterOptions.Clear();
            _filterOptions.Add(new FilterTypeOption(null, "All types", _allTemplates.Count));

            foreach (var type in _emailTypes.OrderBy(x => x.Name))
            {
                countByTypeId.TryGetValue(type.EmailType_ID ?? string.Empty, out var count);
                _filterOptions.Add(new FilterTypeOption(type, type.Name, count));
            }

            if (_selectedFilterType != null &&
                _emailTypes.All(x => x.EmailType_ID != _selectedFilterType.EmailType_ID))
            {
                _selectedFilterType = null;
            }

            UpdateFilterButtonText();
        }

        private void UpdateFilterButtonText()
        {
            var selectedCount = _selectedFilterType == null
                ? _allTemplates.Count
                : _allTemplates.Count(x => x.EmailType_ID == _selectedFilterType.EmailType_ID);

            var selectedName = _selectedFilterType?.Name ?? "All types";
            FilterTypeButton.Text = $"{selectedName} ({selectedCount})";
        }

        private void BuildTokenButtons()
        {
            if (TokensFlexLayout.Children.Count > 0) return;

            foreach (var token in _tokens)
            {
                var button = new Button
                {
                    Text = $"{{{token.Key}}}",
                    CommandParameter = token.Key,
                    BackgroundColor = Color.FromArgb("#F3E8FF"),
                    TextColor = Color.FromArgb("#6B21A8"),
                    CornerRadius = 14,
                    FontSize = 12,
                    Padding = new Thickness(12, 6),
                    Margin = new Thickness(0, 0, 8, 8)
                };
                button.Clicked += OnInsertTokenClicked;
                TokensFlexLayout.Children.Add(button);
            }
        }

        private void PrepareEditorForNew()
        {
            _editingTemplate = null;
            EditorModeLabel.Text = "New template";
            TemplateNameEntry.Text = string.Empty;
            SubjectEntry.Text = string.Empty;
            BodyEditor.Text = BuildStarterHtml();
            EditorTypePicker.SelectedIndex = _emailTypes.Count > 0 ? 0 : -1;
            UpdatePreview();
        }

        private static string BuildStarterHtml()
        {
            return "<p>Hello {CustomerName},</p>\n<p>Write your email here.</p>\n<p>Best regards,<br />Villa Team</p>";
        }

        private void LoadTemplateIntoEditor(EmailTemplate template)
        {
            _editingTemplate = template;
            EditorModeLabel.Text = "Edit template";
            TemplateNameEntry.Text = template.Name;
            SubjectEntry.Text = template.Subject;
            BodyEditor.Text = template.Body;

            var selectedType = _emailTypes.FirstOrDefault(x => x.EmailType_ID == template.EmailType_ID);
            EditorTypePicker.SelectedItem = selectedType;
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            var placeholders = new Dictionary<string, string>
            {
                ["CustomerName"] = "Maria Papadopoulou",
                ["CustomerEmail"] = "maria@example.com",
                ["CustomerPhone"] = "+30 69xx xxx xxx",
                ["ReservationStartDate"] = DateTime.Today.AddDays(7).ToString("dd/MM/yyyy"),
                ["ReservationEndDate"] = DateTime.Today.AddDays(12).ToString("dd/MM/yyyy"),
                ["ReservationCode"] = "RSV-2026-001",
                ["VillaName"] = "Villa Azure",
                ["BalanceDue"] = "250.00 €",
                ["Date"] = DateTime.Now.ToString("dd/MM/yyyy"),
                ["Time"] = DateTime.Now.ToString("HH:mm"),
                ["Year"] = DateTime.Now.Year.ToString()
            };

            var previewSubject = _brevoService.ReplacePlaceholders(SubjectEntry.Text ?? string.Empty, placeholders);
            var previewBody = _brevoService.ReplacePlaceholders(BodyEditor.Text ?? string.Empty, placeholders);

            PreviewSubjectLabel.Text = string.IsNullOrWhiteSpace(previewSubject) ? "(No subject)" : previewSubject;
            PreviewWebView.Source = new HtmlWebViewSource { Html = WrapHtml(previewBody) };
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

        private void ShowTab(string tabName)
        {
            TemplatesTabContent.IsVisible = tabName == "Templates";
            EditorTabContent.IsVisible = tabName == "Editor";
            PreviewTabContent.IsVisible = tabName == "Preview";

            TemplatesTabButton.BackgroundColor = tabName == "Templates" ? Color.FromArgb("#512DA8") : Color.FromArgb("#ECEFF8");
            TemplatesTabButton.TextColor = tabName == "Templates" ? Colors.White : Color.FromArgb("#22304A");

            EditorTabButton.BackgroundColor = tabName == "Editor" ? Color.FromArgb("#512DA8") : Color.FromArgb("#ECEFF8");
            EditorTabButton.TextColor = tabName == "Editor" ? Colors.White : Color.FromArgb("#22304A");

            PreviewTabButton.BackgroundColor = tabName == "Preview" ? Color.FromArgb("#512DA8") : Color.FromArgb("#ECEFF8");
            PreviewTabButton.TextColor = tabName == "Preview" ? Colors.White : Color.FromArgb("#22304A");
        }

        private void OnTemplatesTabClicked(object sender, EventArgs e) => ShowTab("Templates");
        private void OnEditorTabClicked(object sender, EventArgs e) => ShowTab("Editor");
        private void OnPreviewTabClicked(object sender, EventArgs e) => ShowTab("Preview");

        private async void OnSaveTemplateClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TemplateNameEntry.Text))
            {
                await DisplayAlert("Validation", "Συμπλήρωσε όνομα template.", "OK");
                return;
            }

            if (EditorTypePicker.SelectedItem is not EmailType selectedType)
            {
                await DisplayAlert("Validation", "Επίλεξε κατηγορία template.", "OK");
                return;
            }

            var template = _editingTemplate ?? new EmailTemplate();
            template.Name = TemplateNameEntry.Text.Trim();
            template.Subject = SubjectEntry.Text?.Trim() ?? string.Empty;
            template.Body = BodyEditor.Text ?? string.Empty;
            template.EmailType_ID = selectedType.EmailType_ID;
            template.AvailablePlaceholders = string.Join(",", _tokens.Select(x => x.Key));

            await _sqliteService.SaveEmailTemplateAsync(template);
            _editingTemplate = template;

            await LoadTemplatesAsync();
            LoadTemplateIntoEditor(template);
            ShowTab("Preview");
            await DisplayAlert("Success", "Το template αποθηκεύτηκε.", "OK");
        }

        private async void OnDeleteTemplateClicked(object sender, EventArgs e)
        {
            if (sender is not Button { CommandParameter: TemplateListItem item }) return;

            var confirm = await DisplayAlert("Delete template", $"Να διαγραφεί το '{item.Name}';", "Delete", "Cancel");
            if (!confirm) return;

            await _sqliteService.DeleteEmailTemplateAsync(item.Template);
            if (ReferenceEquals(_editingTemplate, item.Template))
            {
                PrepareEditorForNew();
            }
            await LoadTemplatesAsync();
        }

        private void OnEditTemplateClicked(object sender, EventArgs e)
        {
            if (sender is Button { CommandParameter: TemplateListItem item })
            {
                LoadTemplateIntoEditor(item.Template);
                ShowTab("Editor");
            }
        }

        private async void OnDuplicateTemplateClicked(object sender, EventArgs e)
        {
            if (sender is not Button { CommandParameter: TemplateListItem item }) return;

            var clone = new EmailTemplate
            {
                Name = item.Template.Name + " (Copy)",
                Subject = item.Template.Subject,
                Body = item.Template.Body,
                EmailType_ID = item.Template.EmailType_ID,
                AvailablePlaceholders = item.Template.AvailablePlaceholders
            };

            await _sqliteService.SaveEmailTemplateAsync(clone);
            await LoadTemplatesAsync();
            LoadTemplateIntoEditor(clone);
            ShowTab("Editor");
        }

        private void OnTemplateSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is TemplateListItem item)
            {
                LoadTemplateIntoEditor(item.Template);
                ShowTab("Editor");
            }
        }

        private void OnOpenFilterPopupClicked(object sender, EventArgs e)
        {
            BuildFilterOptions();
            FilterPopupOverlay.IsVisible = true;
        }

        private void OnCloseFilterPopupTapped(object sender, TappedEventArgs e)
        {
            FilterPopupOverlay.IsVisible = false;
        }

        private void OnFilterOptionSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection.FirstOrDefault() is not FilterTypeOption option) return;

            _selectedFilterType = option.EmailType;
            BuildFilterOptions();
            ApplyTemplateFilter();
            FilterPopupOverlay.IsVisible = false;
            FilterOptionsCollectionView.SelectedItem = null;
        }

        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            await LoadAsync();
        }

        private void OnNewTemplateClicked(object sender, EventArgs e)
        {
            PrepareEditorForNew();
            ShowTab("Editor");
        }

        private void OnClearEditorClicked(object sender, EventArgs e)
        {
            PrepareEditorForNew();
            ShowTab("Editor");
        }

        private void OnPreviewInputChanged(object sender, TextChangedEventArgs e) => UpdatePreview();

        private void OnInsertTokenClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not string token) return;
            BodyEditor.Text = (BodyEditor.Text ?? string.Empty) + $" {{{token}}}";
            UpdatePreview();
        }

        private void OnInsertHtmlSnippetClicked(object? sender, EventArgs e)
        {
            if (sender is not Button button || button.CommandParameter is not string snippet) return;
            BodyEditor.Text = (BodyEditor.Text ?? string.Empty) + Environment.NewLine + snippet;
            UpdatePreview();
        }
    }

    public sealed class TemplateListItem
    {
        public TemplateListItem(EmailTemplate template, string typeName)
        {
            Template = template;
            TypeName = typeName;
        }

        public EmailTemplate Template { get; }
        public string Name => Template.Name;
        public string Subject => Template.Subject;
        public string TypeName { get; }
    }

    public sealed class TemplateToken
    {
        public TemplateToken(string key, string description)
        {
            Key = key;
            Description = description;
        }

        public string Key { get; }
        public string Description { get; }
    }

    public sealed class FilterTypeOption
    {
        public FilterTypeOption(EmailType? emailType, string name, int count)
        {
            EmailType = emailType;
            DisplayText = $"{name} ({count})";
        }

        public EmailType? EmailType { get; }
        public string DisplayText { get; }
    }
}
