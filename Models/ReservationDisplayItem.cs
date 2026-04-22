using VillaRentalApp.Models;

namespace VillaRentalApp.Models
{
    /// <summary>
    /// Display model for reservation items in lists
    /// </summary>
    public class ReservationDisplayItem
    {
        public string Reservation_ID { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string PlatformName { get; set; } = string.Empty;
        public string Nationality { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal Fee { get; set; }
        public decimal NetProfit { get; set; }
        public int NumOfVisitors { get; set; }
        public int Kids { get; set; }
        
        // Reference to original reservation
        public Reservation? Reservation { get; set; } // Added
        
        // Computed properties
        public string DateRange => $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy}";
        public int Days => (EndDate - StartDate).Days + 1;
        public string DateRangeWithDays => $"{DateRange} ({Days} days)";
        public string PersonsInfo => Kids > 0 ? $"{NumOfVisitors - Kids} persons / {Kids} kids" : $"{NumOfVisitors} persons";
        public string DetailInfo => $"{PlatformName} | {Nationality} | {NetProfit:C} | {PersonsInfo}";
        public string DisplayText => $"{CustomerName} - {DateRange}";
        public string MonthYear => StartDate.ToString("MMM yyyy"); // Added
    }
}
