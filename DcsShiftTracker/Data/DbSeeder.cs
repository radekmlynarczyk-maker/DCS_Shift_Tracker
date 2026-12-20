using DcsShiftTracker.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Data
{
    /// <summary>
    /// Dane początkowe: role, konta testowe, słownik obszarów i przykładowe wpisy.
    /// Wszystkie dane są fikcyjne i ogólne (brak danych wrażliwych instalacji).
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<AppUser>>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            // 1. Role
            foreach (var role in new[] { "Admin", "Operator", "Technolog" })
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // 2. Użytkownicy testowi
            var admin = await EnsureUser(userManager, "admin", "Mistrz Zmiany", "KONSOLA-00", "Admin123!", "Admin");
            var op1 = await EnsureUser(userManager, "operator1", "Sterowniczy A", "KONSOLA-01", "Operator123!", "Operator");
            var op2 = await EnsureUser(userManager, "operator2", "Sterowniczy B", "KONSOLA-02", "Operator123!", "Operator");
            await EnsureUser(userManager, "technolog1", "Technolog procesu", null, "Technolog123!", "Technolog");

            // Brygady kont testowych (także dla baz utworzonych przed wprowadzeniem brygad)
            await EnsureBrigade(userManager, op1, "A");
            await EnsureBrigade(userManager, op2, "B");

            // 3. Słownik obszarów
            if (!await context.ProcessAreas.AnyAsync())
            {
                context.ProcessAreas.AddRange(
                    new ProcessArea { Name = "Obszar A" },
                    new ProcessArea { Name = "Obszar B" },
                    new ProcessArea { Name = "Obszar C" },
                    new ProcessArea { Name = "Media pomocnicze" });
                await context.SaveChangesAsync();
            }

            // 4. Przykładowe wpisy dla operator1
            if (!await context.ShiftLogs.AnyAsync() && op1 != null)
            {
                var areaA = await context.ProcessAreas.FirstAsync(a => a.Name == "Obszar A");
                var areaB = await context.ProcessAreas.FirstAsync(a => a.Name == "Obszar B");
                var now = DateTime.Now;

                context.ShiftLogs.AddRange(
                    new ShiftLog
                    {
                        TagName = "FIC102", ParameterType = "SP", OldValue = "45.0", NewValue = "52.0", Unit = "m³/h",
                        RequiresRevert = true, IsReverted = false, CreatedAt = now.AddMinutes(-90),
                        ShiftType = ShiftHelper.GetShiftName(now.AddMinutes(-90)), AreaId = areaA.Id, UserId = op1.Id
                    },
                    new ShiftLog
                    {
                        TagName = "TIC045", ParameterType = "OP", OldValue = "30", NewValue = "45", Unit = "%",
                        RequiresRevert = false, IsReverted = false, CreatedAt = now.AddMinutes(-60),
                        ShiftType = ShiftHelper.GetShiftName(now.AddMinutes(-60)), AreaId = areaB.Id, UserId = op1.Id
                    },
                    new ShiftLog
                    {
                        TagName = "PIC008", ParameterType = "MODE", OldValue = "AUTO", NewValue = "MAN",
                        RequiresRevert = true, IsReverted = false, CreatedAt = now.AddMinutes(-30),
                        ShiftType = ShiftHelper.GetShiftName(now.AddMinutes(-30)), AreaId = areaA.Id, UserId = op1.Id,
                        Note = "Praca reczna"
                    });
                await context.SaveChangesAsync();
            }

            // 5. Przykładowe raporty zdania zmiany (archiwum): wczorajsza zmiana dzienna zatwierdzona,
            //    nocna czeka na zatwierdzenie
            if (!await context.HandoverReports.AnyAsync() && op1 != null && op2 != null && admin != null)
            {
                var yesterdayDay = DateTime.Today.AddDays(-1).AddHours(6);
                var yesterdayNight = DateTime.Today.AddDays(-1).AddHours(18);
                context.HandoverReports.AddRange(
                    new HandoverReport
                    {
                        UserId = op1.Id, Brigade = "A", ShiftType = ShiftHelper.Day, ShiftStart = yesterdayDay,
                        SubmittedAt = yesterdayDay.AddHours(11.75),
                        SummaryText = "ZDANIE ZMIANY - Dzienna - operator1\n\nDO PRZYWROCENIA (0):\n- brak\n\n" +
                                      "ZMIANY TRWALE (1):\n- TIC045 SP: 120 -> 118 °C\n\nPRZYWROCONE W TRAKCIE ZMIANY (1):\n- FIC102 SP: wrocono do 45",
                        PendingCount = 0, PermanentCount = 1, RevertedCount = 1,
                        Status = ReportStatus.Approved, ReviewerId = admin.Id,
                        ReviewedAt = yesterdayDay.AddHours(12.25), ReviewComment = "Bez uwag."
                    },
                    new HandoverReport
                    {
                        UserId = op2.Id, Brigade = "B", ShiftType = ShiftHelper.Night, ShiftStart = yesterdayNight,
                        SubmittedAt = yesterdayNight.AddHours(11.8),
                        SummaryText = "ZDANIE ZMIANY - Nocna - operator2\n\nDO PRZYWROCENIA (1):\n- PIC008 MODE: AUTO -> MAN (wrocic do AUTO)\n\n" +
                                      "ZMIANY TRWALE (0):\n- brak\n\nPRZYWROCONE W TRAKCIE ZMIANY (0):\n- brak",
                        PendingCount = 1, PermanentCount = 0, RevertedCount = 0,
                        OperatorNote = "Regulator PIC008 zostawiony w MAN - praca serwisu.",
                        Status = ReportStatus.Submitted
                    });
                await context.SaveChangesAsync();
            }
        }

        private static async Task EnsureBrigade(UserManager<AppUser> um, AppUser user, string brigade)
        {
            if (user == null || user.Brigade != null) return;
            user.Brigade = brigade;
            await um.UpdateAsync(user);
        }

        private static async Task<AppUser> EnsureUser(UserManager<AppUser> um, string login, string fullName,
            string console, string password, string role)
        {
            var user = await um.FindByNameAsync(login);
            if (user != null) return user;

            user = new AppUser
            {
                UserName = login,
                Email = login + "@dcs.local",
                EmailConfirmed = true,
                FullName = fullName,
                ConsoleNumber = console
            };
            var result = await um.CreateAsync(user, password);
            if (!result.Succeeded) return null;
            await um.AddToRoleAsync(user, role);
            return user;
        }
    }
}
