using Newtonsoft.Json;
using SQLite;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VillaRentalApp.Models;
using Platform = VillaRentalApp.Models.Platform;



namespace VillaRentalApp.Services
{
    public class SQLiteService
    {
        private SQLiteAsyncConnection? _database;

        public SQLiteService() { }

        #region General
        private async Task InitAsync()
        {
            if (_database != null) return;
            
            try
            {
                //create database 
                // var dbPath = Path.Combine(FileSystem.AppDataDirectory, "SkinVilla.db3");
                //var dbPath = Path.Combine(FileSystem.AppDataDirectory, "Villa.db3");
                var dbPath = Path.Combine(FileSystem.AppDataDirectory, "VillaRent.db3");

                Debug.WriteLine($"[SQLiteService] Initializing database at: {dbPath}");
                
                _database = new SQLiteAsyncConnection(dbPath);
                
                await _database.CreateTableAsync<Reservation>();

                await _database.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Reservation_StartDateUnixMs ON Reservation(StartDateUnixMs)");
                await _database.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Reservation_EndDateUnixMs ON Reservation(EndDateUnixMs)");
                await _database.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Reservation_LastModifiedUnixMs ON Reservation(LastModifiedUnixMs)");
                await _database.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Reservation_Custom_ID ON Reservation(Custom_ID)");
                await _database.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_Reservation_Platform_ID ON Reservation(Platform_ID)");

                await _database.CreateTableAsync<Customer>();
                await _database.CreateTableAsync<Nationality>();
                await _database.CreateTableAsync<Platform>();
                await _database.CreateTableAsync<RentalSettings>();
                await _database.CreateTableAsync<TaxBracket>();
                await _database.CreateTableAsync<SyncSettings>(); // 🆕 Incremental Sync
                await _database.CreateTableAsync<EmailType>(); // 🆕 Email Types
                await _database.CreateTableAsync<EmailTemplate>(); // 🆕 Email Templates

                await _database.CreateTableAsync<Expense>();
                await _database.CreateTableAsync<RecipientGroup>();


                // DELETED: House table

                Debug.WriteLine("[SQLiteService] Database initialized successfully");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SQLiteService] ERROR initializing database: {ex.Message}");
                throw new InvalidOperationException("Failed to initialize database", ex);
            }
        }

        private SQLiteAsyncConnection DB => _database!;
        #endregion

        #region Synchronus 
        
        //  Reservation + Fee + NetFee + Profit 
        public decimal Get_Year_NetAmmountSynch(int YearIs)
        {

            // 1. Αρχικοποίηση (παραμένει Task-based, οπότε την καλούμε "blocking")
            InitAsync().Wait();

            // 2. Παίρνουμε τη ΣΥΓΧΡΟΝΗ σύνδεση από το υπάρχον DB αντικείμενο
            // Αν το DB είναι SQLiteAsyncConnection, χρησιμοποιούμε την GetConnection()
            var syncDB = DB.GetConnection();

            var startDate = new DateTime(YearIs, 1, 1);
            var endDate = new DateTime(YearIs, 12, 31);

            string sqlStr = @"SELECT SUM(COALESCE(RESERVATION.Fee, 0) * (1 - COALESCE(PLATFORM.Commission, 0))) 
                      FROM RESERVATION 
                      INNER JOIN PLATFORM ON RESERVATION.Platform_ID = PLATFORM.Platform_ID 
                      WHERE   RESERVATION.Canceled = 0 AND  RESERVATION.StartDate >= ? AND RESERVATION.StartDate <= ?";

            try
            {
                // 3. Εκτέλεση σύγχρονα με τη χρήση object για ασφάλεια στο casting
                var result = syncDB.ExecuteScalar<decimal>(sqlStr, startDate, endDate);

                // Μετατροπή σε decimal (χειρίζεται σωστά null ή double επιστροφές)
                return result != null ? Convert.ToDecimal(result) : 0m;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Σφάλμα στην ανάκτηση ποσού: {ex.Message}");
                return 0m;
            }
        }

        #endregion

        #region Totals_Ammounts

        public class ReservationYearSummary
        {
            public decimal Fee { get; set; }
            public decimal NetFee { get; set; }
            public decimal TaxAbleAmmount { get; set; }
            public int Rentals { get; set; }
            public int TotalDays { get; set; }

