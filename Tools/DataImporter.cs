using ClosedXML.Excel;
using VillaRentalApp.Models;
using VillaRentalApp.Services;
using Platform = VillaRentalApp.Models.Platform;

namespace VillaRentalApp.Tools
{
    public class DataImporter
    {
        private readonly SQLiteService _sqliteService;
        private readonly AppwriteService _appwriteService;

        public DataImporter(SQLiteService sqliteService, AppwriteService appwriteService)
        {
            _sqliteService = sqliteService;
            _appwriteService = appwriteService;
        }

        public async Task<ImportResult> ImportFromExcelAsync(string filePath)
        {
            var result = new ImportResult();

            try
            {
                using var workbook = new XLWorkbook(filePath);
                var worksheet = workbook.Worksheet(1);

                // Dictionaries to track unique entities
                var nationalitiesDict = new Dictionary<string, Nationality>();
                var platformsDict = new Dictionary<string, Platform>();
                var customersDict = new Dictionary<string, Customer>();

                // Read all rows
                var rows = worksheet.RowsUsed().Skip(1); // Skip header

                foreach (var row in rows)
                {
                    try
                    {
                        // Extract data
                        var nationalityName = row.Cell(5).GetString().Trim();
                        var platformName = row.Cell(6).GetString().Trim();
                        var customerName = row.Cell(8).GetString().Trim();
                        var email = row.Cell(9).GetString().Trim();
                        var phone = row.Cell(10).GetString().Trim();

                        // Create/Get Nationality
                        if (!nationalitiesDict.ContainsKey(nationalityName))
                        {
                            var nationality = new Nationality
                            {
                                Nat_ID = Guid.NewGuid().ToString(),
                                Nationallity = nationalityName,
                                Symbol = GetCountryCode(nationalityName)
                            };
                            nationalitiesDict[nationalityName] = nationality;
                        }

                        // Create/Get Platform
                        if (!platformsDict.ContainsKey(platformName))
                        {
                            var platform = new Platform
                            {
                                Platform_ID = Guid.NewGuid().ToString(),
                                Name = platformName
                            };
                            platformsDict[platformName] = platform;
                        }

                        // Create/Get Customer (use name+email as key)
                        var customerKey = $"{customerName}|{email}";
                        if (!customersDict.ContainsKey(customerKey))
                        {
                            var customer = new Customer
                            {
                                Custom_ID = Guid.NewGuid().ToString(),
                                Name = customerName,
                                Email = email,
                                Phone = phone == "-" ? string.Empty : phone,
                                Nat_ID = nationalitiesDict[nationalityName].Nat_ID
                            };
                            customersDict[customerKey] = customer;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"Row {row.RowNumber()}: Error reading entities - {ex.Message}");
                    }
                }

                // Save to SQLite first
                result.Message = "Saving nationalities...";
                foreach (var nationality in nationalitiesDict.Values)
                {
                    await _sqliteService.SaveNationalityAsync(nationality);
                    result.NationalitiesImported++;
                }

                result.Message = "Saving platforms...";
                foreach (var platform in platformsDict.Values)
                {
                    await _sqliteService.SavePlatformAsync(platform);
                    result.PlatformsImported++;
                }

                result.Message = "Saving customers...";
                foreach (var customer in customersDict.Values)
                {
                    await _sqliteService.SaveCustomerAsync(customer);
                    result.CustomersImported++;
                }

                // Now import reservations
                result.Message = "Saving reservations...";
                rows = worksheet.RowsUsed().Skip(1); // Re-read rows

                foreach (var row in rows)
                {
                    try
                    {
                        var nationalityName = row.Cell(5).GetString().Trim();
                        var platformName = row.Cell(6).GetString().Trim();
                        var customerName = row.Cell(8).GetString().Trim();
                        var email = row.Cell(9).GetString().Trim();
                        var customerKey = $"{customerName}|{email}";

                        var reservation = new Reservation
                        {
                            Reser_ID = Guid.NewGuid().ToString(),
                            StartDate = row.Cell(2).GetDateTime(),
                            EndDate = row.Cell(3).GetDateTime(),
                            Fee = (decimal)row.Cell(4).GetDouble(),
                            Platform_ID = platformsDict[platformName].Platform_ID,
                            Custom_ID = customersDict[customerKey].Custom_ID,
                            NumOfVisitors = (int)row.Cell(7).GetDouble(),
                            Notes = string.Empty
                        };

                        await _sqliteService.SaveReservationAsync(reservation);
                        result.ReservationsImported++;
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"Row {row.RowNumber()}: Error saving reservation - {ex.Message}");
                    }
                }

                // Sync to Appwrite
                result.Message = "Syncing to Appwrite...";
                try
                {
                    foreach (var nationality in nationalitiesDict.Values)
                    {
                        try { await _appwriteService.CreateNationalityAsync(nationality); }
                        catch { /* May already exist */ }
                    }

                    foreach (var platform in platformsDict.Values)
                    {
                        try { await _appwriteService.CreatePlatformAsync(platform); }
                        catch { /* May already exist */ }
                    }

                    foreach (var customer in customersDict.Values)
                    {
                        try { await _appwriteService.CreateCustomerAsync(customer); }
                        catch { /* May already exist */ }
                    }

                    foreach (var customer in customersDict.Values)
                    {
                        var reservations = await _sqliteService.GetReservationsAsync();
                        foreach (var res in reservations.Where(r => r.Custom_ID == customer.Custom_ID))
                        {
                            try { await _appwriteService.CreateReservationAsync(res); }
                            catch { /* May already exist */ }
                        }
                    }

                    result.SyncedToAppwrite = true;
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Appwrite sync error: {ex.Message}");
                    result.SyncedToAppwrite = false;
                }

                result.Success = true;
                result.Message = "Import completed successfully!";
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Import failed: {ex.Message}";
                result.Errors.Add(ex.ToString());
            }

            return result;
        }

        private string GetCountryCode(string nationality)
        {
            return nationality switch
            {
                "France" => "FR",
                "UK" => "GB",
                "USA" => "US",
                "Germany" => "DE",
                "Greece" => "GR",
                "Italy" => "IT",
                "Spain" => "ES",
                "Netherlands" => "NL",
                "Belgium" => "BE",
                "Switzerland" => "CH",
                _ => nationality.Substring(0, Math.Min(2, nationality.Length)).ToUpper()
            };
        }
    }

    public class ImportResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int NationalitiesImported { get; set; }
        public int PlatformsImported { get; set; }
        public int CustomersImported { get; set; }
        public int ReservationsImported { get; set; }
        public bool SyncedToAppwrite { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}
