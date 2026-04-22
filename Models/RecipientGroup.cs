using SQLite;

namespace VillaRentalApp.Models
{
    [Table("RecipientGroups")]
    public class RecipientGroup
    {
        [PrimaryKey]
        public string Group_ID { get; set; } = Guid.NewGuid().ToString();
        
        public string GroupName { get; set; } = string.Empty;
        
        public string EmailAddresses { get; set; } = string.Empty; // Comma-separated emails
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        // Helper property to get emails as list
        [Ignore]
        public List<string> Emails
        {
            get => EmailAddresses.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(e => e.Trim())
                                 .Where(e => !string.IsNullOrWhiteSpace(e))
                                 .ToList();
            set => EmailAddresses = string.Join(", ", value.Where(e => !string.IsNullOrWhiteSpace(e)));
        }
    }
}
