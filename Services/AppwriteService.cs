using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Appwrite;
using Appwrite.Services;
using Appwrite.Models;
using static Appwrite.Query;  // ✅ STATIC for Query methods
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;  // For JObject - absolute serialization control
using VillaRentalApp.Models;
using Platform = VillaRentalApp.Models.Platform;
using IOFile = System.IO.File;
using IOPath = System.IO.Path;

namespace VillaRentalApp.Services
{
    public class AppwriteService
    {
        private readonly Client _client;
        private readonly Account _account;
        private readonly Databases _databases;
        private readonly Storage _storage;

        private const string ENDPOINT = "https://fra.cloud.appwrite.io/v1";
        private const string PROJECT_ID = "thaliaepidavros";
        private const string DATABASE_ID = "villathalia";
        
        private const string RESERVATIONS_COLLECTION_ID = "reservations";
        private const string CUSTOMERS_COLLECTION_ID = "customers";
        private const string NATIONALITIES_COLLECTION_ID = "nationalities";
        private const string PLATFORMS_COLLECTION_ID = "rental_platforms";
        private const string TAXBRACKETS_COLLECTION_ID = "taxbrackets";
        // DELETED: HOUSES_COLLECTION_ID
        private const string BUCKET_ID = "images";

        public AppwriteService()
        {
            _client = new Client()
                .SetEndpoint(ENDPOINT)
                .SetProject(PROJECT_ID);

            _account = new Account(_client);
            _databases = new Databases(_client);
            _storage = new Storage(_client);
        }

        #region Authentication

        public async Task<User> LoginAsync(string email, string password)
        {
            try
            {
                await _account.CreateEmailPasswordSession(email, password);
                return await _account.Get();
            }
            catch (Exception ex)
            {
                throw new Exception($"Login failed: {ex.Message}");
            }
        }

        public async Task<User> SignupAsync(string email, string password, string name)
        {
            try
            {
                return await _account.Create(
                    userId: ID.Unique(),
                    email: email,
                    password: password,
                    name: name);
            }
            catch (Exception ex)
            {
                throw new Exception($"Registration failed: {ex.Message}");
            }
        }

        public async Task LogoutAsync()
        {
            try
            {
                await _account.DeleteSession("current");
            }
            catch (Exception ex)
            {
                throw new Exception($"Logout failed: {ex.Message}");
            }
        }

