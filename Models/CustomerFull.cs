using DocumentFormat.OpenXml.Bibliography;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;

namespace VillaRentalApp.Models
{
    public class CustomerFull
    {
        public string Custom_ID { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public string Nationallity { get; set; } = string.Empty;

        public int Reservations { get; set; }

        public string Nat_ID { get; set; } = string.Empty;

        public int Reser_Canceled { get; set; }

        public long? LastResevUnixMs { get; set; }

        [Ignore]
        public DateTime? LastResev =>
            LastResevUnixMs.HasValue && LastResevUnixMs.Value > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(LastResevUnixMs.Value).DateTime
                : null;

        [Ignore]
        public string ResrvInfo =>
            Reser_Canceled > 0
                ? $"{Reservations} / {Reser_Canceled} Cancelled"
                : $"{Reservations}";

        [Ignore]
        public string MonthYear =>
            LastResev.HasValue
                ? $"Last Visit : {LastResev.Value:MMM yyyy}  Reser : {ResrvInfo}"
                : $"Last Visit : N/A  Reser : {ResrvInfo}";

        [Ignore]
        public string Telephone => $"Tel : {Phone}";

        [Ignore]
        public string emailIs => $"email : {Email}";

        [Ignore]
        public string DisplayName => $"{Name} ({Nationallity ?? "N/A"})";
    }
}