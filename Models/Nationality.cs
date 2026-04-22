using SQLite;
using Newtonsoft.Json;

namespace VillaRentalApp.Models
{
    public class Nationality
    {
        [PrimaryKey]
        [JsonProperty("$id")]
        public string Nat_ID { get; set; } = string.Empty;

        [JsonProperty("Nationallity")]
        public string Nationallity { get; set; } = string.Empty;

        [JsonProperty("Symbol")]
        public string Symbol { get; set; } = string.Empty;  // e.g., "🇬🇷", "🇬🇧", "🇩🇪"

        // Sync tracking
        [JsonProperty("LastModified")]
        

        public long LastModifiedUnixMs { get; set; }

        public DateTime LastModified
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(LastModifiedUnixMs).UtcDateTime;
            set => LastModifiedUnixMs = ToUnixMs(value);
        }



        public override string ToString() => $"{Symbol} {Nationallity}".Trim();

        private static long ToUnixMs(DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Unspecified)
                dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);

            return new DateTimeOffset(dt.ToUniversalTime()).ToUnixTimeMilliseconds();
        }

    }
}
