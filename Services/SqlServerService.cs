using Microsoft.Data.SqlClient;
using VillaRentalApp.Models;

namespace VillaRentalApp.Services
{
    public class SqlServerService
    {
        private string _connectionString = "";

        public void SetConnectionString(string server, string database, string username, string password)
        {
            _connectionString = $"Server={server};Database={database};User Id={username};Password={password};TrustServerCertificate=True;";
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        // EXPORT: SQLite → SQL Server
        public async Task<(int platforms, int customers, int nationalities, int reservations)> ExportToSqlServerAsync(SQLiteService sqliteService)
        {
            int platformsExported = 0;
            int customersExported = 0;
            int nationalitiesExported = 0;
            int reservationsExported = 0;

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Export Platforms
            var platforms = await sqliteService.GetPlatformsAsync();
            foreach (var platform in platforms)
            {
                if (!await RecordExistsAsync(connection, "PLATFORMS", "Platform_ID", platform.Platform_ID!))
                {
                    await InsertPlatformAsync(connection, platform);
                    platformsExported++;
                }
            }

            // Export Nationalities
            var nationalities = await sqliteService.GetNationalitiesAsync();
            foreach (var nationality in nationalities)
            {
                if (!await RecordExistsAsync(connection, "NATIONALITIES", "Nat_ID", nationality.Nat_ID))
                {
                    await InsertNationalityAsync(connection, nationality);
                    nationalitiesExported++;
                }
            }

            // Export Customers
            var customers = await sqliteService.GetCustomersAsync();
            foreach (var customer in customers)
            {
                if (!await RecordExistsAsync(connection, "CUSTOMERS", "Custom_ID", customer.Custom_ID))
                {
                    await InsertCustomerAsync(connection, customer);
                    customersExported++;
                }
            }

            // Export Reservations
            var reservations = await sqliteService.GetReservationsAsync();
            foreach (var reservation in reservations)
            {
                if (!await RecordExistsAsync(connection, "RESERVATIONS", "Reser_ID", reservation.Reser_ID))
                {
                    await InsertReservationAsync(connection, reservation);
                    reservationsExported++;
                }
            }

            return (platformsExported, customersExported, nationalitiesExported, reservationsExported);
        }

        // IMPORT: SQL Server → SQLite
        public async Task<(int platforms, int customers, int nationalities, int reservations)> ImportFromSqlServerAsync(SQLiteService sqliteService)
        {
            int platformsImported = 0;
            int customersImported = 0;
            int nationalitiesImported = 0;
            int reservationsImported = 0;

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Import Platforms
            var platforms = await GetPlatformsAsync(connection);
            foreach (var platform in platforms)
            {
                var existing = await sqliteService.GetPlatformByIdAsync(platform.Platform_ID!);
                if (existing == null)
                {
                    await sqliteService.SavePlatformAsync(platform);
                    platformsImported++;
                }
            }

            // Import Nationalities
            var nationalities = await GetNationalitiesAsync(connection);
            foreach (var nationality in nationalities)
            {
                var existing = await sqliteService.GetNationalityByIdAsync(nationality.Nat_ID);
                if (existing == null)
                {
                    await sqliteService.SaveNationalityAsync(nationality);
                    nationalitiesImported++;
                }
            }

            // Import Customers
            var customers = await GetCustomersAsync(connection);
            foreach (var customer in customers)
            {
                var existing = await sqliteService.GetCustomerByIdAsync(customer.Custom_ID);
                if (existing == null)
                {
                    await sqliteService.SaveCustomerAsync(customer);
                    customersImported++;
                }
            }

            // Import Reservations sos sql import
            var reservations = await GetReservationsAsync(connection);
            foreach (var reservation in reservations)
            {
                var existing = await sqliteService.GetReservationByIdAsync(reservation.Reser_ID);
                if (existing == null)
                {
                    await sqliteService.SaveReservationAsync(reservation);
                    reservationsImported++;
                }
            }

            return (platformsImported, customersImported, nationalitiesImported, reservationsImported);
        }

        // Helper methods
        private async Task<bool> RecordExistsAsync(SqlConnection connection, string table, string idColumn, string id)
        {
            var query = $"SELECT COUNT(*) FROM {table} WHERE {idColumn} = @id";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);
            var count = (int)await command.ExecuteScalarAsync();
            return count > 0;
        }

