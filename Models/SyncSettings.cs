using SQLite;
using System;

namespace VillaRentalApp.Models
{
    [Table("SyncSettings")]
    public class SyncSettings
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public DateTime LastSyncTime { get; set; } = DateTime.MinValue;

        public DateTime LastReservationSync { get; set; } = DateTime.MinValue;

        public DateTime LastCustomerSync { get; set; } = DateTime.MinValue;

        public DateTime LastNationalitySync { get; set; } = DateTime.MinValue;

        public DateTime LastPlatformSync { get; set; } = DateTime.MinValue;

        public int TotalSyncCount { get; set; } = 0;

        public string LastSyncStatus { get; set; } = "Never synced";
    }
}
