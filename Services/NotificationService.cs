using Plugin.LocalNotification;
using Plugin.LocalNotification.AndroidOption;
using VillaRentalApp.Models;

namespace VillaRentalApp.Services
{
    public class NotificationService
    {
        private readonly SQLiteService _sqliteService;

        public NotificationService(SQLiteService sqliteService)
        {
            _sqliteService = sqliteService;
        }

        public async Task ScheduleReservationRemindersAsync()
        {
            try
            {
                var reservations = await _sqliteService.GetReservationsAsync();
                var customers = await _sqliteService.GetCustomersAsync();

                // Cancel all existing notifications first
                LocalNotificationCenter.Current.CancelAll();

                int notificationId = 1;
                foreach (var reservation in reservations)
                {
                    // Calculate reminder date (5 days before start)
                    var reminderDate = reservation.StartDate.AddDays(-5);

                    // Only schedule if reminder is in the future
                    if (reminderDate > DateTime.Now)
                    {
                        var customer = customers.FirstOrDefault(c => c.Custom_ID == reservation.Custom_ID);
                        var customerName = customer?.Name ?? "Guest";

                        var notification = new NotificationRequest
                        {
                            NotificationId = notificationId++,
                            Title = "🏠 Επερχόμενη Κράτηση",
                            Description = $"{customerName} - Έναρξη σε 5 ημέρες ({reservation.StartDate:dd/MM/yyyy})",
                            Schedule = new NotificationRequestSchedule
                            {
                                NotifyTime = reminderDate.AddHours(10), // 10:00 AM reminder
                            },
                            Android = new AndroidOptions
                            {
                                ChannelId = "reservations",
                                Priority = AndroidPriority.High,
                                AutoCancel = true
                            }
                        };

                        LocalNotificationCenter.Current.Show(notification);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error scheduling notifications: {ex.Message}");
            }
        }

        public async Task<int> GetScheduledNotificationsCountAsync()
        {
            try
            {
                var pending = await LocalNotificationCenter.Current.GetPendingNotificationList();
                return pending?.Count ?? 0;
            }
            catch
            {
                return 0;
            }
        }

        public Task CancelAllNotificationsAsync()
        {
            LocalNotificationCenter.Current.CancelAll();
            return Task.CompletedTask;
        }
    }
}
