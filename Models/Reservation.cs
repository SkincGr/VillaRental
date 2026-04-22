using Newtonsoft.Json;
using SQLite;

namespace VillaRentalApp.Models
{
    public class Reservation
    {
        [PrimaryKey]
        [JsonProperty("$id")]
        public string Reser_ID { get; set; } = string.Empty;

        [JsonProperty("Custom_ID")]
        public string Custom_ID { get; set; } = string.Empty;

        // Stored in SQLite
        public long StartDateUnixMs { get; set; }

        public long EndDateUnixMs { get; set; }

        [JsonProperty("Fee")]
        public decimal Fee { get; set; }

        [JsonProperty("Platform_ID")]
        public string Platform_ID { get; set; } = string.Empty;

        [JsonProperty("NumOfVisitors")]
        public int NumOfVisitors { get; set; }

        [JsonProperty("Notes")]
        public string Notes { get; set; } = string.Empty;

        public long ReservationDayUnixMs { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        [JsonProperty("Comments")]
        public string Comments { get; set; } = string.Empty;

        [JsonProperty("Canceled")]
        public bool Canceled { get; set; } = false;

        [JsonProperty("Kids")]
        public int Kids { get; set; } = 0;

        [JsonProperty("AdvancedPayment")]
        public float AdvancedPayment { get; set; } = 0f;

        // Sync tracking
        public long LastModifiedUnixMs { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();





        // App-facing / JSON-facing DateTime properties
        [Ignore]
        [JsonProperty("StartDate")]
        public DateTime StartDate
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(StartDateUnixMs).UtcDateTime;
            set => StartDateUnixMs = ToUnixMs(value);
        }

        [Ignore]
        [JsonProperty("EndDate")]
        public DateTime EndDate
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(EndDateUnixMs).UtcDateTime;
            set => EndDateUnixMs = ToUnixMs(value);
        }

        [Ignore]
        [JsonProperty("ReservationDay")]
        public DateTime ReservationDay
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(ReservationDayUnixMs).UtcDateTime;
            set => ReservationDayUnixMs = ToUnixMs(value);
        }

        [Ignore]
        [JsonProperty("LastModified")]
        public DateTime LastModified
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(LastModifiedUnixMs).UtcDateTime;
            set => LastModifiedUnixMs = ToUnixMs(value);
        }

        // Navigation properties (not stored in DB)
        [Ignore]
        [JsonIgnore]
        public Customer? Customer { get; set; }

        [Ignore]
        [JsonIgnore]
        public Platform? Platform { get; set; }

        // Computed properties
        [Ignore]
        [JsonIgnore]
        public int DaysCount => (EndDate.Date - StartDate.Date).Days + 1;

        [Ignore]
        [JsonIgnore]
        public string DateRange => $"{StartDate:dd/MM/yyyy} - {EndDate:dd/MM/yyyy}";

        [Ignore]
        [JsonIgnore]
        public string DisplayInfo => $"{Customer?.Name ?? "N/A"} - {DateRange} - {Fee:C}";

        private static long ToUnixMs(DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Unspecified)
                dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);

            return new DateTimeOffset(dt.ToUniversalTime()).ToUnixTimeMilliseconds();
        }
    }
}