        // INSERT methods
        private async Task InsertPlatformAsync(SqlConnection connection, Models.Platform platform)
        {
            var query = @"INSERT INTO PLATFORMS (Platform_ID, Name, Commission, TaxAble, PaymentWay) 
                         VALUES (@id, @name, @commission, @taxable, @payment)";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", platform.Platform_ID ?? "");
            command.Parameters.AddWithValue("@name", platform.Name);
            command.Parameters.AddWithValue("@commission", platform.Commission);
            command.Parameters.AddWithValue("@taxable", platform.TaxAble);
            command.Parameters.AddWithValue("@payment", platform.PaymentWay);
            await command.ExecuteNonQueryAsync();
        }

        private async Task InsertNationalityAsync(SqlConnection connection, Nationality nationality)
        {
            var query = @"INSERT INTO NATIONALITIES (Nat_ID, Nationallity) 
                         VALUES (@id, @name)";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", nationality.Nat_ID);
            command.Parameters.AddWithValue("@name", nationality.Nationallity);
            await command.ExecuteNonQueryAsync();
        }

        private async Task InsertCustomerAsync(SqlConnection connection, Customer customer)
        {
            var query = @"INSERT INTO CUSTOMERS (Custom_ID, Name, Nat_ID, Email, Phone) 
                         VALUES (@id, @name, @natId, @email, @phone)";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", customer.Custom_ID);
            command.Parameters.AddWithValue("@name", customer.Name);
            command.Parameters.AddWithValue("@natId", customer.Nat_ID ?? "");
            command.Parameters.AddWithValue("@email", customer.Email ?? "");
            command.Parameters.AddWithValue("@phone", customer.Phone ?? "");
            await command.ExecuteNonQueryAsync();
        }

        private async Task InsertReservationAsync(SqlConnection connection, Reservation reservation)
        {
            var query = @"INSERT INTO RESERVATIONS 
                         (Reser_ID, Custom_ID, StartDate, EndDate, Fee, Platform_ID, NumOfVisitors, Notes, 
                          ReservationDay, Comments, Canceled, Kids, AdvancedPayment) 
                         VALUES (@id, @custId, @start, @end, @fee, @platId, @visitors, @notes, 
                                 @resDay, @comments, @canceled, @kids, @advance)";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", reservation.Reser_ID);
            command.Parameters.AddWithValue("@custId", reservation.Custom_ID);
            command.Parameters.AddWithValue("@start", reservation.StartDate);
            command.Parameters.AddWithValue("@end", reservation.EndDate);
            command.Parameters.AddWithValue("@fee", reservation.Fee);
            command.Parameters.AddWithValue("@platId", reservation.Platform_ID);
            command.Parameters.AddWithValue("@visitors", reservation.NumOfVisitors);
            command.Parameters.AddWithValue("@notes", reservation.Notes ?? "");
            command.Parameters.AddWithValue("@resDay", reservation.ReservationDay);
            command.Parameters.AddWithValue("@comments", reservation.Comments ?? "");
            command.Parameters.AddWithValue("@canceled", reservation.Canceled);
            command.Parameters.AddWithValue("@kids", reservation.Kids);
            command.Parameters.AddWithValue("@advance", reservation.AdvancedPayment);
            await command.ExecuteNonQueryAsync();
        }

        // GET methods
        private async Task<List<Models.Platform>> GetPlatformsAsync(SqlConnection connection)
        {
            var platforms = new List<Models.Platform>();
            var query = "SELECT * FROM PLATFORMS";
            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                platforms.Add(new Models.Platform
                {
                    Platform_ID = reader["Platform_ID"].ToString(),
                    Name = reader["Name"].ToString() ?? "",
                    // Commission =  reader["Commission"] != DBNull.Value ? Convert.ToSingle(reader["Commission"]) : 0,
                    Commission = reader["Commission"] != DBNull.Value
             ? Convert.ToDecimal(reader["Commission"])
             : 0m,
                    TaxAble = reader["TaxAble"] != DBNull.Value ? Convert.ToBoolean(reader["TaxAble"]) : true,
                    PaymentWay = reader["PaymentWay"] != DBNull.Value ? Convert.ToInt32(reader["PaymentWay"]) : 0
                });
            }
            return platforms;
        }

        private async Task<List<Nationality>> GetNationalitiesAsync(SqlConnection connection)
        {
            var nationalities = new List<Nationality>();
            var query = "SELECT * FROM NATIONALITIES";
            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                nationalities.Add(new Nationality
                {
                    Nat_ID = reader["Nat_ID"].ToString() ?? "",
                    Nationallity = reader["Nationallity"].ToString() ?? ""
                });
            }
            return nationalities;
        }

        private async Task<List<Customer>> GetCustomersAsync(SqlConnection connection)
        {
            var customers = new List<Customer>();
            var query = "SELECT * FROM CUSTOMERS";
            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                customers.Add(new Customer
                {
                    Custom_ID = reader["Custom_ID"].ToString() ?? "",
                    Name = reader["Name"].ToString() ?? "",
                    Nat_ID = reader["Nat_ID"].ToString(),
                    Email = reader["Email"].ToString(),
                    Phone = reader["Phone"].ToString()
                });
            }
            return customers;
        }

        private async Task<List<Reservation>> GetReservationsAsync(SqlConnection connection)
        {
            var reservations = new List<Reservation>();
            var query = "SELECT * FROM RESERVATIONS";
            using var command = new SqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                /*
                reservations.Add(new Reservation
                {
                    Reser_ID = reader["Reser_ID"].ToString() ?? "",
                    Custom_ID = reader["Custom_ID"].ToString() ?? "",
                    StartDate = Convert.ToDateTime(reader["StartDate"]),
                    EndDate = Convert.ToDateTime(reader["EndDate"]),
                    Fee = Convert.ToDecimal(reader["Fee"]),
                    Platform_ID = reader["Platform_ID"].ToString() ?? "",
                    NumOfVisitors = reader["NumOfVisitors"] != DBNull.Value ? Convert.ToInt32(reader["NumOfVisitors"]) : 0,
                    Notes = reader["Notes"].ToString() ?? "",
                    ReservationDay = reader["ReservationDay"] != DBNull.Value ? Convert.ToDateTime(reader["ReservationDay"]) : DateTime.Now,
                    Comments = reader["Comments"].ToString() ?? "",
                    Canceled = reader["Canceled"] != DBNull.Value ? Convert.ToBoolean(reader["Canceled"]) : false,
                    Kids = reader["Kids"] != DBNull.Value ? Convert.ToInt32(reader["Kids"]) : 0,
                    AdvancedPayment = reader["AdvancedPayment"] != DBNull.Value ? Convert.ToSingle(reader["AdvancedPayment"]) : 0f
                });
                */
                reservations.Add(new Reservation
                {
                    Reser_ID = reader["Reser_ID"].ToString() ?? "",
                    Custom_ID = reader["Custom_ID"].ToString() ?? "",
                    StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                    EndDate = reader.GetDateTime(reader.GetOrdinal("EndDate")),
                    ReservationDay = reader.GetDateTime(reader.GetOrdinal("ReservationDay")),
                   // LastModified  = reader.GetDateTime(reader.GetOrdinal("LastModified")),
                    Fee = reader.GetDecimal(reader.GetOrdinal("Fee")),
                    Platform_ID = reader["Platform_ID"].ToString() ?? "",
                    NumOfVisitors = reader.GetInt32(reader.GetOrdinal("NumOfVisitors")),
                    Notes = reader["Notes"]?.ToString() ?? "",
                    Comments = reader["Comments"]?.ToString() ?? "",
                    Canceled = reader.GetBoolean(reader.GetOrdinal("Canceled")),
                    Kids = reader.GetInt32(reader.GetOrdinal("Kids")),
                    AdvancedPayment = Convert.ToSingle(reader["AdvancedPayment"])
                });











            }
            return reservations;
        }
    }
}