        public async Task<User?> GetCurrentUserAsync()
        {
            try
            {
                return await _account.Get();
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region Reservations

        public async Task<List<Reservation>> GetReservationsAsync()
        {
            var result = await _databases.ListDocuments(DATABASE_ID, RESERVATIONS_COLLECTION_ID);
            return ParseDocuments<Reservation>(result.Documents);
        }

        public async Task<Reservation> SaveReservationAsync(Reservation reservation)
        {
            // Update LastModified timestamp
            reservation.LastModified = DateTime.UtcNow;
            
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["Custom_ID"] = reservation.Custom_ID,
                ["StartDate"] = reservation.StartDate.ToString("yyyy-MM-dd"),
                ["EndDate"] = reservation.EndDate.ToString("yyyy-MM-dd"),
                ["ReservationDay"] = reservation.ReservationDay.ToString("yyyy-MM-dd"),
                ["Fee"] = reservation.Fee,
                ["AdvancedPayment"] = reservation.AdvancedPayment,
                ["Platform_ID"] = reservation.Platform_ID,
                ["NumOfVisitors"] = reservation.NumOfVisitors,
                ["Kids"] = reservation.Kids,
                ["Canceled"] = reservation.Canceled,
                ["Notes"] = reservation.Notes ?? "",
                ["Comments"] = reservation.Comments ?? "",
                ["LastModified"] = reservation.LastModified.ToString("o") // ISO 8601 format
            };

            try
            {
                // 🎯 STEP 1: Search for existing document by Custom_ID
                var query = Query.Equal("Custom_ID", reservation.Custom_ID);
                var searchResult = await _databases.ListDocuments(
                    DATABASE_ID,
                    RESERVATIONS_COLLECTION_ID,
                    [query]
                );

                if (searchResult.Documents.Count > 0)
                {
                    // ✅ Document exists - UPDATE using Appwrite $id
                    var existingDoc = searchResult.Documents[0];
                    var result = await _databases.UpdateDocument(
                        DATABASE_ID,
                        RESERVATIONS_COLLECTION_ID,
                        existingDoc.Id,  // Use Appwrite's ID!
                        data);
                    Console.WriteLine($"✅ Updated reservation: {reservation.Custom_ID}");
                    return ParseDocument<Reservation>(result);
                }
                else
                {
                    // ✅ Document doesn't exist - CREATE new one
                    var result = await _databases.CreateDocument(
                        DATABASE_ID,
                        RESERVATIONS_COLLECTION_ID,
                        ID.Unique(),
                        data);
                    Console.WriteLine($"✅ Created reservation: {reservation.Custom_ID}");
                    return ParseDocument<Reservation>(result);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Reservation sync error: {ex.Message}");
                throw;
            }
        }

        // Keep old methods for backward compatibility
        public async Task<Reservation> CreateReservationAsync(Reservation reservation)
        {
            return await SaveReservationAsync(reservation);
        }

        public async Task<Reservation> UpdateReservationAsync(Reservation reservation)
        {
            return await SaveReservationAsync(reservation);
        }

        public async Task DeleteReservationAsync(string reservationId)
        {
            await _databases.DeleteDocument(DATABASE_ID, RESERVATIONS_COLLECTION_ID, reservationId);
        }

        #endregion

        #region Customers

        public async Task<List<Customer>> GetCustomersAsync()
        {
            var result = await _databases.ListDocuments(DATABASE_ID, CUSTOMERS_COLLECTION_ID);
            return ParseDocuments<Customer>(result.Documents);
        }

        public async Task<Customer> CreateCustomerAsync(Customer customer)
        {
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["Name"] = customer.Name,
                ["Nat_ID"] = customer.Nat_ID ?? "",
                ["Email"] = customer.Email ?? "",
                ["Phone"] = customer.Phone ?? ""
            };

            var result = await _databases.CreateDocument(
                DATABASE_ID,
                CUSTOMERS_COLLECTION_ID,
                ID.Unique(),
                data);

            return ParseDocument<Customer>(result);
        }

        public async Task<Customer> SaveCustomerAsync(Customer customer)
        {
            // Update LastModified timestamp
            customer.LastModified = DateTime.UtcNow;
            
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["Name"] = customer.Name,
                ["Nat_ID"] = customer.Nat_ID ?? "",
                ["Email"] = customer.Email ?? "",
                ["Phone"] = customer.Phone ?? "",
                ["Custom_ID"] = customer.Custom_ID ?? "",
                ["LastModified"] = customer.LastModified.ToString("o") // ISO 8601 format
            };

            try
            {
                // 🎯 STEP 1: Search for existing document by Custom_ID
                var query = Query.Equal("Custom_ID", customer.Custom_ID);
                var searchResult = await _databases.ListDocuments(
                    DATABASE_ID,
                    CUSTOMERS_COLLECTION_ID,
                    [query]
                );

                if (searchResult.Documents.Count > 0)
                {
                    // ✅ Document exists - UPDATE
                    var existingDoc = searchResult.Documents[0];
                    var result = await _databases.UpdateDocument(
                        DATABASE_ID,
                        CUSTOMERS_COLLECTION_ID,
                        existingDoc.Id,
                        data);
                    Console.WriteLine($"✅ Updated customer: {customer.Name}");
                    return ParseDocument<Customer>(result);
                }
                else
                {
                    // ✅ Document doesn't exist - CREATE
                    var result = await _databases.CreateDocument(
                        DATABASE_ID,
                        CUSTOMERS_COLLECTION_ID,
                        ID.Unique(),
                        data);
                    Console.WriteLine($"✅ Created customer: {customer.Name}");
                    return ParseDocument<Customer>(result);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Customer sync error: {ex.Message}");
                throw;
            }
        }

        public async Task DeleteCustomerAsync(string customerId)
        {
            await _databases.DeleteDocument(
                DATABASE_ID,
                CUSTOMERS_COLLECTION_ID,
                customerId);
        }

        #endregion

        #region Nationalities

        public async Task<List<Nationality>> GetNationalitiesAsync()
        {
            var result = await _databases.ListDocuments(DATABASE_ID, NATIONALITIES_COLLECTION_ID);
            return ParseDocuments<Nationality>(result.Documents);
        }

        public async Task<Nationality> CreateNationalityAsync(Nationality nationality)
        {
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["Nationallity"] = nationality.Nationallity,
                ["Symbol"] = nationality.Symbol ?? ""
            };

            var result = await _databases.CreateDocument(
                DATABASE_ID,
                NATIONALITIES_COLLECTION_ID,
                ID.Unique(),
                data);

            return ParseDocument<Nationality>(result);
        }

        public async Task<Nationality> SaveNationalityAsync(Nationality nationality)
        {
            // Update LastModified timestamp
            nationality.LastModified = DateTime.UtcNow;
            
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["Nationallity"] = nationality.Nationallity,
                ["Symbol"] = nationality.Symbol ?? "",
                ["LastModified"] = nationality.LastModified.ToString("o") // ISO 8601 format
            };

