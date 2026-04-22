using SQLite;

namespace VillaRentalApp.Models
{
    [Table("EmailTypes")]
    public class EmailType
    {
        [PrimaryKey]
        public string EmailType_ID { get; set; } = Guid.NewGuid().ToString();

        public string Name { get; set; } = string.Empty; // e.g., "Confirmation", "Reminder", "Thank You"

        public string Description { get; set; } = string.Empty;

        public string Icon { get; set; } = "📧"; // Emoji icon

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        public override string ToString() => $"{Icon} {Name}";
    }
}
