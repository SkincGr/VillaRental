using SQLite;
using Newtonsoft.Json;

namespace VillaRentalApp.Models
{
    /// <summary>
    /// Tax bracket as (UpperLimit, TaxRate) pair
    /// Example: (10000, 15) means: first €10,000 taxed at 15%
    /// Progressive calculation: 
    ///   (12000, 15%) → first €12k at 15%
    ///   (20000, 25%) → next €10k (10k-20k) at 25%
    ///   (30000, 35%) → next €10k (20k-30k) at 35%
    ///   (40000, 45%) → €30k+ at 45% (last bracket = unlimited)
    /// </summary>
    [Table("TaxBrackets")]
    public class TaxBracket
    {
        [PrimaryKey]
        [JsonProperty("$id")]
        public string Bracket_ID { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// Year this configuration starts (from this year onwards)
        /// </summary>
        [JsonProperty("ValidFromYear")]
        public int ValidFromYear { get; set; }

        /// <summary>
        /// Upper limit for this bracket (e.g., 10000 means up to €10,000)
        /// </summary>
        [JsonProperty("UpperLimit")]
        public decimal UpperLimit { get; set; }

        /// <summary>
        /// Tax rate as percentage (e.g., 15 means 15%)
        /// </summary>
        [JsonProperty("TaxRate")]
        public decimal TaxRate { get; set; }

        /// <summary>
        /// Display order (0, 1, 2, ...)
        /// </summary>
        [JsonProperty("DisplayOrder")]
        public int DisplayOrder { get; set; }

        // Display helper
        [Ignore]
        [JsonIgnore]
        public string Summary => $"€{UpperLimit:N0} → {TaxRate}% (από {ValidFromYear})";
    }
}
