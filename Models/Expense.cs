using SQLite;

namespace VillaRentalApp.Models
{
    [Table("Expenses")]
    public class Expense
    {
        [PrimaryKey]
        public string Expense_ID { get; set; } = Guid.NewGuid().ToString();
        
        public string Category { get; set; } = string.Empty; // Ρεύμα, Νερό, κλπ
        
        public string Description { get; set; } = string.Empty;

        public long DateUnixMs { get; set; }

              
        public decimal Amount { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Ignore]
        public DateTime Date
        {
            get => DateTimeOffset.FromUnixTimeMilliseconds(DateUnixMs).UtcDateTime;
            set => DateUnixMs = ToUnixMs(value);
        }



        // Helper properties
        [Ignore]
        public string FormattedAmount => $"€{Amount:F2}";
        
        [Ignore]
        public string FormattedDate => Date.ToLocalTime().ToString("dd MMM yyyy");
        [Ignore]
        public int Year => Date.Year;

        [Ignore]
        public string CategoryIcon => Category switch
        {
            "Ρεύμα" => "⚡",
            "Νερό" => "💧",
            "Καθαρισμός" => "🧹",
            "Κήπος" => "🌳",
            "Καθαριστήριο" => "👔",
            "Εξοπλισμός" => "🔧",
            _ => "📝"
        };
        
        [Ignore]
        public string CategoryColor => Category switch
        {
            "Ρεύμα" => "#FFF176",      // Yellow
            "Νερό" => "#4FC3F7",       // Blue
            "Καθαρισμός" => "#81C784", // Green
            "Κήπος" => "#66BB6A",      // Dark Green
            "Καθαριστήριο" => "#BA68C8", // Purple
            "Εξοπλισμός" => "#FF8A65",  // Orange
            _ => "#9E9E9E"             // Gray
        };

        private static long ToUnixMs(DateTime dt)
        {
            if (dt.Kind == DateTimeKind.Unspecified)
                dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);

            return new DateTimeOffset(dt.ToUniversalTime()).ToUnixTimeMilliseconds();
        }
    }
    
    


    // Summary class for category totals
    public class ExpenseCategorySummary
    {
        public string Category { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public int Count { get; set; }
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        
        public string FormattedTotal => $"€{Total:F2}";
        public string CountText => $"{Count} {(Count == 1 ? "expense" : "expenses")}";
    }
}
