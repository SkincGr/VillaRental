using SQLite;
using Newtonsoft.Json;

namespace VillaRentalApp.Models
{
    [Table("EmailTemplates")]
    public class EmailTemplate
    {
        [PrimaryKey]
        public string Template_ID { get; set; } = Guid.NewGuid().ToString();

        public string Name { get; set; } = string.Empty;

        public string EmailType_ID { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        // Placeholders: {CustomerName}, {ReservationDate}, {TotalAmount}, etc.
        public string AvailablePlaceholders { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        // Navigation
        [Ignore]
        [JsonIgnore]
        public EmailType? EmailType { get; set; }
    }
}
