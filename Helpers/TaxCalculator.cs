using VillaRentalApp.Models;

namespace VillaRentalApp.Helpers
{
    /// <summary>
    /// Helper class for tax calculations using progressive tax brackets (cumulative model)
    /// Cumulative model: UpperLimit defines the ceiling, not MinIncome/MaxIncome ranges
    /// </summary>
    public static class TaxCalculator
    {
        /// <summary>
        /// Calculate tax based on taxable income and tax brackets for a specific year
        /// Uses cumulative progressive taxation model with UpperLimit
        /// </summary>
        /// <param name="year">Tax year</param>
        /// <param name="taxableIncome">Total taxable income</param>
        /// <param name="taxBrackets">List of tax brackets for the year (must be sorted by DisplayOrder)</param>
        /// <returns>Total tax amount</returns>
        public static decimal CalculateProgressiveTax(int year, decimal taxableIncome, List<TaxBracket> taxBrackets)
        {
            // Validate inputs
            if (taxableIncome <= 0)
                return 0m;
            
            if (taxBrackets == null || taxBrackets.Count == 0)
                return 0m;
            
            // Filter brackets for the specified year and sort by DisplayOrder
            var applicableBrackets = taxBrackets
                .Where(b => b.ValidFromYear == year)
                .OrderBy(b => b.DisplayOrder)
                .ThenBy(b => b.UpperLimit)
                .ToList();
            
            if (applicableBrackets.Count == 0)
                return 0m;
            
            decimal totalTax = 0m;
            decimal previousUpperLimit = 0m;
            
            foreach (var bracket in applicableBrackets)
            {
                // If income doesn't reach this bracket, we're done
                if (taxableIncome <= previousUpperLimit)
                    break;
                
                // Calculate the amount of income that falls in this bracket
                // Income in bracket = min(totalIncome, currentUpperLimit) - previousUpperLimit
                decimal bracketIncome = Math.Min(taxableIncome, bracket.UpperLimit) - previousUpperLimit;
                
                // Calculate tax for this bracket
                decimal bracketTax = bracketIncome * (bracket.TaxRate / 100m);
                totalTax += bracketTax;
                
                // Update previous limit for next iteration
                previousUpperLimit = bracket.UpperLimit;
                
                // If we've covered all the income, we're done
                if (taxableIncome <= bracket.UpperLimit)
                    break;
            }
            
            return totalTax;
        }
        
        /// <summary>
        /// Calculate effective tax rate (total tax / total income)
        /// </summary>
        public static decimal CalculateEffectiveTaxRate(decimal taxableIncome, decimal totalTax)
        {
            if (taxableIncome <= 0)
                return 0m;
            
            return (totalTax / taxableIncome) * 100m;
        }
        
        /// <summary>
        /// Get the marginal tax rate for a specific income level
        /// (the rate that applies to the last euro earned)
        /// </summary>
        public static decimal GetMarginalTaxRate(int year, decimal taxableIncome, List<TaxBracket> taxBrackets)
        {
            if (taxableIncome <= 0)
                return 0m;
            
            var applicableBrackets = taxBrackets
                .Where(b => b.ValidFromYear == year)
                .OrderBy(b => b.DisplayOrder)
                .ThenBy(b => b.UpperLimit)
                .ToList();
            
            if (applicableBrackets.Count == 0)
                return 0m;
            
            // Find the bracket that contains this income level
            foreach (var bracket in applicableBrackets)
            {
                if (taxableIncome <= bracket.UpperLimit)
                {
                    return bracket.TaxRate;
                }
            }
            
            // If income exceeds all brackets, return the highest rate
            return applicableBrackets.Last().TaxRate;
        }
        
        /// <summary>
        /// Get detailed breakdown of tax calculation by bracket
        /// </summary>
        public static List<TaxBreakdownItem> GetTaxBreakdown(int year, decimal taxableIncome, List<TaxBracket> taxBrackets)
        {
            var breakdown = new List<TaxBreakdownItem>();
            
            if (taxableIncome <= 0)
                return breakdown;
            
            var applicableBrackets = taxBrackets
                .Where(b => b.ValidFromYear == year)
                .OrderBy(b => b.DisplayOrder)
                .ThenBy(b => b.UpperLimit)
                .ToList();
            
            if (applicableBrackets.Count == 0)
                return breakdown;
            
            decimal previousUpperLimit = 0m;
            
            foreach (var bracket in applicableBrackets)
            {
                if (taxableIncome <= previousUpperLimit)
                    break;
                
                decimal bracketIncome = Math.Min(taxableIncome, bracket.UpperLimit) - previousUpperLimit;
                decimal bracketTax = bracketIncome * (bracket.TaxRate / 100m);
                
                // Generate bracket name
                string bracketName;
                if (previousUpperLimit == 0)
                    bracketName = $"0-{bracket.UpperLimit / 1000}K";
                else if (bracket.UpperLimit >= 999999999)
                    bracketName = $"{previousUpperLimit / 1000}K+";
                else
                    bracketName = $"{previousUpperLimit / 1000}K-{bracket.UpperLimit / 1000}K";
                
                breakdown.Add(new TaxBreakdownItem
                {
                    BracketName = bracketName,
                    MinIncome = previousUpperLimit,
                    MaxIncome = bracket.UpperLimit >= 999999999 ? (decimal?)null : bracket.UpperLimit,
                    Rate = bracket.TaxRate,
                    IncomeInBracket = bracketIncome,
                    TaxForBracket = bracketTax
                });
                
                previousUpperLimit = bracket.UpperLimit;
                
                if (taxableIncome <= bracket.UpperLimit)
                    break;
            }
            
            return breakdown;
        }
    }
    
    /// <summary>
    /// Detailed breakdown of tax calculation for a single bracket
    /// </summary>
    public class TaxBreakdownItem
    {
        public string BracketName { get; set; } = string.Empty;
        public decimal MinIncome { get; set; }
        public decimal? MaxIncome { get; set; }
        public decimal Rate { get; set; }
        public decimal IncomeInBracket { get; set; }
        public decimal TaxForBracket { get; set; }
        
        public string RangeFormatted => MaxIncome.HasValue 
            ? $"€{MinIncome:N2} - €{MaxIncome.Value:N2}"
            : $"€{MinIncome:N2}+";
        
        public string IncomeFormatted => $"€{IncomeInBracket:N2}";
        public string TaxFormatted => $"€{TaxForBracket:N2}";
        public string RateFormatted => $"{Rate}%";
    }
}