            // Υπολογισμένος φόρος μέσω external function
            public decimal CalculatedTax =>
                VillaRentalApp.Tools.LibraryPage.Ret_RentalTax(TaxAbleAmmount);

            // Κέρδος
            public decimal Profit =>  NetFee - CalculatedTax;

        }

        public async Task<ReservationYearSummary?> GetYearReservationSummaryAsync(int yearIs, bool? canceled = null)
        {
            await InitAsync();

            DateTime startDate = new DateTime(yearIs, 1, 1);
            DateTime endDateExclusive = new DateTime(yearIs + 1, 1, 1);

            long startUnix = new DateTimeOffset(startDate).ToUnixTimeMilliseconds();
            long endUnix = new DateTimeOffset(endDateExclusive).ToUnixTimeMilliseconds();

            string sqlStr = @"
    SELECT
        COALESCE(SUM(RESERVATION.Fee), 0) AS Fee,
        COALESCE(SUM(COALESCE(RESERVATION.Fee, 0) * (1 - COALESCE(PLATFORM.Commission, 0))), 0) AS NetFee,
        COALESCE(SUM(CASE 
                        WHEN PLATFORM.TaxAble = 1 
                        THEN COALESCE(RESERVATION.Fee, 0) * (1 - COALESCE(PLATFORM.Commission, 0))
                        ELSE 0
                     END), 0) AS TaxAbleAmmount,
        COUNT(RESERVATION.Reser_ID) AS Rentals,
        COALESCE(SUM(CAST((RESERVATION.EndDateUnixMs - RESERVATION.StartDateUnixMs) / 86400000 AS INTEGER)), 0) AS TotalDays
    FROM RESERVATION
    INNER JOIN PLATFORM
        ON RESERVATION.Platform_ID = PLATFORM.Platform_ID
    WHERE
        RESERVATION.StartDateUnixMs >= ?
        AND RESERVATION.StartDateUnixMs < ?
        AND (? IS NULL OR RESERVATION.Canceled = ?)";

            var result = await DB.QueryAsync<ReservationYearSummary>(
                sqlStr,
                startUnix,
                endUnix,
                canceled,
                canceled
            );

            return result.FirstOrDefault();
        }

        public async Task<decimal> Get_Year_TaxAbleAmmountAsync(int YearIs)
        {
            await InitAsync();

            var startDate = new DateTime(YearIs, 1, 1);
            var endDate = new DateTime(YearIs, 12, 31);
            decimal ammount = 0;

            string sqlStr = "SELECT  sum(RESERVATION.Fee) as Fee ,        SUM(COALESCE(RESERVATION.Fee, 0) * (1 - COALESCE(PLATFORM.Commission, 0))) as NetFee     ,  sum (enddate -startdate) as TotalDays     " +
                            " FROM RESERVATION  INNER JOIN PLATFORM  ON RESERVATION.Platform_ID = PLATFORM.Platform_ID  " +
                            " WHERE ( (RESERVATION.Canceled ) AND (PLATFORM.TaxAble = 1 ) and ( RESERVATION.StartDate >=  ?  and RESERVATION.StartDate <= ? ) ) ";
            try
            {
                ammount = await DB.ExecuteScalarAsync<decimal>(sqlStr, startDate, endDate);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Το σφάλμα είναι: {ex.Message}");
                // Πιθανότατα θα δεις: "Specified cast is not valid."
            }
            return ammount;
        }

         public async Task<List<Reservation>> GetReservationsByYearAsync( int yearIs, bool? canceled = null)
        {
            await InitAsync();
            var startDate = new DateTime(yearIs, 1, 1);
            var endDate = new DateTime(yearIs, 12, 31);

            string sqlStr = @" SELECT * FROM Reservation
                            WHERE
                                RESERVATION.StartDateUnixMs >= ?
                                AND RESERVATION.StartDateUnixMs < ?
                                AND (? IS NULL OR RESERVATION.Canceled = ?) 
                             ORDER BY
                                Reservation.StartDateUnixMs";

            long startUnix = new DateTimeOffset(startDate).ToUnixTimeMilliseconds();
            long endUnix = new DateTimeOffset(endDate).ToUnixTimeMilliseconds();


            return await DB.QueryAsync<Reservation>( sqlStr,startUnix,endUnix,canceled,canceled);

        }

 
        #endregion



        #region Reservations


