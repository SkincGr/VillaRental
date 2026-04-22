using Microsoft.Maui.Controls;
using VillaRentalApp.ViewModels;
using VillaRentalApp.Models;
using VillaRentalApp.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using AppPlatform = VillaRentalApp.Models.Platform;

namespace VillaRentalApp.Views.Pages
{
    public partial class MasterDataPage : ContentPage, INotifyPropertyChanged
    {
        private readonly MasterDataViewModel _viewModel;
        private string _currentTable = "Customers";

        // All data
        private List<Customer> _allCustomers = new();
        private List<Nationality> _allNationalities = new();
        private List<AppPlatform> _allPlatforms = new();

        // Current displayed items
        public ObservableCollection<DataItemWrapper> CurrentPageItems { get; } = new();

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNotLoading));
                OnPropertyChanged(nameof(IsEmpty));
            }
        }

        public bool IsNotLoading => !IsLoading;
        public bool IsEmpty => !IsLoading && CurrentPageItems.Count == 0;

        private bool _isEditing;
        public bool IsEditing
        {
            get => _isEditing;
            set
            {
                _isEditing = value;
                OnPropertyChanged();
            }
        }

        private string _editTitle = "";
        public string EditTitle
        {
            get => _editTitle;
            set
            {
                _editTitle = value;
                OnPropertyChanged();
            }
        }

        public ICommand AddNewCommand { get; }

        public MasterDataPage()
        {
            InitializeComponent();
            
            // Initialize services and ViewModel
            var sqliteService = new SQLiteService();
            var appwriteService = new AppwriteService();
            _viewModel = new MasterDataViewModel(sqliteService, appwriteService);
            
            // Commands
            AddNewCommand = new Command(async () => await OnAddNew());
            
            BindingContext = this;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadData();
        }

        #region Toolbar Item Handlers

        private async void OnCustomersClicked(object sender, EventArgs e)
        {
            _currentTable = "Customers";
            UpdateTitle();
            await LoadData();
        }

        private async void OnNationalitiesClicked(object sender, EventArgs e)
        {
            _currentTable = "Nationalities";
            UpdateTitle();
            await LoadData();
        }

        private async void OnPlatformsClicked(object sender, EventArgs e)
        {
            _currentTable = "Platforms";
            UpdateTitle();
            await LoadData();
        }

        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            await LoadData();
        }

        private async void OnRemoveDuplicatesClicked(object sender, EventArgs e)
        {
            await RemoveDuplicates();
        }

        #endregion

        #region Remove Duplicates

        private async Task RemoveDuplicates()
        {
            bool confirm = await DisplayAlert(
                "Remove Duplicates",
                $"Are you sure you want to remove duplicate entries from {_currentTable}?\n\n" +
                "This will keep the first occurrence and delete all duplicates.",
                "Remove Duplicates",
                "Cancel");

            if (!confirm) return;

            try
            {
                IsLoading = true;
                int removedCount = 0;

                switch (_currentTable)
                {
                    case "Customers":
                        removedCount = await RemoveCustomerDuplicates();
                        break;
                    case "Nationalities":
                        removedCount = await RemoveNationalityDuplicates();
                        break;
                    case "Platforms":
                        removedCount = await RemovePlatformDuplicates();
                        break;
                }

                await LoadData();

                if (removedCount > 0)
                {
                    await DisplayAlert("Success", $"Removed {removedCount} duplicate(s)!", "OK");
                }
                else
                {
                    await DisplayAlert("Info", "No duplicates found.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to remove duplicates: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task<int> RemoveCustomerDuplicates()
        {
            var duplicateGroups = _allCustomers
                .GroupBy(c => c.Name?.Trim().ToLower())
                .Where(g => g.Count() > 1)
                .ToList();

            int removedCount = 0;
            foreach (var group in duplicateGroups)
            {
                var toDelete = group.Skip(1).ToList();
                foreach (var customer in toDelete)
                {
                    await _viewModel.DeleteCustomer(customer);
                    removedCount++;
                }
            }

            return removedCount;
        }

        private async Task<int> RemoveNationalityDuplicates()
        {
            var duplicateGroups = _allNationalities
                .GroupBy(n => n.Nationallity?.Trim().ToLower())
                .Where(g => g.Count() > 1)
                .ToList();

            int removedCount = 0;
            foreach (var group in duplicateGroups)
            {
                var toDelete = group.Skip(1).ToList();
                foreach (var nationality in toDelete)
                {
                    await _viewModel.DeleteNationality(nationality);
                    removedCount++;
                }
            }

            return removedCount;
        }

        private async Task<int> RemovePlatformDuplicates()
        {
            var duplicateGroups = _allPlatforms
                .GroupBy(p => p.Name?.Trim().ToLower())
                .Where(g => g.Count() > 1)
                .ToList();

            int removedCount = 0;
            foreach (var group in duplicateGroups)
            {
                var toDelete = group.Skip(1).ToList();
                foreach (var platform in toDelete)
                {
                    await _viewModel.DeletePlatform(platform);
                    removedCount++;
                }
            }

            return removedCount;
        }

        #endregion

        #region Data Loading

        private void UpdateTitle()
        {
            string icon = _currentTable switch
            {
                "Customers" => "👥",
                "Nationalities" => "🌍",
                "Platforms" => "🏢",
                _ => "📋"
            };

            TitleLabel.Text = $"{icon} Master Data - {_currentTable}";
            SubtitleLabel.Text = $"Manage your {_currentTable.ToLower()}";
        }

        private async Task LoadData()
        {
            try
            {
                IsLoading = true;
                CurrentPageItems.Clear();

                switch (_currentTable)
                {
                    case "Customers":
                        _allCustomers = await _viewModel.GetAllCustomersAsync();
                        break;
                    case "Nationalities":
                        _allNationalities = await _viewModel.GetAllNationalitiesAsync();
                        break;
                    case "Platforms":
                        _allPlatforms = await _viewModel.GetAllPlatformsAsync();
                        break;
                }

                DisplayItems();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void DisplayItems()
        {
            CurrentPageItems.Clear();

            switch (_currentTable)
            {
                case "Customers":
                    foreach (var customer in _allCustomers)
                    {
                        CurrentPageItems.Add(new DataItemWrapper
                        {
                            Data = customer,
                            DisplayText = customer.Name ?? "N/A",
                            SubText = $"📧 {customer.Email} | 📞 {customer.Phone}",
                            HasSubText = true
                        });
                    }
                    break;

                case "Nationalities":
                    foreach (var nationality in _allNationalities)
                    {
                        CurrentPageItems.Add(new DataItemWrapper
                        {
                            Data = nationality,
                            DisplayText = nationality.Nationallity ?? "N/A",
                            SubText = "",
                            HasSubText = false
                        });
                    }
                    break;

                case "Platforms":
                    foreach (var platform in _allPlatforms)
                    {
                        CurrentPageItems.Add(new DataItemWrapper
                        {
                            Data = platform,
                            DisplayText = platform.Name ?? "N/A",
                            SubText = $"Commission: {platform.Commission:P0}",
                            HasSubText = true
                        });
                    }
                    break;
            }

            TotalItemsLabel.Text = $"Total: {CurrentPageItems.Count} items";
            OnPropertyChanged(nameof(IsEmpty));
        }

        #endregion

        #region Add/Edit/Delete

        private async Task OnAddNew()
        {
            IsEditing = true;
            EditTitle = $"Add New {_currentTable.TrimEnd('s')}";
            BuildEditForm(null);
        }

        private async void OnEditClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            var item = button?.CommandParameter as DataItemWrapper;
            if (item != null)
            {
                await OnEdit(item);
            }
        }

        private async Task OnEdit(DataItemWrapper item)
        {
            IsEditing = true;
            EditTitle = $"Edit {_currentTable.TrimEnd('s')}";
            BuildEditForm(item.Data);
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            var item = button?.CommandParameter as DataItemWrapper;
            if (item != null)
            {
                await OnDelete(item);
            }
        }

        private async Task OnDelete(DataItemWrapper item)
        {
            string name = item.DisplayText;
            bool confirm = await DisplayAlert(
                "Confirm Delete",
                $"Are you sure you want to delete '{name}'?",
                "Delete",
                "Cancel");

            if (!confirm) return;

            try
            {
                IsLoading = true;

                switch (_currentTable)
                {
                    case "Customers":
                        await _viewModel.DeleteCustomer((Customer)item.Data);
                        break;
                    case "Nationalities":
                        await _viewModel.DeleteNationality((Nationality)item.Data);
                        break;
                    case "Platforms":
                        await _viewModel.DeletePlatform((AppPlatform)item.Data);
                        break;
                }

                await LoadData();
                await DisplayAlert("Success", "Item deleted successfully!", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to delete: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void OnCancelEditClicked(object sender, EventArgs e)
        {
            OnCancelEdit();
        }

        private void OnCancelEdit()
        {
            IsEditing = false;
            EditFormContainer.Children.Clear();
        }

        private async void OnSaveEditClicked(object sender, EventArgs e)
        {
            await OnSaveEdit();
        }

        private async Task OnSaveEdit()
        {
            try
            {
                IsLoading = true;
                IsEditing = false;

                bool success = false;

                switch (_currentTable)
                {
                    case "Customers":
                        success = await SaveCustomer();
                        break;
                    case "Nationalities":
                        success = await SaveNationality();
                        break;
                    case "Platforms":
                        success = await SavePlatform();
                        break;
                }

                if (success)
                {
                    await LoadData();
                    await DisplayAlert("Success", "Saved successfully!", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to save: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
                EditFormContainer.Children.Clear();
            }
        }

        #endregion

        #region Edit Form Building

        private void BuildEditForm(object? data)
        {
            EditFormContainer.Children.Clear();

            switch (_currentTable)
            {
                case "Customers":
                    BuildCustomerForm((Customer?)data);
                    break;
                case "Nationalities":
                    BuildNationalityForm((Nationality?)data);
                    break;
                case "Platforms":
                    BuildPlatformForm((AppPlatform?)data);
                    break;
            }
        }

        private void BuildCustomerForm(Customer? customer)
        {
            var nameEntry = new Entry
            {
                Placeholder = "Name *",
                Text = customer?.Name,
                StyleId = "Name"
            };

            var emailEntry = new Entry
            {
                Placeholder = "Email",
                Keyboard = Keyboard.Email,
                Text = customer?.Email,
                StyleId = "Email"
            };

            var phoneEntry = new Entry
            {
                Placeholder = "Phone",
                Keyboard = Keyboard.Telephone,
                Text = customer?.Phone,
                StyleId = "Phone"
            };

            EditFormContainer.Children.Add(new Label { Text = "Name *", FontAttributes = FontAttributes.Bold });
            EditFormContainer.Children.Add(nameEntry);
            EditFormContainer.Children.Add(new Label { Text = "Email", FontAttributes = FontAttributes.Bold });
            EditFormContainer.Children.Add(emailEntry);
            EditFormContainer.Children.Add(new Label { Text = "Phone", FontAttributes = FontAttributes.Bold });
            EditFormContainer.Children.Add(phoneEntry);

            if (customer != null)
            {
                var idEntry = new Entry { Text = customer.Custom_ID, IsVisible = false, StyleId = "Custom_ID" };
                EditFormContainer.Children.Add(idEntry);
            }
        }

        private void BuildNationalityForm(Nationality? nationality)
        {
            var nationalityEntry = new Entry
            {
                Placeholder = "Nationality *",
                Text = nationality?.Nationallity,
                StyleId = "Nationallity"
            };

            EditFormContainer.Children.Add(new Label { Text = "Nationality *", FontAttributes = FontAttributes.Bold });
            EditFormContainer.Children.Add(nationalityEntry);

            if (nationality != null)
            {
                var idEntry = new Entry { Text = nationality.Nat_ID, IsVisible = false, StyleId = "Nat_ID" };
                EditFormContainer.Children.Add(idEntry);
            }
        }

        private void BuildPlatformForm(AppPlatform? platform)
        {
            var nameEntry = new Entry
            {
                Placeholder = "Platform Name *",
                Text = platform?.Name,
                StyleId = "Name"
            };

            var commissionEntry = new Entry
            {
                Placeholder = "Commission (0.00 - 1.00)",
                Keyboard = Keyboard.Numeric,
                Text = platform?.Commission.ToString("0.00"),
                StyleId = "Commission"
            };

            EditFormContainer.Children.Add(new Label { Text = "Platform Name *", FontAttributes = FontAttributes.Bold });
            EditFormContainer.Children.Add(nameEntry);
            EditFormContainer.Children.Add(new Label { Text = "Commission (e.g., 0.15 for 15%)", FontAttributes = FontAttributes.Bold });
            EditFormContainer.Children.Add(commissionEntry);

            if (platform != null)
            {
                var idEntry = new Entry { Text = platform.Platform_ID, IsVisible = false, StyleId = "Platform_ID" };
                EditFormContainer.Children.Add(idEntry);
            }
        }

        #endregion

        #region Save Methods

        private async Task<bool> SaveCustomer()
        {
            var nameEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Name");
            var emailEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Email");
            var phoneEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Phone");
            var idEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Custom_ID");

            if (string.IsNullOrWhiteSpace(nameEntry?.Text))
            {
                await DisplayAlert("Validation", "Name is required", "OK");
                return false;
            }

            var customer = new Customer
            {
                Custom_ID = idEntry?.Text ?? Guid.NewGuid().ToString(),
                Name = nameEntry.Text,
                Email = emailEntry?.Text ?? "",
                Phone = phoneEntry?.Text ?? "",
                Nat_ID = ""
            };

            if (idEntry != null)
            {
                await _viewModel.UpdateCustomer(customer);
            }
            else
            {
                await _viewModel.AddCustomer(customer);
            }

            return true;
        }

        private async Task<bool> SaveNationality()
        {
            var nationalityEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Nationallity");
            var idEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Nat_ID");

            if (string.IsNullOrWhiteSpace(nationalityEntry?.Text))
            {
                await DisplayAlert("Validation", "Nationality is required", "OK");
                return false;
            }

            var nationality = new Nationality
            {
                Nat_ID = idEntry?.Text ?? Guid.NewGuid().ToString(),
                Nationallity = nationalityEntry.Text
            };

            if (idEntry != null)
            {
                await _viewModel.UpdateNationality(nationality);
            }
            else
            {
                await _viewModel.AddNationality(nationality);
            }

            return true;
        }

        private async Task<bool> SavePlatform()
        {
            var nameEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Name");
            var commissionEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Commission");
            var idEntry = EditFormContainer.Children.OfType<Entry>().FirstOrDefault(e => e.StyleId == "Platform_ID");

            if (string.IsNullOrWhiteSpace(nameEntry?.Text))
            {
                await DisplayAlert("Validation", "Platform name is required", "OK");
                return false;
            }

            if (!float.TryParse(commissionEntry?.Text, out float commission) || commission < 0 || commission > 1)
            {
                await DisplayAlert("Validation", "Commission must be between 0.00 and 1.00", "OK");
                return false;
            }

            var platform = new AppPlatform
            {
                Platform_ID = idEntry?.Text ?? Guid.NewGuid().ToString(),
                Name = nameEntry.Text,
                Commission = (decimal)commission
            };

            if (idEntry != null)
            {
                await _viewModel.UpdatePlatform(platform);
            }
            else
            {
                await _viewModel.AddPlatform(platform);
            }

            return true;
        }

        #endregion

        #region INotifyPropertyChanged

        public new event PropertyChangedEventHandler? PropertyChanged;

        protected new void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }

    public class DataItemWrapper
    {
        public object Data { get; set; } = null!;
        public string DisplayText { get; set; } = "";
        public string SubText { get; set; } = "";
        public bool HasSubText { get; set; }
    }
}
