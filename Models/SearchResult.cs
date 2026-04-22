using VillaRentalApp.Models;

namespace VillaRentalApp.Models
{
    /// <summary>
    /// Search result wrapper for reservations
    /// </summary>
    public class SearchResult
    {
        public string Reservation_ID { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string PlatformName { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty; // Added
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal Fee { get; set; }
        public int NumOfVisitors { get; set; }
        public int Kids { get; set; }
        public string FilterDescription { get; set; } = string.Empty; // Added
        
        // Computed properties
        public string DateRange => $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy}";
        public int Days => (EndDate - StartDate).Days + 1;
        public string DisplayText => $"{CustomerName} - {DateRange} - {Fee:C}";
    }
}
