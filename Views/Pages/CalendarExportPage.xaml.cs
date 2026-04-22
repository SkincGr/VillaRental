using System.Text;
using VillaRentalApp.Models;
using VillaRentalApp.Services;
using VillaRentalApp.Helpers;

namespace VillaRentalApp.Views.Pages
{
    public partial class CalendarExportPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private List<ReservationQueryResult> _reservations = new();
        private bool _isSingleEventMode = true;

        public CalendarExportPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;
            
            // Set default date range (today to 3 months)
            FromDatePicker.Date = DateTime.Today;
            ToDatePicker.Date = DateTime.Today.AddMonths(3);
            
            _ = LoadReservationsAsync();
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
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load reservations: {ex.Message}", "OK");
            }
        }

        private void OnDateRangeChanged(object sender, DateChangedEventArgs e)
        {
            _ = LoadReservationsAsync();
        }

        private void OnExportModeChanged(object sender, CheckedChangedEventArgs e)
        {
            _isSingleEventMode = SingleEventMode.IsChecked;
            
            // Update description
            if (_isSingleEventMode)
            {
                ExportModeDescription.Text = "💡 Single Event: Creates one calendar entry per reservation (with start/end dates)";
            }
            else
            {
                ExportModeDescription.Text = "💡 Daily Events: Creates one calendar entry for each day of the stay";
            }
        }

        private void OnSelectAllFields(object sender, EventArgs e)
        {
            CheckCustomerName.IsChecked = true;
            CheckPlatform.IsChecked = true;
            CheckPrice.IsChecked = true;
            CheckGuests.IsChecked = true;
            CheckNationality.IsChecked = true;
            CheckNights.IsChecked = true;
        }

        private void OnGeneratePreview(object sender, EventArgs e)
        {
            if (_reservations.Count == 0)
            {
                PreviewLabel.Text = "No reservations to preview";
                return;
            }
            
            var sb = new StringBuilder();
            var sampleReservation = _reservations.First();
            
            sb.AppendLine("=== PREVIEW ===");
            sb.AppendLine();
            
            if (_isSingleEventMode)
            {
                // Single Event Preview
                sb.AppendLine("Mode: SINGLE EVENT per reservation");
                sb.AppendLine();
                sb.AppendLine($"Title: {GenerateEventTitle(sampleReservation)}");
                sb.AppendLine($"Start: {sampleReservation.StartDate:dd MMM yyyy}");
                sb.AppendLine($"End: {sampleReservation.EndDate:dd MMM yyyy}");
                sb.AppendLine($"All Day: Yes");
                sb.AppendLine();
                sb.AppendLine("Description:");
                sb.AppendLine(GenerateEventDescription(sampleReservation));
                sb.AppendLine();
                sb.AppendLine($"Total events: {_reservations.Count}");
            }
            else
            {
                // Daily Events Preview
                sb.AppendLine("Mode: DAILY EVENTS");
                sb.AppendLine();
                sb.AppendLine($"Title: {GenerateEventTitle(sampleReservation)}");
                sb.AppendLine($"Date: {sampleReservation.StartDate:dd MMM yyyy} (example day 1)");
                sb.AppendLine($"All Day: Yes");
                sb.AppendLine();
                sb.AppendLine("Description:");
                sb.AppendLine(GenerateEventDescription(sampleReservation));
                sb.AppendLine();
                
                var totalDays = _reservations.Sum(r => r.Days);
                sb.AppendLine($"Total events: {totalDays} (one per day)");
                sb.AppendLine($"Reservations: {_reservations.Count}");
            }
            
            PreviewLabel.Text = sb.ToString();
        }

        private string GenerateEventTitle(ReservationQueryResult reservation)
        {
            var parts = new List<string>();
            
            if (CheckCustomerName.IsChecked)
            {
                parts.Add(reservation.CustomerName);
            }
            
            if (CheckPlatform.IsChecked)
            {
                parts.Add($"({reservation.PlatformName})");
            }
            
            return parts.Count > 0 ? string.Join(" ", parts) : "Villa Reservation";
        }

        private string GenerateEventDescription(ReservationQueryResult reservation)
        {
            var sb = new StringBuilder();
            
            if (CheckCustomerName.IsChecked)
            {
                sb.AppendLine($"Customer: {reservation.CustomerName}");
            }
            
            if (CheckPlatform.IsChecked)
            {
                sb.AppendLine($"Platform: {reservation.PlatformName}");
            }
            
            if (CheckPrice.IsChecked)
            {
                sb.AppendLine($"Price: €{reservation.Fee:F2}");
            }
            
            if (CheckGuests.IsChecked)
            {
                var adults = reservation.NumOfVisitors - reservation.Kids;
                sb.AppendLine($"Guests: {adults} adults, {reservation.Kids} kids");
            }
            
            if (CheckNationality.IsChecked)
            {
                sb.AppendLine($"Nationality: {reservation.Nationality}");
            }
            
            if (CheckNights.IsChecked)
            {
                sb.AppendLine($"Nights: {reservation.Days}");
            }
            
            // Always include dates for context
            sb.AppendLine($"Check-in: {reservation.StartDate:dd MMM yyyy}");
            sb.AppendLine($"Check-out: {reservation.EndDate:dd MMM yyyy}");
            
            return sb.ToString();
        }

        private async void OnExportClicked(object sender, EventArgs e)
        {
            try
            {
                if (_reservations.Count == 0)
                {
                    await DisplayAlert("⚠️ No Data", "No reservations found for the selected date range", "OK");
                    return;
                }

                // Confirm export
                var eventCount = _isSingleEventMode ? _reservations.Count : _reservations.Sum(r => r.Days);
                
                bool confirm = await DisplayAlert(
                    "📅 Export Calendar",
                    $"Export {eventCount} event(s) to ICS file?\n\n" +
                    $"Mode: {(_isSingleEventMode ? "Single Event per Reservation" : "Daily Events")}\n" +
                    $"Reservations: {_reservations.Count}",
                    "Export",
                    "Cancel");

                if (!confirm) return;

                // Generate ICS content
                var icsContent = GenerateICSContent();
                
                // Save to file
                var fileName = $"villa_reservations_{DateTime.Now:yyyyMMdd_HHmmss}.ics";
                var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);
                
                await File.WriteAllTextAsync(filePath, icsContent);
                
                // Share the file
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "Export Calendar",
                    File = new ShareFile(filePath)
                });
                
                await DisplayAlert("✅ Success", $"Calendar exported successfully!\n\n{eventCount} events created.", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("❌ Error", $"Failed to export: {ex.Message}", "OK");
            }
        }

        private string GenerateICSContent()
        {
            var sb = new StringBuilder();
            
            // ICS Header
            sb.AppendLine("BEGIN:VCALENDAR");
            sb.AppendLine("VERSION:2.0");
            sb.AppendLine("PRODID:-//Villa Rental App//Calendar Export//EN");
            sb.AppendLine("CALSCALE:GREGORIAN");
            sb.AppendLine("METHOD:PUBLISH");
            sb.AppendLine("X-WR-CALNAME:Villa Reservations");
            sb.AppendLine("X-WR-TIMEZONE:Europe/Athens");
            sb.AppendLine("X-WR-CALDESC:Exported villa reservations");
            
            if (_isSingleEventMode)
            {
                // Single Event Mode - one event per reservation
                foreach (var reservation in _reservations)
                {
                    sb.AppendLine(GenerateSingleEvent(reservation));
                }
            }
            else
            {
                // Daily Event Mode - one event per day
                foreach (var reservation in _reservations)
                {
                    for (int day = 0; day < reservation.Days; day++)
                    {
                        var eventDate = reservation.StartDate.AddDays(day);
                        sb.AppendLine(GenerateDailyEvent(reservation, eventDate, day + 1));
                    }
                }
            }
            
            // ICS Footer
            sb.AppendLine("END:VCALENDAR");
            
            return sb.ToString();
        }

        private string GenerateSingleEvent(ReservationQueryResult reservation)
        {
            var sb = new StringBuilder();
            var uid = Guid.NewGuid().ToString();
            var now = DateTime.UtcNow;
            
            sb.AppendLine("BEGIN:VEVENT");
            sb.AppendLine($"UID:{uid}");
            sb.AppendLine($"DTSTAMP:{FormatDateTimeICS(now)}");
            sb.AppendLine($"DTSTART;VALUE=DATE:{FormatDateICS(reservation.StartDate)}");
            sb.AppendLine($"DTEND;VALUE=DATE:{FormatDateICS(reservation.EndDate)}");
            sb.AppendLine($"SUMMARY:{EscapeICS(GenerateEventTitle(reservation))}");
            sb.AppendLine($"DESCRIPTION:{EscapeICS(GenerateEventDescription(reservation))}");
            sb.AppendLine("STATUS:CONFIRMED");
            sb.AppendLine("TRANSP:OPAQUE");
            sb.AppendLine("END:VEVENT");
            
            return sb.ToString();
        }

        private string GenerateDailyEvent(ReservationQueryResult reservation, DateTime eventDate, int dayNumber)
        {
            var sb = new StringBuilder();
            var uid = Guid.NewGuid().ToString();
            var now = DateTime.UtcNow;
            
            // Add day number to title for daily events
            var title = $"{GenerateEventTitle(reservation)} - Day {dayNumber}/{reservation.Days}";
            
            sb.AppendLine("BEGIN:VEVENT");
            sb.AppendLine($"UID:{uid}");
            sb.AppendLine($"DTSTAMP:{FormatDateTimeICS(now)}");
            sb.AppendLine($"DTSTART;VALUE=DATE:{FormatDateICS(eventDate)}");
            sb.AppendLine($"DTEND;VALUE=DATE:{FormatDateICS(eventDate.AddDays(1))}");
            sb.AppendLine($"SUMMARY:{EscapeICS(title)}");
            sb.AppendLine($"DESCRIPTION:{EscapeICS(GenerateEventDescription(reservation))}");
            sb.AppendLine("STATUS:CONFIRMED");
            sb.AppendLine("TRANSP:OPAQUE");
            sb.AppendLine("END:VEVENT");
            
            return sb.ToString();
        }

        private string FormatDateICS(DateTime date)
        {
            // Format: YYYYMMDD
            return date.ToString("yyyyMMdd");
        }

        private string FormatDateTimeICS(DateTime dateTime)
        {
            // Format: YYYYMMDDTHHmmssZ
            return dateTime.ToString("yyyyMMddTHHmmssZ");
        }

        private string EscapeICS(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            
            // Escape special characters for ICS format
            return text
                .Replace("\\", "\\\\")
                .Replace(",", "\\,")
                .Replace(";", "\\;")
                .Replace("\n", "\\n");
        }
    }
}