            try
            {
                // 🎯 Search by Nationality name (unique)
                var query = Query.Equal("Nationallity", nationality.Nationallity);
                var searchResult = await _databases.ListDocuments(
                    DATABASE_ID,
                    NATIONALITIES_COLLECTION_ID,
                    [query]
                );

                if (searchResult.Documents.Count > 0)
                {
                    // ✅ Document exists - UPDATE
                    var existingDoc = searchResult.Documents[0];
                    var result = await _databases.UpdateDocument(
                        DATABASE_ID,
                        NATIONALITIES_COLLECTION_ID,
                        existingDoc.Id,
                        data);
                    Console.WriteLine($"✅ Updated nationality: {nationality.Nationallity}");
                    return ParseDocument<Nationality>(result);
                }
                else
                {
                    // ✅ Document doesn't exist - CREATE
                    var result = await _databases.CreateDocument(
                        DATABASE_ID,
                        NATIONALITIES_COLLECTION_ID,
                        ID.Unique(),
                        data);
                    Console.WriteLine($"✅ Created nationality: {nationality.Nationallity}");
                    return ParseDocument<Nationality>(result);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Nationality sync error: {ex.Message}");
                throw;
            }
        }

        public async Task DeleteNationalityAsync(string nationalityId)
        {
            await _databases.DeleteDocument(
                DATABASE_ID,
                NATIONALITIES_COLLECTION_ID,
                nationalityId);
        }

        #endregion

        #region Platforms

        public async Task<List<Platform>> GetPlatformsAsync()
        {
            var result = await _databases.ListDocuments(DATABASE_ID, PLATFORMS_COLLECTION_ID);
            return ParseDocuments<Platform>(result.Documents);
        }

        public async Task<Platform> CreatePlatformAsync(Models.Platform platform)
        {
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["Name"] = platform.Name,
                ["Commission"] = platform.Commission,
                ["TaxAble"] = platform.TaxAble,
                ["PaymentWay"] = platform.PaymentWay
            };

            var result = await _databases.CreateDocument(
                DATABASE_ID,
                PLATFORMS_COLLECTION_ID,
                ID.Unique(),
                data);

            return ParseDocument<Platform>(result);
        }

        public async Task<Platform> SavePlatformAsync(Models.Platform platform)
        {
            // Update LastModified timestamp
            platform.LastModified = DateTime.UtcNow;
            
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["Name"] = platform.Name,
                ["Commission"] = platform.Commission,
                ["TaxAble"] = platform.TaxAble,
                ["PaymentWay"] = platform.PaymentWay,
                ["LastModified"] = platform.LastModified.ToString("o") // ISO 8601 format
            };

            try
            {
                // 🎯 Search by Platform name (unique)
                var query = Query.Equal("Name", platform.Name);
                var searchResult = await _databases.ListDocuments(
                    DATABASE_ID,
                    PLATFORMS_COLLECTION_ID,
                    [query]
                );

                if (searchResult.Documents.Count > 0)
                {
                    // ✅ Document exists - UPDATE
                    var existingDoc = searchResult.Documents[0];
                    var result = await _databases.UpdateDocument(
                        DATABASE_ID,
                        PLATFORMS_COLLECTION_ID,
                        existingDoc.Id,
                        data);
                    Console.WriteLine($"✅ Updated platform: {platform.Name}");
                    return ParseDocument<Platform>(result);
                }
                else
                {
                    // ✅ Document doesn't exist - CREATE
                    var result = await _databases.CreateDocument(
                        DATABASE_ID,
                        PLATFORMS_COLLECTION_ID,
                        ID.Unique(),
                        data);
                    Console.WriteLine($"✅ Created platform: {platform.Name}");
                    return ParseDocument<Platform>(result);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Platform sync error: {ex.Message}");
                throw;
            }
        }

        public async Task DeletePlatformAsync(string platformId)
        {
            await _databases.DeleteDocument(
                DATABASE_ID,
                PLATFORMS_COLLECTION_ID,
                platformId);
        }

        #endregion

        #region TaxBrackets