        // Φέρνει μια κράτηση με το ID της (για Edit navigation)
        public async Task<Reservation?> GetReservationAsync(string reservationId)
        {
            return await DB.Table<Reservation>()
                            .FirstOrDefaultAsync(r => r.Reser_ID == reservationId);
        }

        // Θέτει IsCancelled = true/false χωρίς να διαγράψει εγγραφή
        public async Task SetReservationCancelledAsync(string reservationId, bool recIsCancelled)
        {
            var res = await GetReservationAsync(reservationId);
            if (res != null)
            {
                res.Canceled = recIsCancelled;
                await DB.UpdateAsync(res);
            }
        }
        public async Task<List<Reservation>> GetReservationsAsync()
        {
            await InitAsync();
            return await DB.Table<Reservation>().ToListAsync();
        }

        public async Task<List<Reservation>> GetFutureReservationsAsync()
        {
            await InitAsync();
            var today = DateTime.Today; // Start of today (00:00:00)
            return await DB.Table<Reservation>()
                .Where(r => r.StartDate >= today)
                .OrderBy(r => r.StartDate)
                .ToListAsync();
        }

        public async Task<List<Reservation>> QueryReservationsAsync(
            int? year = null, int? month = null,
            string? platformId = null, string? nationalityId = null)
        {
            await InitAsync();
            var all = await DB.Table<Reservation>().ToListAsync();
            if (year.HasValue)
                all = month.HasValue
                    ? all.Where(r => r.StartDate.Year == year.Value && r.StartDate.Month == month.Value).ToList()
                    : all.Where(r => r.StartDate.Year == year.Value).ToList();
            if (!string.IsNullOrEmpty(platformId))
                all = all.Where(r => r.Platform_ID == platformId).ToList();
            return all.OrderBy(r => r.StartDate).ToList();
        }

        public async Task<int> SaveReservationAsync(Reservation reservation)
        {
            await InitAsync();
            
            // Update LastModified timestamp for incremental sync
            reservation.LastModified = DateTime.UtcNow;
            
            if (string.IsNullOrEmpty(reservation.Reser_ID))
            {
                reservation.Reser_ID = Guid.NewGuid().ToString();
                return await DB.InsertAsync(reservation);
            }
            var existing = await DB.Table<Reservation>()
                .Where(r => r.Reser_ID == reservation.Reser_ID).FirstOrDefaultAsync();
            return existing != null ? await DB.UpdateAsync(reservation) : await DB.InsertAsync(reservation);
        }

        public async Task<int> DeleteReservationAsync(Reservation reservation)
        {
            Debug.WriteLine("[DeleteReservationAsync] Starting delete");
            Debug.WriteLine($"[DeleteReservationAsync] _database is null: {_database == null}");
            
            await InitAsync();
            
            Debug.WriteLine($"[DeleteReservationAsync] After InitAsync, _database is null: {_database == null}");
            
            if (_database == null)
            {
                throw new InvalidOperationException("Database not initialized. Check InitAsync() execution.");
            }
            
            Debug.WriteLine($"[DeleteReservationAsync] Deleting reservation with ID: {reservation.Reser_ID}");
            var result = await _database.DeleteAsync(reservation);
            Debug.WriteLine($"[DeleteReservationAsync] Delete result: {result}");
            
            return result;
        }

  
        public async Task<List<ReservationQueryResult>> ExecuteReservationsQueryAsync(string? year, string? month, bool? canceled = null)
        {
            await InitAsync();

            year = Tools.LibraryPage.IsValidYear(year, 2090, 1980);
            month = Tools.LibraryPage.IsValidMonth(month);

            string sql = @"SELECT
                        Reservation.Reser_ID AS Reservation_ID,
                        Customer.Name AS CustomerName,
                        Platform.Name AS PlatformName,
                        Nationality.Nationallity AS Nationality,
                        strftime('%Y', Reservation.StartDateUnixMs / 1000, 'unixepoch') AS Year,
                        strftime('%m', Reservation.StartDateUnixMs / 1000, 'unixepoch') AS Month,
                        Reservation.StartDateUnixMs AS StartDateUnixMs,
                        strftime('%m %Y', Reservation.StartDateUnixMs / 1000, 'unixepoch') AS MonthYear,
                        Reservation.NumOfVisitors,
                        Reservation.Kids,
                        CAST((Reservation.EndDateUnixMs - Reservation.StartDateUnixMs) / 86400000 AS INTEGER) AS Days,
                        Reservation.Fee,
                        Reservation.Canceled,
                        Reservation.Fee * (1 - Platform.Commission) AS NetProfit,
                        Platform.TaxAble AS IsTaxAble
                   FROM Reservation
                        INNER JOIN Platform
                            ON Reservation.Platform_ID = Platform.Platform_ID
                        INNER JOIN Customer
                            ON Reservation.Custom_ID = Customer.Custom_ID
                        INNER JOIN Nationality
                            ON Customer.Nat_ID = Nationality.Nat_ID
                   WHERE
                        Reservation.StartDateUnixMs >= ?
                        AND Reservation.StartDateUnixMs < ?
                        AND (? IS NULL OR Reservation.Canceled = ?)
                   ORDER BY
                        Reservation.StartDateUnixMs";

            var range = VillaRentalApp.Tools.LibraryPage.GetDateRange(year, month);

            DateTime startDate = range.StartDate.Date;
            DateTime endDate = range.EndDate.Date.AddDays(1);   

            long startUnix = new DateTimeOffset(startDate).ToUnixTimeMilliseconds();
            long endUnix = new DateTimeOffset(endDate).ToUnixTimeMilliseconds();

            return await DB.QueryAsync<ReservationQueryResult>(
                sql,
                startUnix,
                endUnix,
                canceled,
                canceled
            );
        }
         


