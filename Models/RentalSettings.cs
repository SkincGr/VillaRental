using SQLite;

namespace VillaRentalApp.Models
{
    public class RentalSettings
    {
        [PrimaryKey]
        public string Setting_ID { get; set; } = "default";

        // Rental Period - Day and Month
        public int SeasonStartDay { get; set; } = 1;     // Day of month (1-31)
        public int SeasonStartMonth { get; set; } = 4;   // April (default)
        public int SeasonEndDay { get; set; } = 31;      // Day of month (1-31)
        public int SeasonEndMonth { get; set; } = 10;    // October (default)

        // Minimum rental days
        public int MinimumRentalDays { get; set; } = 5; // 5 days minimum (default)

        // Tax settings
        public decimal TaxRate { get; set; } = 0.22m;   // 22% default

        public DateTime GetSeasonStart(int year)
        {
            return new DateTime(year, SeasonStartMonth, Math.Min(SeasonStartDay, DateTime.DaysInMonth(year, SeasonStartMonth)));
        }

        public DateTime GetSeasonEnd(int year)
        {
            return new DateTime(year, SeasonEndMonth, Math.Min(SeasonEndDay, DateTime.DaysInMonth(year, SeasonEndMonth)));
        }

        public bool IsInSeason(DateTime date)
        {
            var seasonStart = GetSeasonStart(date.Year);
            var seasonEnd = GetSeasonEnd(date.Year);
            return date >= seasonStart && date <= seasonEnd;
        }

        public override string ToString()
        {
            return $"Season: {SeasonStartDay}/{GetMonthName(SeasonStartMonth)}-{SeasonEndDay}/{GetMonthName(SeasonEndMonth)}, Min Days: {MinimumRentalDays}, Tax: {TaxRate:P0}";
        }

        private string GetMonthName(int month)
        {
            return new DateTime(2000, month, 1).ToString("MMMM");
        }
    }
}
