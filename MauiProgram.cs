using Microsoft.Extensions.Logging;
using VillaRentalApp.Services;
using VillaRentalApp.ViewModels;
using VillaRentalApp.Views.Pages;
using Plugin.LocalNotification;
using CommunityToolkit.Maui;

namespace VillaRentalApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit() 
                .UseLocalNotification() 
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Register Services
            builder.Services.AddSingleton<AppwriteService>();
            builder.Services.AddSingleton<SQLiteService>();
            builder.Services.AddSingleton<NotificationService>();
            builder.Services.AddSingleton<SqlServerService>();
            builder.Services.AddSingleton<OfflineAuthService>();
            builder.Services.AddSingleton<ICalendarExportService>();
            builder.Services.AddSingleton<ISecureStorageService, SecureStorageService>(); // 🆕 Offline Login
            builder.Services.AddSingleton<BrevoEmailService>(); // 🆕 Brevo Email

            

            // Calendar Store removed - using iCalendar export instead
            // builder.Services.AddSingleton<CalendarSyncService>();
            // builder.Services.AddSingleton(Plugin.Maui.CalendarStore.CalendarStore.Default);

            // Register ViewModels
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<ReservationDetailViewModel>();
            builder.Services.AddTransient<SearchViewModel>();
            builder.Services.AddTransient<CustomerCreateViewModel>();
            builder.Services.AddTransient<MasterDataViewModel>();
            builder.Services.AddTransient<TaxBracketViewModel>();
            builder.Services.AddTransient<CustomerEditViewModel>(); // 🆕 Customer Edit Popup

            // Register Pages Exist in Shell
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<ReservationsPage>(); // 🆕 Simple SQL-based (No ViewModel)
            builder.Services.AddTransient<ReservationDetailPage>();
            builder.Services.AddTransient<SearchPage>();
            builder.Services.AddTransient<DataEditPage>(); // 🆕 Simple SQL-based (No ViewModel)
            builder.Services.AddTransient<DataPlatformPage>(); // 🆕 Simple SQL-based (No ViewModel)
            builder.Services.AddTransient<CalendarPage>();
            builder.Services.AddTransient<YearlyCalendarPage>();
            builder.Services.AddTransient<AnalyticsPage>();
            builder.Services.AddTransient<YearlyAnalyticsPage>(); // 🆕 Yearly Analytics
            builder.Services.AddTransient<ExpensesByYear>(); // 🆕 Yearly Analytics
            builder.Services.AddTransient<TaxBracketSettingsPage>();
            builder.Services.AddTransient<EmailTemplateManagerPage>();
            builder.Services.AddTransient<EmailCampaignPage>();

            


            builder.Services.AddTransient<AvailabilityPage>();
            builder.Services.AddTransient<SettingsPage>();
            builder.Services.AddTransient<MasterDataPage>();
            builder.Services.AddTransient<EmailPage>();
            builder.Services.AddTransient<BrevoEmailPage>(); // 🆕 Brevo Email Manager
            builder.Services.AddTransient<CalendarExportPage>(); // 🆕 Calendar Export
            builder.Services.AddTransient<CustomerCreatePopup>();
            builder.Services.AddTransient<CustomerEditPopup>(); // 🆕 Customer Edit Popup
            builder.Services.AddTransient<DataImportPage>();
            builder.Services.AddTransient<SQLiteDataPage>();
            builder.Services.AddTransient<AppwriteDataPage>();
            builder.Services.AddTransient<SyncManagerPage>();
            builder.Services.AddTransient<SqlServerSyncPage>();
            builder.Services.AddTransient<NationalityAnalyticsPage>(); // 🆕 Nationality Analytics

    
            builder.Services.AddTransient<ExpensesPage>(); // ← Add this
            builder.Services.AddTransient<MessagingPage>(); // ← Add this
            builder.Services.AddTransient<EmailReportPage>();



#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
