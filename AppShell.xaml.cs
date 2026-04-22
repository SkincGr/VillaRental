using VillaRentalApp.Views.Pages;

namespace VillaRentalApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Register routes for navigation


            Routing.RegisterRoute(nameof(ReservationDetailPage), typeof(ReservationDetailPage));
            Routing.RegisterRoute("calendar", typeof(CalendarPage));
            // Routing.RegisterRoute(nameof(ExpensesPage), typeof(ExpensesPage));
             Routing.RegisterRoute("reservationdetail", typeof(ReservationDetailPage));
            Routing.RegisterRoute(nameof(TaxBracketSettingsPage), typeof(TaxBracketSettingsPage));
        }
    }
}