        public async Task<TaxBracket> SaveTaxBracketAsync(TaxBracket bracket)
        {
            // Use JObject for absolute serialization control
            var data = new JObject
            {
                ["ValidFromYear"] = bracket.ValidFromYear,
                ["UpperLimit"] = bracket.UpperLimit,
                ["TaxRate"] = bracket.TaxRate,
                ["DisplayOrder"] = bracket.DisplayOrder
            };

            try
            {
                var result = await _databases.UpdateDocument(
                    DATABASE_ID,
                    TAXBRACKETS_COLLECTION_ID,
                    bracket.Bracket_ID,
                    data);
                return ParseDocument<TaxBracket>(result);
            }
            catch (AppwriteException ex) when (ex.Code == 404)
            {
                // Document not found, create new one
                Console.WriteLine($"Appwrite 404: Creating new tax bracket");
                var result = await _databases.CreateDocument(
                    DATABASE_ID,
                    TAXBRACKETS_COLLECTION_ID,
                    ID.Unique(),
                    data);
                return ParseDocument<TaxBracket>(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Appwrite Error: {ex.Message}");
                throw;
            }
        }

        public async Task DeleteTaxBracketAsync(string bracketId)
        {
            await _databases.DeleteDocument(
                DATABASE_ID,
                TAXBRACKETS_COLLECTION_ID,
                bracketId);
        }

        public async Task<List<TaxBracket>> GetTaxBracketsAsync()
        {
            var response = await _databases.ListDocuments(
                DATABASE_ID,
                TAXBRACKETS_COLLECTION_ID);
            return ParseDocuments<TaxBracket>(response.Documents);
        }

        #endregion

        // DELETED: Houses region (entire section removed)

        #region Storage

        public async Task<string> UploadImageAsync(string filePath)
        {
            try
            {
                using var fileStream = IOFile.OpenRead(filePath);
                var fileName = IOPath.GetFileName(filePath);
                var mimeType = GetMimeType(filePath);
                
                var file = await _storage.CreateFile(
                    bucketId: BUCKET_ID,
                    fileId: ID.Unique(),
                    file: InputFile.FromStream(fileStream, fileName, mimeType)
                );

                return GetImageUrl(file.Id);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to upload image: {ex.Message}");
            }
        }

        public string GetImageUrl(string fileId)
        {
            return $"{ENDPOINT}/storage/buckets/{BUCKET_ID}/files/{fileId}/view?project={PROJECT_ID}";
        }

        private string GetMimeType(string filePath)
        {
            var ext = IOPath.GetExtension(filePath).ToLowerInvariant();
            return ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }

        #endregion

        #region Incremental Sync Methods

        public async Task<List<Reservation>> GetModifiedReservationsAsync(DateTime since)
        {
            try
            {
                // Query for reservations modified since the given timestamp
                var query = Query.GreaterThan("LastModified", since.ToString("o")); // ISO 8601 format
                var result = await _databases.ListDocuments(
                    DATABASE_ID, 
                    RESERVATIONS_COLLECTION_ID, 
                    [query]
                );
                
                return ParseDocuments<Reservation>(result.Documents);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting modified reservations: {ex.Message}");
                // Fallback to full sync if incremental fails
                return await GetReservationsAsync();
            }
        }

        public async Task<List<Customer>> GetModifiedCustomersAsync(DateTime since)
        {
            try
            {
                var query = Query.GreaterThan("LastModified", since.ToString("o"));
                var result = await _databases.ListDocuments(
                    DATABASE_ID, 
                    CUSTOMERS_COLLECTION_ID, 
                    [query]
                );
                
                return ParseDocuments<Customer>(result.Documents);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting modified customers: {ex.Message}");
                return await GetCustomersAsync();
            }
        }

        public async Task<List<Nationality>> GetModifiedNationalitiesAsync(DateTime since)
        {
            try
            {
                var query = Query.GreaterThan("LastModified", since.ToString("o"));
                var result = await _databases.ListDocuments(
                    DATABASE_ID, 
                    NATIONALITIES_COLLECTION_ID, 
                    [query]
                );
                
                return ParseDocuments<Nationality>(result.Documents);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting modified nationalities: {ex.Message}");
                return await GetNationalitiesAsync();
            }
        }

        public async Task<List<Platform>> GetModifiedPlatformsAsync(DateTime since)
        {
            try
            {
                var query = Query.GreaterThan("LastModified", since.ToString("o"));
                var result = await _databases.ListDocuments(
                    DATABASE_ID, 
                    PLATFORMS_COLLECTION_ID, 
                    [query]
                );
                
                return ParseDocuments<Platform>(result.Documents);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting modified platforms: {ex.Message}");
                return await GetPlatformsAsync();
            }
        }

        #endregion

        #region Helper Methods

        private T ParseDocument<T>(Document document)
        {
            var json = JsonConvert.SerializeObject(document.Data);
            var obj = JsonConvert.DeserializeObject<T>(json);
            
            if (obj == null)
                throw new Exception($"Failed to deserialize document {document.Id}");

            var idProperty = typeof(T).GetProperties()
                .FirstOrDefault(p => p.GetCustomAttributes(typeof(JsonPropertyAttribute), false)
                .Any(a => ((JsonPropertyAttribute)a).PropertyName == "$id"));

            if (idProperty != null)
            {
                idProperty.SetValue(obj, document.Id);
            }

            return obj;
        }

        private List<T> ParseDocuments<T>(List<Document> documents)
        {
            return documents.Select(doc => ParseDocument<T>(doc)).ToList();
        }

        #endregion
    }
}
