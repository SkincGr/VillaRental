using DocumentFormat.OpenXml.Wordprocessing;
using Newtonsoft.Json;
using SQLite;

namespace VillaRentalApp.Models
{
    public class Platform
    {
        [PrimaryKey]
        [JsonProperty("$id")]
        public string? Platform_ID { get; set; }

        [JsonProperty("Name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("Commission")]
        public decimal Commission { get; set; } = 0;
        public long LastModifiedUnixMs { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();


        [JsonProperty("TaxAble")]
        public bool TaxAble { get; set; } = true;
        
        [JsonProperty("PaymentWay")]
        public int PaymentWay { get; set; } = 0;

        // Sync tracking

        [Ignore]
        [JsonProperty("LastModified")]
        public DateTime LastModified
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(LastModifiedUnixMs).UtcDateTime;
            set => LastModifiedUnixMs = ToUnixMs(value);
        }

        public override string ToString() => Name;





        string CommisionInfo => Commission == 0 ? "No Commission" : $"Commission : {Commission:P0}";

        public string TaxAbleStr =>
            TaxAble
                ? $"TaxAble - {CommisionInfo}"
                : $"No Tax - {CommisionInfo}";

        public string PayDayStr =>  PaymentWay == 0  ? "Πληρωμή Ημερομηνία Άφιξης" : $"Πληρωμή Ημερομηνία Άφιξης - {PaymentWay} μέρες";

        private static long ToUnixMs(DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Unspecified)
                dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);

            return new DateTimeOffset(dt.ToUniversalTime()).ToUnixTimeMilliseconds();
        }


    }
}
