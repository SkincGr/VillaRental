 
using VillaRentalApp.Services;
 

namespace VillaRentalApp.Tools
{

    public class LibraryPage
    {
          
        public static  (DateTime StartDate, DateTime EndDate) GetDateRange(string year, string month)
        {
            DateTime startDate;
            DateTime endDate;

            if (!string.IsNullOrEmpty(year))
            {
                int y = int.Parse(year);

                if (!string.IsNullOrEmpty(month))
                {
                    int m = int.Parse(month);

                    startDate = new DateTime(y, m, 1);
                    endDate = startDate.AddMonths(1).AddDays(-1);
                }
                else
                {
                    startDate = new DateTime(y, 1, 1);
                    endDate = new DateTime(y, 12, 31);
                }
            }
            else
            {
                startDate = DateTime.Today;
                endDate = DateTime.Today.AddYears(30);
            }
            return (startDate, endDate);
        }

        public static string IsValidYear(string YearEntry, int maxYear,int minYear)
        {
            string year = ""; 

            if (!string.IsNullOrWhiteSpace(YearEntry ))
            {
                if (int.TryParse(YearEntry, out int y))
                {
                    if (y >= minYear  && y <= maxYear)
                    {
                          year = y.ToString();
                    }
                    else
                    {
                        year = "Το έτος πρέπει να είναι μεταξύ "   + minYear.ToString() + " - " + maxYear.ToString() ;
                    }
                }
                else
                {
                    year =  "Μη έγκυρο έτος - OK";
                    
                }
            }
            return year;
        }

        public static string IsValidMonth(string monthEntry)
        {
            string monthStr = "";
            if (string.IsNullOrWhiteSpace(monthEntry))
                monthStr = monthEntry;
            else 
            if (!int.TryParse(monthEntry, out int m))
                monthStr = "Μη έγκυρος Μήνας - OK";
            else
            if (m < 1 || m > 12)
                monthStr = "Μη έγκυρος Μήνας - OK";
            else
                monthStr = m.ToString("D2"); // 01..12

            return monthStr; // 01..12
        }
         


         

        public static decimal Ret_RentalTax(decimal amount)
        {
            if (amount <= 0)
                return 0m;

            decimal[] limits = { 12000m, 35000m, 1000000m };
            decimal[] rates = { 0.15m,   0.35m, 0.45m };

            decimal previous = 0m;

            return limits
                .Select((limit, index) =>
                {
                    if (amount <= previous)
                        return 0m;

                    decimal taxable = Math.Min(amount - previous, limit - previous);
                    previous = limit;

                    return taxable * rates[index];
                })
                .Sum();
        }

        public static int stringToInt(string? text, int defaultValue)
        {
            return int.TryParse(text?.Trim(), out var v) ? v : defaultValue;
        }

    }
}
















