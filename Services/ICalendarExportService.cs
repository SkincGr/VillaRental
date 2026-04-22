using System.Text;
using VillaRentalApp.Models;

namespace VillaRentalApp.Services
{
    /// <summary>
    /// Export reservations as iCalendar (.ics) file
    /// Works on ALL platforms (Android, iOS, Windows, Mac)
    /// No permissions needed, universal compatibility
    /// </summary>
    public class ICalendarExportService
    {
        private readonly SQLiteService _sqliteService;

        public ICalendarExportService(SQLiteService sqliteService)
        {
            _sqliteService = sqliteService;
        }

        /// <summary>
        /// Generate iCalendar file content for all reservations
        /// </summary>
        public async Task<string> GenerateICalendarAsync()
        {
            var reservations = await _sqliteService.GetReservationsAsync();
            return await GenerateICalendarAsync(reservations.Where(r => !r.Canceled).ToList());
        }

        /// <summary>
        /// Generate iCalendar file content for specific reservations
        /// </summary>
        public async Task<string> GenerateICalendarAsync(List<Reservation> reservations)
        {
            var sb = new StringBuilder();
            
            // iCalendar header
            sb.AppendLine("BEGIN:VCALENDAR");
            sb.AppendLine("VERSION:2.0");
            sb.AppendLine("PRODID:-//Villa Rental App//EN");
            sb.AppendLine("CALSCALE:GREGORIAN");
            sb.AppendLine("METHOD:PUBLISH");
            sb.AppendLine("X-WR-CALNAME:Villa Rentals");
            sb.AppendLine("X-WR-TIMEZONE:Europe/Athens");
            sb.AppendLine("X-WR-CALDESC:Villa rental reservations");

            // Add each reservation as an event
            foreach (var reservation in reservations)
            {
                var customer = await _sqliteService.GetCustomerByIdAsync(reservation.Custom_ID);
                var customerName = customer?.Name ?? "Guest";

                sb.AppendLine("BEGIN:VEVENT");
                
                // Unique ID
                sb.AppendLine($"UID:{reservation.Reser_ID}@villarentals.app");
                
                // Timestamp
                sb.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}");
                
                // Dates (all-day events)
                sb.AppendLine($"DTSTART;VALUE=DATE:{reservation.StartDate:yyyyMMdd}");
                sb.AppendLine($"DTEND;VALUE=DATE:{reservation.EndDate:yyyyMMdd}");
                
                // Title
                sb.AppendLine($"SUMMARY:[Villa] {EscapeText(customerName)}");
                
                // Description with details
                var description = BuildEventDescription(reservation, customer);
                sb.AppendLine($"DESCRIPTION:{EscapeText(description)}");
                
                // Status
                sb.AppendLine("STATUS:CONFIRMED");
                
                // Category
                sb.AppendLine("CATEGORIES:Villa Rental");
                
                // Priority (high for large bookings)
                if (reservation.Fee > 1000)
                    sb.AppendLine("PRIORITY:1");
                
                sb.AppendLine("END:VEVENT");
            }

            sb.AppendLine("END:VCALENDAR");
            
            return sb.ToString();
        }

        /// <summary>
        /// Export and share iCalendar file
        /// </summary>
        public async Task<bool> ExportAndShareAsync()
        {
            try
            {
                var ics = await GenerateICalendarAsync();
                
                // Save to file
                var fileName = $"villa_reservations_{DateTime.Now:yyyyMMdd}.ics";
                var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);
                
                await File.WriteAllTextAsync(filePath, ics);

                // Share file
                await Share.RequestAsync(new ShareFileRequest
                {
                    Title = "Villa Reservations Calendar",
                    File = new ShareFile(filePath)
                });

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error exporting calendar: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Save iCalendar file to downloads/documents
        /// </summary>
        public async Task<string?> SaveToFileAsync()
        {
            try
            {
                var ics = await GenerateICalendarAsync();
                
                var fileName = $"villa_reservations_{DateTime.Now:yyyyMMdd}.ics";
                var filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);
                
                await File.WriteAllTextAsync(filePath, ics);
                
                return filePath;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving calendar: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Build event description with reservation details
        /// </summary>
        private string BuildEventDescription(Reservation reservation, Customer? customer)
        {
            var lines = new List<string>
            {
                $"Customer: {customer?.Name ?? "Guest"}",
                $"Check-in: {reservation.StartDate:dd/MM/yyyy}",
                $"Check-out: {reservation.EndDate:dd/MM/yyyy}",
                $"Guests: {reservation.NumOfVisitors}",
                $"Fee: €{reservation.Fee:N2}"
            };

            if (!string.IsNullOrWhiteSpace(customer?.Email))
                lines.Add($"Email: {customer.Email}");

            if (!string.IsNullOrWhiteSpace(customer?.Phone))
                lines.Add($"Phone: {customer.Phone}");

            if (reservation.AdvancedPayment > 0)
                lines.Add($"Deposit: €{reservation.AdvancedPayment:N2}");

            if (!string.IsNullOrWhiteSpace(reservation.Notes))
                lines.Add($"Notes: {reservation.Notes}");

            if (!string.IsNullOrWhiteSpace(reservation.Comments))
                lines.Add($"Comments: {reservation.Comments}");

            return string.Join("\\n", lines);
        }

        /// <summary>
        /// Escape text for iCalendar format
        /// </summary>
        private string EscapeText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";

            return text
                .Replace("\\", "\\\\")
                .Replace(",", "\\,")
                .Replace(";", "\\;")
                .Replace("\n", "\\n")
                .Replace("\r", "");
        }
    }
}