        #endregion

        #region Customers

        public async Task<List<Customer>> GetCustomersAsync()
        {
            await InitAsync();
            return await DB.Table<Customer>().ToListAsync();
        }

        public async Task<Customer?> GetCustomerAsync(string customerId)
        {
            await InitAsync();
            return await DB.Table<Customer>().Where(c => c.Custom_ID == customerId).FirstOrDefaultAsync();
        }

        public async Task<int> SaveCustomerAsync(Customer customer)
        {
            await InitAsync();
            
            // Update LastModified timestamp for incremental sync
            customer.LastModified = DateTime.UtcNow;
            
            if (string.IsNullOrEmpty(customer.Custom_ID))
            {
                customer.Custom_ID = Guid.NewGuid().ToString();
                return await DB.InsertAsync(customer);
            }
            var existing = await DB.Table<Customer>().Where(c => c.Custom_ID == customer.Custom_ID).FirstOrDefaultAsync();
            return existing != null ? await DB.UpdateAsync(customer) : await DB.InsertAsync(customer);
        }

        public async Task<int> DeleteCustomerAsync(Customer customer)
        {
            await InitAsync();
            return await DB.DeleteAsync(customer);
        }

        // new items 
        public async Task<List<CustomerFull>> GetCustomersFullAsync()
        {
            await InitAsync();

            string sql = @"SELECT
                        c.Custom_ID,
                        c.Name,
                        n.Nat_ID,
                        c.Email,
                        c.Phone,
                        n.Nationallity,
                        SUM(CASE WHEN r.Canceled = 0 THEN 1 ELSE 0 END) AS Reservations,
                        SUM(CASE WHEN r.Canceled = 1 THEN 1 ELSE 0 END) AS Reser_Canceled,
                        MAX(r.StartDateUnixMs) AS LastResevUnixMs
                   FROM Customer c
                        INNER JOIN Nationality n
                            ON c.Nat_ID = n.Nat_ID
                        LEFT JOIN Reservation r
                            ON r.Custom_ID = c.Custom_ID
                   GROUP BY
                        c.Custom_ID, c.Name, n.Nat_ID, c.Email, c.Phone, n.Nationallity
                  ORDER BY 
                    MAX(r.StartDateUnixMs) DESC ";

            return await DB.QueryAsync<CustomerFull>(sql);
        }

        public async Task<List<Platform>> ExecutePlatformsQueryAsync()
        {
            await InitAsync();
           string sql = @"SELECT DISTINCT
                            Name,
                            Commission,
                            TaxAble,
                            PaymentWay
                        FROM
                            Platform  
                        ORDER BY 
                            Name";

            return await DB.QueryAsync<Platform>(sql);

        }


        #endregion

        #region Nationalities

        public async Task<List<Nationality>> GetNationalitiesAsync()
        {
            await InitAsync();
            return await DB.Table<Nationality>().OrderBy(n => n.Nationallity).ToListAsync();
        }

        public async Task<Nationality?> GetNationalityAsync(string natId)
        {
            await InitAsync();
            return await DB.Table<Nationality>().Where(n => n.Nat_ID == natId).FirstOrDefaultAsync();
        }

