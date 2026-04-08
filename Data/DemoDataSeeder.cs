using Microsoft.EntityFrameworkCore;
using MyMvcApp.Areas.Admin.Models;

namespace MyMvcApp.Data
{
    public static class DemoDataSeeder
    {
        private const string SeedMarkerEmail = "demo.patient.001@seed.local";

        public static async Task EnsureSeededAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            if (await context.Patients.AnyAsync(p => p.Email == SeedMarkerEmail))
            {
                return;
            }

            var dentistIds = await context.Users
                .Where(u => u.Id == "2" || u.Id == "3" || u.Id == "4" || u.Id == "5")
                .Select(u => u.Id)
                .OrderBy(id => id)
                .ToListAsync();

            var servicesList = await context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Id)
                .ToListAsync();

            if (!dentistIds.Any() || !servicesList.Any())
            {
                return;
            }

            var random = new Random(3112025);
            var startDate = new DateTime(2025, 11, 11);
            var endDate = new DateTime(2026, 4, 4);
            var totalDays = (endDate - startDate).Days;

            var ho = new[]
            {
                "Nguyen", "Tran", "Le", "Pham", "Hoang", "Huynh", "Phan", "Vu", "Vo", "Dang",
                "Bui", "Do", "Ho", "Ngo", "Duong", "Ly", "Truong", "Dinh", "Doan", "Cao"
            };

            var dem = new[]
            {
                "An", "Binh", "Chau", "Dung", "Giang", "Hanh", "Hoa", "Hung", "Khanh", "Lan",
                "Linh", "Mai", "Minh", "My", "Nam", "Nga", "Ngoc", "Nhi", "Phuc", "Phong",
                "Phuong", "Quan", "Quynh", "Son", "Tam", "Thao", "Thien", "Thu", "Trang", "Truc",
                "Tuan", "Tuyet", "Van", "Viet", "Yen"
            };

            var streets = new[]
            {
                "Nguyen Trai", "Le Loi", "Vo Van Tan", "Pham Van Dong", "Hai Ba Trung",
                "Cach Mang Thang 8", "Tran Hung Dao", "Dien Bien Phu", "Nguyen Van Cu", "Hoang Van Thu"
            };

            var patients = new List<Patient>(400);
            for (var i = 1; i <= 400; i++)
            {
                var fullName = $"{ho[(i - 1) % ho.Length]} {dem[random.Next(dem.Length)]} {dem[(i * 3) % dem.Length]}";
                var gender = i % 2 == 0 ? "Nữ" : "Nam";

                patients.Add(new Patient
                {
                    FullName = fullName,
                    Email = $"demo.patient.{i:000}@seed.local",
                    PhoneNumber = $"09{(10000000 + i):00000000}",
                    Address = $"{100 + (i % 250)} {streets[i % streets.Length]}, TP.HCM",
                    DateOfBirth = new DateOnly(1980 + (i % 25), (i % 12) + 1, (i % 28) + 1),
                    Gender = gender,
                    MedicalHistory = i % 9 == 0 ? "Tiền sử viêm nướu" : null,
                    Allergies = i % 17 == 0 ? "Dị ứng nhẹ thuốc tê" : null,
                    IsActive = true,
                    CreatedAt = startDate.AddDays(i % 21)
                });
            }

            context.Patients.AddRange(patients);
            await context.SaveChangesAsync();

            var appointments = new List<Appointment>(400);
            var paymentTransactions = new List<PaymentTransaction>();

            for (var i = 0; i < patients.Count; i++)
            {
                var patient = patients[i];
                var service = servicesList[i % servicesList.Count];
                var appointmentDate = startDate.AddDays(random.Next(totalDays + 1));
                var startHour = 8 + (i % 9);
                var startMinute = i % 2 == 0 ? 0 : 30;
                var startTime = new TimeSpan(startHour, startMinute, 0);
                var endTime = startTime.Add(TimeSpan.FromMinutes(service.DurationMinutes));

                var statusRoll = i % 10;
                var status = statusRoll switch
                {
                    <= 5 => "Completed",
                    <= 8 => "Scheduled",
                    _ => "Cancelled"
                };

                var appointment = new Appointment
                {
                    PatientId = patient.Id,
                    PatientName = patient.FullName,
                    DentistId = dentistIds[i % dentistIds.Count],
                    ServiceId = service.Id,
                    AppointmentDate = appointmentDate,
                    StartTime = startTime,
                    EndTime = endTime,
                    Status = status,
                    Notes = i % 7 == 0 ? "Dữ liệu demo sinh tự động" : null,
                    TreatmentType = service.Category,
                    CreatedAt = appointmentDate.AddDays(-Math.Min(7, (i % 5) + 1)),
                    CreatedByUserId = "1",
                    CreatedBy = "DemoSeeder"
                };

                appointments.Add(appointment);
            }

            context.Appointments.AddRange(appointments);
            await context.SaveChangesAsync();

            for (var i = 0; i < appointments.Count; i++)
            {
                var appointment = appointments[i];
                if (appointment.Status != "Completed")
                {
                    continue;
                }

                var amount = servicesList.First(s => s.Id == appointment.ServiceId).Price;
                var paymentMethod = i % 3 == 0 ? "Cash" : "MoMo";
                var paymentStatus = i % 5 == 0 ? "Pending" : "Success";

                paymentTransactions.Add(new PaymentTransaction
                {
                    AppointmentId = appointment.Id,
                    OrderId = $"SEEDED_{appointment.Id}_{appointment.AppointmentDate:yyyyMMdd}",
                    RequestId = Guid.NewGuid().ToString("N"),
                    Amount = amount,
                    PaymentMethod = paymentMethod,
                    Status = paymentStatus,
                    CreatedAt = appointment.AppointmentDate.AddHours(1),
                    CompletedAt = paymentStatus == "Success" ? appointment.AppointmentDate.AddHours(2) : null,
                    CreatedBy = "DemoSeeder",
                    TransactionId = paymentStatus == "Success" ? $"TXN_{appointment.Id:000000}" : null,
                    MoMoTransactionId = paymentMethod == "MoMo" && paymentStatus == "Success" ? $"MOMO_{appointment.Id:000000}" : null,
                    Notes = "Dữ liệu thanh toán demo"
                });
            }

            context.PaymentTransactions.AddRange(paymentTransactions);
            await context.SaveChangesAsync();
        }
    }
}
