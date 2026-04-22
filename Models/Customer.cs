using SQLite;
using Newtonsoft.Json;

namespace VillaRentalApp.Models
{
    public class Customer
    {
        [PrimaryKey]
        [JsonProperty("$id")]
        public string Custom_ID { get; set; } = string.Empty;

        [JsonProperty("Name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("Nat_ID")]
        public string Nat_ID { get; set; } = string.Empty;

        [JsonProperty("Email")]
        public string Email { get; set; } = string.Empty;

        [JsonProperty("Phone")]
        public string Phone { get; set; } = string.Empty;

        // Sync tracking
        [JsonProperty("LastModified")]

        public long LastModifiedUnixMs { get; set; }

        public DateTime LastModified
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(LastModifiedUnixMs).UtcDateTime;
            set => LastModifiedUnixMs = ToUnixMs(value);
        }


        // Navigation property
        [Ignore]
        [JsonIgnore]
        public Nationality? Nationality { get; set; }

        [Ignore]
        [JsonIgnore]
        public string DisplayName => $"{Name} ({Nationality?.Nationallity ?? "N/A"})";

        private static long ToUnixMs(DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Unspecified)
                dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);

            return new DateTimeOffset(dt.ToUniversalTime()).ToUnixTimeMilliseconds();
        }
    }
}