        public async Task<int> SaveNationalityAsync(Nationality nationality)
        {
            await InitAsync();
            
            // Update LastModified timestamp for incremental sync
            nationality.LastModified = DateTime.UtcNow;
            
            if (string.IsNullOrEmpty(nationality.Nat_ID))
            {
                nationality.Nat_ID = Guid.NewGuid().ToString();
                return await DB.InsertAsync(nationality);
            }
            var existing = await DB.Table<Nationality>().Where(n => n.Nat_ID == nationality.Nat_ID).FirstOrDefaultAsync();
            return existing != null ? await DB.UpdateAsync(nationality) : await DB.InsertAsync(nationality);
        }

        public async Task<int> DeleteNationalityAsync(Nationality nationality)
        {
            await InitAsync();
            return await DB.DeleteAsync(nationality);
        }

        #endregion

        #region Platforms

        public async Task<List<Platform>> GetPlatformsAsync()
        {
            await InitAsync();
            return await DB.Table<Platform>().OrderBy(p => p.Name).ToListAsync();  // UPDATED field name
        }

        public async Task<Platform?> GetPlatformAsync(string platformId)
        {
            await InitAsync();
            return await DB.Table<Platform>().Where(p => p.Platform_ID == platformId).FirstOrDefaultAsync();
        }

        public async Task<int> SavePlatformAsync(Platform platform)
        {
            await InitAsync();
            
            // Update LastModified timestamp for incremental sync
            platform.LastModified = DateTime.UtcNow;
            
            if (string.IsNullOrEmpty(platform.Platform_ID))
            {
                platform.Platform_ID = Guid.NewGuid().ToString();
                return await DB.InsertAsync(platform);
            }
            var existing = await DB.Table<Platform>().Where(p => p.Platform_ID == platform.Platform_ID).FirstOrDefaultAsync();
            return existing != null ? await DB.UpdateAsync(platform) : await DB.InsertAsync(platform);
        }

        public async Task<int> DeletePlatformAsync(Platform platform)
        {
            await InitAsync();
            return await DB.DeleteAsync(platform);
        }

        #endregion

        // DELETED: Houses region (entire section removed)

        #region Sync

        public async Task SyncFromAppwriteAsync(AppwriteService appwriteService)
        {
            await InitAsync();
            foreach (var n in await appwriteService.GetNationalitiesAsync()) await SaveNationalityAsync(n);
            foreach (var p in await appwriteService.GetPlatformsAsync()) await SavePlatformAsync(p);
            // DELETED: House sync
            foreach (var c in await appwriteService.GetCustomersAsync()) await SaveCustomerAsync(c);
            foreach (var r in await appwriteService.GetReservationsAsync()) await SaveReservationAsync(r);
        }

        public async Task ClearAllDataAsync()
        {
            await InitAsync();
            await DB.DeleteAllAsync<Reservation>();
            await DB.DeleteAllAsync<Customer>();
            await DB.DeleteAllAsync<Nationality>();
            await DB.DeleteAllAsync<Platform>();
            // DELETED: House clear
        }

        #endregion

        #region RentalSettings

        public async Task<RentalSettings> GetRentalSettingsAsync()
        {
            await InitAsync();
            var settings = await DB.Table<RentalSettings>().FirstOrDefaultAsync();
            if (settings == null)
            {
                // Create default settings
                settings = new RentalSettings();
                await DB.InsertAsync(settings);
            }
            return settings;
        }

        public async Task<int> SaveRentalSettingsAsync(RentalSettings settings)
        {
            await InitAsync();
            var existing = await DB.Table<RentalSettings>().FirstOrDefaultAsync();
            if (existing != null)
            {
                settings.Setting_ID = existing.Setting_ID; // Keep same ID
                return await DB.UpdateAsync(settings);
            }
            return await DB.InsertAsync(settings);
        }

        #endregion

        #region Get By ID Methods (for SQL Server sync)

        public async Task<Models.Platform?> GetPlatformByIdAsync(string id)
        {
            await InitAsync();
            return await _database!.Table<Models.Platform>()
                .Where(p => p.Platform_ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task<Nationality?> GetNationalityByIdAsync(string id)
        {
            await InitAsync();
            return await _database!.Table<Nationality>()
                .Where(n => n.Nat_ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task<Customer?> GetCustomerByIdAsync(string id)
        {
            await InitAsync();
            return await _database!.Table<Customer>()
                .Where(c => c.Custom_ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task<Reservation?> GetReservationByIdAsync(string id)
        {
            await InitAsync();
            return await _database!.Table<Reservation>()
                .Where(r => r.Reser_ID == id)
                .FirstOrDefaultAsync();
        }

        #endregion

        #region Tax Brackets

        public  async Task<decimal> Ret_RentalTaxNew(decimal amount, int year)
        {
            var brackets = await GetTaxBracketsForYearAsync(year);

            if (brackets == null || brackets.Count == 0)
                return 0m;

            decimal previous = 0m;
            decimal totalTax = 0m;

            foreach (var bracket in brackets.OrderBy(b => b.UpperLimit))
            {
                decimal limit = bracket.UpperLimit;
                decimal rate = bracket.TaxRate / 100m;

                if (amount <= previous)
                    break;

                decimal taxable = Math.Min(amount - previous, limit - previous);

                totalTax += taxable * rate;

                previous = limit;
            }

            return totalTax;
        }

        public async Task<List<TaxBracket>> GetAllTaxBracketsAsync()
        {
            await InitAsync();
            return await DB.Table<TaxBracket>()
                .OrderBy(b => b.ValidFromYear)
                .ThenBy(b => b.UpperLimit)
                .ToListAsync();
        }
        public async Task DeleteTaxBracketAsync(TaxBracket bracket)
        {
            await InitAsync();
            await DB.DeleteAsync(bracket);
        }
        public async Task<List<TaxBracket>> GetTaxBracketsAsync()
        {
            await InitAsync();
            return await _database!.Table<TaxBracket>()
                .OrderBy(t => t.ValidFromYear)
                .ThenBy(t => t.DisplayOrder)
                .ToListAsync();
        }

        public async Task<List<TaxBracket>> GetTaxBracketsForYearAsync(int year)
        {
            await InitAsync();
            return await _database!.Table<TaxBracket>()
                .Where(t => t.ValidFromYear <= year)
                .OrderBy(t => t.UpperLimit)
                .ToListAsync();
        }

        public async Task<int> SaveTaxBracketAsync(TaxBracket bracket)
        {
            await InitAsync();
            if (string.IsNullOrEmpty(bracket.Bracket_ID))
            {
                bracket.Bracket_ID = Guid.NewGuid().ToString();
                return await _database!.InsertAsync(bracket);
            }
            var existing = await _database!.Table<TaxBracket>()
                .Where(t => t.Bracket_ID == bracket.Bracket_ID)
                .FirstOrDefaultAsync();
            return existing != null 
                ? await _database!.UpdateAsync(bracket) 
                : await _database!.InsertAsync(bracket);
        }

        

        /// <summary>
        /// Calculate tax for given income based on progressive brackets for specific year
        /// Example: Income €25,000 with brackets (10000,15%), (20000,25%), (30000,35%), (40000,45%)
        /// Calculation:
        ///   First €10,000 × 15% = €1,500
        ///   Next €10,000 (10k-20k) × 25% = €2,500
        ///   Next €5,000 (20k-25k) × 35% = €1,750
        ///   Total tax = €5,750
        /// </summary>
        public async Task<decimal> CalculateTaxAsync(decimal income, int year)
        {
            var brackets = await GetTaxBracketsForYearAsync(year);
            if (brackets.Count == 0)
                return 0;

            decimal totalTax = 0;
            decimal previousLimit = 0;

            foreach (var bracket in brackets.OrderBy(b => b.UpperLimit))
            {
                // How much income falls in this bracket?
                decimal bracketIncome = 0;

                if (income > bracket.UpperLimit)
                {
                    // Income exceeds this bracket - tax the full bracket range
                    bracketIncome = bracket.UpperLimit - previousLimit;
                }
                else if (income > previousLimit)
                {
                    // Income falls within this bracket - tax the partial amount
                    bracketIncome = income - previousLimit;
                }

                if (bracketIncome > 0)
                {
                    decimal taxInBracket = bracketIncome * (bracket.TaxRate / 100);
                    totalTax += taxInBracket;
                    
                    System.Diagnostics.Debug.WriteLine($"Bracket €{previousLimit:N0}-€{bracket.UpperLimit:N0} at {bracket.TaxRate}%: €{bracketIncome:N0} × {bracket.TaxRate}% = €{taxInBracket:N2}");
                }

                previousLimit = bracket.UpperLimit;

                // If income doesn't exceed this bracket, we're done
                if (income <= bracket.UpperLimit)
                    break;
            }

            // If income exceeds all brackets, apply last bracket rate to remaining income
            var lastBracket = brackets.OrderByDescending(b => b.UpperLimit).FirstOrDefault();
            if (lastBracket != null && income > lastBracket.UpperLimit)
            {
                decimal remainingIncome = income - lastBracket.UpperLimit;
                decimal remainingTax = remainingIncome * (lastBracket.TaxRate / 100);
                totalTax += remainingTax;
                
                System.Diagnostics.Debug.WriteLine($"Bracket €{lastBracket.UpperLimit:N0}+ at {lastBracket.TaxRate}%: €{remainingIncome:N0} × {lastBracket.TaxRate}% = €{remainingTax:N2}");
            }

            System.Diagnostics.Debug.WriteLine($"Total Tax: €{totalTax:N2}");
            return Math.Round(totalTax, 2);
        }

        #endregion

        #region Sync Settings (Incremental Sync)

        public async Task<SyncSettings> GetSyncSettingsAsync()
        {
            await InitAsync();
            var settings = await DB.Table<SyncSettings>().FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new SyncSettings
                {
                    LastSyncTime = DateTime.MinValue,
                    LastReservationSync = DateTime.MinValue,
                    LastCustomerSync = DateTime.MinValue,
                    LastNationalitySync = DateTime.MinValue,
                    LastPlatformSync = DateTime.MinValue,
                    TotalSyncCount = 0,
                    LastSyncStatus = "Never synced"
                };
                await DB.InsertAsync(settings);
            }
            return settings;
        }

        public async Task UpdateSyncSettingsAsync(SyncSettings settings)
        {
            await InitAsync();
            settings.LastSyncTime = DateTime.UtcNow;
            settings.TotalSyncCount++;
            await DB.UpdateAsync(settings);
        }

        public async Task UpdateLastSyncTimeAsync(string tableName, DateTime syncTime, int recordCount = 0)
        {
            var settings = await GetSyncSettingsAsync();
            
            switch (tableName)
            {
                case "Reservations":
                    settings.LastReservationSync = syncTime;
                    settings.LastSyncStatus = $"Reservations: {recordCount} synced";
                    break;
                case "Customers":
                    settings.LastCustomerSync = syncTime;
                    settings.LastSyncStatus = $"Customers: {recordCount} synced";
                    break;
                case "Nationalities":
                    settings.LastNationalitySync = syncTime;
                    settings.LastSyncStatus = $"Nationalities: {recordCount} synced";
                    break;
                case "Platforms":
                    settings.LastPlatformSync = syncTime;
                    settings.LastSyncStatus = $"Platforms: {recordCount} synced";
                    break;
                default:
                    settings.LastSyncStatus = $"Full sync: {recordCount} records";
                    break;
            }
            
            await UpdateSyncSettingsAsync(settings);
        }

        public async Task<DateTime> GetLastSyncTimeAsync(string tableName)
        {
            var settings = await GetSyncSettingsAsync();
            
            return tableName switch
            {
                "Reservations" => settings.LastReservationSync,
                "Customers" => settings.LastCustomerSync,
                "Nationalities" => settings.LastNationalitySync,
                "Platforms" => settings.LastPlatformSync,
                _ => settings.LastSyncTime
            };
        }

        #endregion

        #region Email Types

        public async Task<List<EmailType>> GetEmailTypesAsync()
        {
            await InitAsync();
            return await DB.Table<EmailType>().Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync();
        }

        public async Task<EmailType?> GetEmailTypeAsync(string typeId)
        {
            await InitAsync();
            return await DB.Table<EmailType>().Where(t => t.EmailType_ID == typeId).FirstOrDefaultAsync();
        }

        public async Task<int> SaveEmailTypeAsync(EmailType emailType)
        {
            await InitAsync();
            emailType.LastModified = DateTime.UtcNow;
            
            var existing = await DB.Table<EmailType>().Where(t => t.EmailType_ID == emailType.EmailType_ID).FirstOrDefaultAsync();
            return existing != null ? await DB.UpdateAsync(emailType) : await DB.InsertAsync(emailType);
        }

        public async Task<int> DeleteEmailTypeAsync(EmailType emailType)
        {
            await InitAsync();
            // Soft delete
            emailType.IsActive = false;
            return await DB.UpdateAsync(emailType);
        }

        #endregion

        #region Email Templates

        public async Task<List<EmailTemplate>> GetEmailTemplatesAsync()
        {
            await InitAsync();
            return await DB.Table<EmailTemplate>().Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync();
        }

        public async Task<List<EmailTemplate>> GetEmailTemplatesByTypeAsync(string typeId)
        {
            await InitAsync();
            return await DB.Table<EmailTemplate>()
                .Where(t => t.IsActive && t.EmailType_ID == typeId)
                .OrderBy(t => t.Name)
                .ToListAsync();
        }

        public async Task<EmailTemplate?> GetEmailTemplateAsync(string templateId)
        {
            await InitAsync();
            return await DB.Table<EmailTemplate>().Where(t => t.Template_ID == templateId).FirstOrDefaultAsync();
        }

        public async Task<int> SaveEmailTemplateAsync(EmailTemplate template)
        {
            await InitAsync();
            template.LastModified = DateTime.UtcNow;
            
            var existing = await DB.Table<EmailTemplate>().Where(t => t.Template_ID == template.Template_ID).FirstOrDefaultAsync();
            return existing != null ? await DB.UpdateAsync(template) : await DB.InsertAsync(template);
        }

        public async Task<int> DeleteEmailTemplateAsync(EmailTemplate template)
        {
            await InitAsync();
            // Soft delete
            template.IsActive = false;
            return await DB.UpdateAsync(template);
        }

        #endregion


        #region Expenses

        // Get all expenses
        public async Task<List<Expense>> GetExpensesAsync()
        {
            await InitAsync();
            return await DB.Table<Expense>().ToListAsync();
        }

        // Save expense
        public async Task SaveExpenseAsync(Expense expense)
        {
            await InitAsync();
            await DB.InsertOrReplaceAsync(expense);
        }

        // Delete expense
        public async Task DeleteExpenseAsync(Expense expense)
        {
            await InitAsync();
            await DB.DeleteAsync(expense);
        }

        public async Task<decimal> ExecuteExpensesTotalPerYear(string? year )
        {
            await InitAsync();

            // Validate inputs
            year = Tools.LibraryPage.IsValidYear(year, 2090, 1980);
            

            // SQL: sum of visitors
            string sql = @" SELECT sum(Amount) FROM Expenses Where DateUnixMs >= ? AND DateUnixMs < ? ";
            // Get date range
            var range = VillaRentalApp.Tools.LibraryPage.GetDateRange(year,null);

            DateTime startDate = range.StartDate.Date;
            DateTime endDate = range.EndDate.Date.AddDays(1); // include full last day

            // Convert to Unix milliseconds
            long startUnix = new DateTimeOffset(startDate).ToUnixTimeMilliseconds();
            long endUnix = new DateTimeOffset(endDate).ToUnixTimeMilliseconds();

            // Execute query
            
            var result = await DB.ExecuteScalarAsync<int?>(
                sql,startUnix,endUnix);

            return result ?? 0;
        }


      

        public async Task<decimal> GetTotalExpensesForYearAsync(int year)
        {
            await InitAsync();

            // Get date range for year
            var startDate = new DateTime(year, 1, 1);
            var endDate = new DateTime(year + 1, 1, 1);

            long startUnix = new DateTimeOffset(startDate).ToUnixTimeMilliseconds();
            long endUnix = new DateTimeOffset(endDate).ToUnixTimeMilliseconds();

            // SQL: sum of expenses for year
            string sql = @"
        SELECT SUM(Amount)
        FROM Expenses
        WHERE
            DateUnixMs >= ?
            AND DateUnixMs < ?";

            // Execute query - return decimal
            var result = await DB.ExecuteScalarAsync<decimal?>(sql, startUnix, endUnix);
            return result ?? 0m;
        }



        #endregion


        #region ReseptionGroup

        public async Task<List<RecipientGroup>> GetRecipientGroupsAsync()
        {
            await InitAsync();
            return await DB.Table<RecipientGroup>().ToListAsync();
        }

        // Save recipient group
        public async Task SaveRecipientGroupAsync(RecipientGroup group)
        {
            await InitAsync();
            await DB.InsertOrReplaceAsync(group);
        }

        // Delete recipient group
        public async Task DeleteRecipientGroupAsync(RecipientGroup group)
        {
            await InitAsync();
            await DB.DeleteAsync(group);
        }



        #endregion
    }
}
