using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawsWork.Data;
using System.Security.Claims;

namespace PawsWork.Controllers
{
    [Authorize(Roles = "admin")]
    [Route("api/admin")]
    [ApiController]
    public class AdminApiController : ControllerBase
    {
        private readonly PawsWorkContext _db;
        public AdminApiController(PawsWorkContext db) { _db = db; }

        [HttpGet("dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var todayStart = DateTime.Today;
            var todayEnd = todayStart.AddDays(1);
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            // ── STATS ──
            var totalPets = await _db.Pets.CountAsync();

            var workingToday = await _db.Bookings
                .Where(b => b.WorkDate == today && b.Status == "confirmed")
                .CountAsync();

            var bookingsToday = await _db.Bookings
                .Where(b => b.WorkDate == today && b.Status != "cancelled")
                .CountAsync();

            var revenueMonth = await _db.Transactions
                .Where(t => t.TransactedAt >= monthStart && t.AmountVnd > 0)
                .SumAsync(t => (long?)t.AmountVnd) ?? 0;

            // ── CA LÀM VIỆC HÔM NAY ──
            var todayBookings = await _db.Bookings
                .Where(b => b.WorkDate == today && b.Status != "cancelled")
                .Include(b => b.Pet)
                .Include(b => b.Shift)
                .ToListAsync();

            var shifts = await _db.Shifts.ToListAsync();
            var shiftCapacities = await _db.ShiftCapacities
                .Where(c => c.WorkDate == today)
                .ToListAsync();

            var todayShifts = shifts.Select(s => {
                var cap = shiftCapacities.FirstOrDefault(c => c.ShiftId == s.ShiftId);
                var bks = todayBookings.Where(b => b.ShiftId == s.ShiftId).ToList();
                return new
                {
                    shiftId = s.ShiftId,
                    shiftName = s.ShiftName,
                    startTime = s.StartTime.ToString("HH\\:mm"),
                    endTime = s.EndTime.ToString("HH\\:mm"),
                    booked = bks.Count,
                    maxCapacity = cap?.MaxSlots ?? 20,
                    pets = bks.Select(b => new {
                        id = b.PetId,
                        name = b.Pet.Name,
                        emoji = b.Pet.Species == "cat" ? "🐱"
                              : b.Pet.Species == "dog" ? "🐶"
                              : b.Pet.Species == "rabbit" ? "🐰" : "🐾"
                    })
                };
            });

            // ── CHỜ DUYỆT ──
            var pending = await _db.Pets
                .Where(p => p.Status == "pending")
                .Include(p => p.Owner)
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .Select(p => new {
                    id = p.PetId,
                    name = p.Name,
                    breed = p.Breed,
                    species = p.Species,
                    emoji = p.Species == "cat" ? "🐱"
                          : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰" : "🐾",
                    owner = p.Owner.FullName,
                    submitDate = p.CreatedAt.ToString("dd/MM/yyyy")
                })
                .ToListAsync();

            // ── DOANH THU 7 NGÀY ──
            var last7 = Enumerable.Range(0, 7)
                .Select(i => DateOnly.FromDateTime(DateTime.Today.AddDays(-6 + i)))
                .ToList();

            var txLast7 = await _db.Transactions
                .Where(t => t.TransactedAt >= DateTime.Today.AddDays(-6) && t.AmountVnd > 0)
                .ToListAsync();

            var revenueChart = last7.Select(d => new {
                label = d.DayOfWeek switch
                {
                    DayOfWeek.Monday => "T2",
                    DayOfWeek.Tuesday => "T3",
                    DayOfWeek.Wednesday => "T4",
                    DayOfWeek.Thursday => "T5",
                    DayOfWeek.Friday => "T6",
                    DayOfWeek.Saturday => "T7",
                    _ => "CN"
                },
                value = txLast7
                    .Where(t => DateOnly.FromDateTime(t.TransactedAt) == d)
                    .Sum(t => t.AmountVnd)
            });

            // ── LOW RATING ──
            var petIds = await _db.Pets.Select(p => p.PetId).ToListAsync();
            var ratings = await _db.PetRatings.ToListAsync();
            var avgRatings = petIds
                .Select(id => new {
                    petId = id,
                    avg = ratings.Where(r => r.PetId == id).Any()
                        ? ratings.Where(r => r.PetId == id).Average(r => (double)r.Stars)
                        : -1
                })
                .Where(x => x.avg > 0 && x.avg < 2.5)
                .Select(x => x.petId)
                .ToList();

            var lowRatingPets = await _db.Pets
                .Where(p => avgRatings.Contains(p.PetId))
                .Include(p => p.Owner)
                .Include(p => p.PetRatings)
                .Take(5)
                .Select(p => new {
                    id = p.PetId,
                    name = p.Name,
                    breed = p.Breed,
                    owner = p.Owner.FullName,
                    emoji = p.Species == "cat" ? "🐱"
                          : p.Species == "dog" ? "🐶" : "🐾",
                    rating = p.PetRatings.Any()
                        ? Math.Round(p.PetRatings.Average(r => (double)r.Stars), 1)
                        : 0,
                    totalReviews = p.PetRatings.Count,
                    latestReview = p.PetRatings
                        .OrderByDescending(r => r.RatedAt)
                        .Select(r => r.Review)
                        .FirstOrDefault() ?? ""
                })
                .ToListAsync();

            // ── RECENT ACTIVITY ──
            var recentActivity = await _db.ActivityLogs
                .Where(a => a.LoggedAt >= todayStart && a.LoggedAt < todayEnd)
                .Include(a => a.Pet).ThenInclude(p => p.Owner)
                .OrderByDescending(a => a.LoggedAt)
                .Take(10)
                .Select(a => new {
                    time = a.LogTime.ToString("HH\\:mm"),
                    eventType = a.Title,
                    petName = a.Pet.Name,
                    petEmoji = a.Pet.Species == "cat" ? "🐱"
                             : a.Pet.Species == "dog" ? "🐶" : "🐾",
                    ownerName = a.Pet.Owner.FullName,
                    status = a.ActivityType,
                    activityType = a.ActivityType
                })
                .ToListAsync();

            // ── ADMIN NAME ──
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var adminName = "";
            if (userIdStr != null)
            {
                var admin = await _db.Users.FindAsync(int.Parse(userIdStr));
                adminName = admin?.FullName?.Split(' ').Last() ?? "Admin";
            }

            return Ok(new
            {
                adminName,
                stats = new { totalPets, workingToday, bookingsToday, revenueMonth },
                todayShifts,
                pending,
                revenueChart,
                lowRatingPets,
                recentActivity
            });
        }

        // ── QUICK APPROVE ──
        [HttpPut("pets/{id}/approve")]
        public async Task<IActionResult> ApprovePet(int id)
        {
            var pet = await _db.Pets.FindAsync(id);
            if (pet == null) return NotFound();
            pet.Status = "working";
            pet.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            return Ok(new { message = $"Đã duyệt {pet.Name}" });
        }

        [HttpPut("pets/{id}/reject")]
        public async Task<IActionResult> RejectPet(int id)
        {
            var pet = await _db.Pets.FindAsync(id);
            if (pet == null) return NotFound();
            pet.Status = "rejected";
            pet.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            return Ok(new { message = $"Đã từ chối {pet.Name}" });
        }

        // ═══ REPORTS ═══

        [HttpGet("reports")]
        public async Task<IActionResult> Reports([FromQuery] int? year, [FromQuery] int? month)
        {
            var now = DateTime.Today;
            year ??= now.Year;
            month ??= now.Month;

            var monthStart = new DateTime(year.Value, month.Value, 1);
            var monthEnd = monthStart.AddMonths(1);
            var prevMonthStart = monthStart.AddMonths(-1);

            // Stats tháng hiện tại
            var revenueMonth = await _db.Transactions
                .Where(t => t.TransactedAt >= monthStart && t.TransactedAt < monthEnd && t.AmountVnd > 0)
                .SumAsync(t => (long?)t.AmountVnd) ?? 0;

            var revenuePrev = await _db.Transactions
                .Where(t => t.TransactedAt >= prevMonthStart && t.TransactedAt < monthStart && t.AmountVnd > 0)
                .SumAsync(t => (long?)t.AmountVnd) ?? 0;

            var activePets = await _db.Pets
                .CountAsync(p => p.Status == "working" || p.Status == "staying");

            var totalBookings = await _db.Bookings
                .CountAsync(b => b.WorkDate >= DateOnly.FromDateTime(monthStart)
                              && b.WorkDate < DateOnly.FromDateTime(monthEnd)
                              && b.Status != "cancelled");

            var ratings = await _db.PetRatings
                .Where(r => r.RatedAt >= monthStart && r.RatedAt < monthEnd)
                .ToListAsync();
            double avgRating = ratings.Any() ? Math.Round(ratings.Average(r => (double)r.Stars), 1) : 0;

            // Doanh thu 6 tháng gần nhất
            var last6Months = Enumerable.Range(0, 6)
                .Select(i => monthStart.AddMonths(-5 + i))
                .ToList();

            var txAll = await _db.Transactions
                .Where(t => t.TransactedAt >= last6Months.First() && t.AmountVnd > 0)
                .ToListAsync();

            var revenueChart = last6Months.Select(m => new {
                label = $"T{m.Month}",
                value = txAll.Where(t => t.TransactedAt.Year == m.Year && t.TransactedAt.Month == m.Month)
                             .Sum(t => t.AmountVnd)
            });

            // Phân bổ loài
            var speciesGroups = await _db.Pets
                .Where(p => p.Status == "working" || p.Status == "staying")
                .GroupBy(p => p.Species)
                .Select(g => new { species = g.Key, count = g.Count() })
                .ToListAsync();

            // Top 5 thú cưng làm nhiều nhất
            var top5 = await _db.Bookings
                .Where(b => b.WorkDate >= DateOnly.FromDateTime(monthStart)
                         && b.WorkDate < DateOnly.FromDateTime(monthEnd)
                         && b.Status == "confirmed")
                .Include(b => b.Pet).ThenInclude(p => p.Owner)
                .Include(b => b.Pet).ThenInclude(p => p.PetRatings)
                .GroupBy(b => b.PetId)
                .Select(g => new {
                    petId = g.Key,
                    shifts = g.Count(),
                    totalCost = g.Sum(b => b.CostVnd),
                    pet = g.First().Pet
                })
                .OrderByDescending(x => x.shifts)
                .Take(5)
                .ToListAsync();

            return Ok(new
            {
                stats = new
                {
                    revenueMonth,
                    revenuePrev,
                    revenueChange = revenuePrev > 0
                        ? Math.Round((double)(revenueMonth - revenuePrev) / revenuePrev * 100, 1)
                        : 0,
                    activePets,
                    totalBookings,
                    avgRating
                },
                revenueChart,
                speciesGroups,
                top5 = top5.Select((x, i) => new {
                    rank = i + 1,
                    id = x.petId,
                    name = x.pet.Name,
                    breed = x.pet.Breed,
                    species = x.pet.Species,
                    emoji = x.pet.Species == "cat" ? "🐱"
                          : x.pet.Species == "dog" ? "🐶"
                          : x.pet.Species == "rabbit" ? "🐰" : "🐾",
                    owner = x.pet.Owner.FullName,
                    shifts = x.shifts,
                    totalHours = x.shifts * 4,
                    totalCost = x.totalCost,
                    rating = x.pet.PetRatings.Any()
                        ? Math.Round(x.pet.PetRatings.Average(r => (double)r.Stars), 1)
                        : 0
                })
            });
        }

        // ═══ APPROVAL ═══

        [HttpGet("approval")]
        public async Task<IActionResult> GetApproval([FromQuery] string status = "pending")
        {
            var query = _db.Pets.Include(p => p.Owner).AsQueryable();

            if (status == "approved")
                query = query.Where(p => p.Status == "working" || p.Status == "staying");
            else if (status == "rejected")
                query = query.Where(p => p.Status == "rejected");
            else
                query = query.Where(p => p.Status == "pending");

            var pets = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            var counts = new
            {
                pending = await _db.Pets.CountAsync(p => p.Status == "pending"),
                approved = await _db.Pets.CountAsync(p => p.Status == "working" || p.Status == "staying"),
                rejected = await _db.Pets.CountAsync(p => p.Status == "rejected")
            };

            return Ok(new
            {
                counts,
                pets = pets.Select(p => new {
                    id = p.PetId,
                    name = p.Name,
                    breed = p.Breed,
                    species = p.Species,
                    ageMonths = p.AgeMonths,
                    ageDisplay = p.AgeMonths >= 12 ? $"{p.AgeMonths / 12} tuổi" : $"{p.AgeMonths} tháng",
                    emoji = p.Species == "cat" ? "🐱"
                          : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰" : "🐾",
                    owner = p.Owner.FullName,
                    ownerEmail = p.Owner.Email,
                    ownerPhone = p.Owner.PhoneNumber ?? "",
                    submitDate = p.CreatedAt.ToString("dd/MM/yyyy"),
                    health = p.Health,
                    vaccinated = p.Vaccinated,
                    status = p.Status,
                    notes = p.Notes ?? "",
                    weight = p.WeightKg ?? 0,
                    color = p.Color ?? "",
                    photoUrl = p.PhotoUrl ?? ""
                })
            });
        }

        [HttpGet("pets")]
        public async Task<IActionResult> GetAllPets([FromQuery] string status = "all")
        {
            var query = _db.Pets.Include(p => p.Owner).Include(p => p.PetRatings).AsQueryable();

            if (status != "all")
            {
                if (status == "approved")
                    query = query.Where(p => p.Status == "working" || p.Status == "staying");
                else
                    query = query.Where(p => p.Status == status);
            }

            var pets = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();

            var counts = new
            {
                all = await _db.Pets.CountAsync(),
                working = await _db.Pets.CountAsync(p => p.Status == "working" || p.Status == "staying"),
                pending = await _db.Pets.CountAsync(p => p.Status == "pending"),
                rejected = await _db.Pets.CountAsync(p => p.Status == "rejected")
            };

            return Ok(new
            {
                counts,
                pets = pets.Select(p => new {
                    id = p.PetId,
                    name = p.Name,
                    breed = p.Breed,
                    species = p.Species,
                    ageDisplay = p.AgeMonths >= 12 ? $"{p.AgeMonths / 12} tuổi" : $"{p.AgeMonths} tháng",
                    gender = p.Gender,
                    weight = p.WeightKg ?? 0,
                    color = p.Color ?? "",
                    notes = p.Notes ?? "",
                    health = p.Health,
                    vaccinated = p.Vaccinated,
                    status = p.Status,
                    photoUrl = p.PhotoUrl ?? "",
                    owner = p.Owner.FullName,
                    ownerEmail = p.Owner.Email,
                    submitDate = p.CreatedAt.ToString("dd/MM/yyyy"),
                    emoji = p.Species == "cat" ? "🐱"
                          : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰"
                          : p.Species == "hamster" ? "🐹" : "🐾",
                    rating = p.PetRatings.Any()
                        ? Math.Round(p.PetRatings.Average(r => (double)r.Stars), 1)
                        : 0,
                    totalReviews = p.PetRatings.Count,
                    reviews = p.PetRatings
                        .OrderByDescending(r => r.RatedAt)
                        .Take(5)
                        .Select(r => new {
                            stars = r.Stars,
                            text = r.Review ?? "",
                            guest = r.ReviewerName ?? "Ẩn danh",
                            date = r.RatedAt.ToString("dd/MM")
                        })
                })
            });
        }

        // GET /api/admin/profile
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            var user = await _db.Users.FindAsync(int.Parse(userIdStr));
            if (user == null) return NotFound();
            return Ok(new { fullName = user.FullName, email = user.Email });
        }

        // GET /api/admin/badges — đếm số badge sidebar
        [HttpGet("badges")]
        public async Task<IActionResult> GetBadges()
        {
            var totalPets = await _db.Pets.CountAsync();
            var pendingPets = await _db.Pets.CountAsync(p => p.Status == "pending");

            var petIds = await _db.Pets.Select(p => p.PetId).ToListAsync();
            var ratings = await _db.PetRatings.ToListAsync();
            var lowRatingPets = petIds.Count(id => {
                var avg = ratings.Where(r => r.PetId == id).Any()
                    ? ratings.Where(r => r.PetId == id).Average(r => (double)r.Stars)
                    : -1;
                return avg > 0 && avg < 2.5;
            });

            var unpaidInvoices = await _db.Transactions
                .CountAsync(t => t.Status == "pending" && t.AmountVnd < 0);

            return Ok(new { totalPets, pendingPets, lowRatingPets, unpaidInvoices });
        }

        // GET /api/admin/notifications
        [HttpGet("notifications")]
        public async Task<IActionResult> GetNotifications()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var notifs = await _db.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(20)
                .Select(n => new {
                    id = n.NotifId,
                    icon = n.Icon,
                    title = n.Title,
                    message = n.Message ?? "",
                    isRead = n.IsRead,
                    redirectUrl = n.RedirectUrl ?? "",
                    time = n.CreatedAt
                })
                .ToListAsync();

            return Ok(new { notifs, unreadCount = notifs.Count(n => !n.isRead) });
        }

        // PUT /api/admin/notifications/{id}/read
        [HttpPut("notifications/{id}/read")]
        public async Task<IActionResult> ReadNotif(int id)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);
            var n = await _db.Notifications.FirstOrDefaultAsync(x => x.NotifId == id && x.UserId == userId);
            if (n == null) return NotFound();
            n.IsRead = true;
            await _db.SaveChangesAsync();
            return Ok();
        }

        // PUT /api/admin/notifications/read-all
        [HttpPut("notifications/read-all")]
        public async Task<IActionResult> ReadAllNotifs()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);
            var unread = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
            unread.ForEach(n => n.IsRead = true);
            await _db.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("low-rating")]
        public async Task<IActionResult> GetLowRating()
        {
            var pets = await _db.Pets
                .Include(p => p.Owner)
                .Include(p => p.PetRatings)
                .Where(p => p.PetRatings.Any())
                .ToListAsync();

            var lowRating = pets
                .Select(p => new {
                    pet = p,
                    avg = p.PetRatings.Average(r => (double)r.Stars)
                })
                .Where(x => x.avg < 2.5)
                .OrderBy(x => x.avg)
                .ToList();

            return Ok(lowRating.Select(x => {
                var p = x.pet;
                return new
                {
                    id = p.PetId,
                    name = p.Name,
                    breed = p.Breed,
                    species = p.Species,
                    emoji = p.Species == "cat" ? "🐱" : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰" : p.Species == "hamster" ? "🐹" : "🐾",
                    owner = p.Owner.FullName,
                    ownerEmail = p.Owner.Email,
                    status = p.Status,
                    rating = Math.Round(x.avg, 1),
                    totalReviews = p.PetRatings.Count,
                    reviews = p.PetRatings
                        .OrderByDescending(r => r.RatedAt)
                        .Take(3)
                        .Select(r => new {
                            stars = r.Stars,
                            text = r.Review ?? "",
                            guest = r.ReviewerName ?? "Ẩn danh",
                            date = r.RatedAt.ToString("dd/MM")
                        })
                };
            }));
        }

        [HttpPut("pets/{id}/suspend")]
        public async Task<IActionResult> SuspendPet(int id)
        {
            var pet = await _db.Pets.FindAsync(id);
            if (pet == null) return NotFound();
            pet.Status = "rejected";
            pet.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            return Ok(new { message = $"Đã ngừng hợp tác với {pet.Name}" });
        }

        [HttpGet("schedule")]
        public async Task<IActionResult> GetSchedule([FromQuery] int weekOffset = 0)
        {
            var monday = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek + 1 + weekOffset * 7);
            var weekDates = Enumerable.Range(0, 5)
                .Select(i => DateOnly.FromDateTime(monday.AddDays(i)))
                .ToList();

            var bookings = await _db.Bookings
                .Where(b => b.WorkDate >= weekDates.First()
                         && b.WorkDate <= weekDates.Last()
                         && b.Status != "cancelled")
                .Include(b => b.Pet).ThenInclude(p => p.Owner)
                .Include(b => b.Shift)
                .ToListAsync();

            var shifts = await _db.Shifts.OrderBy(s => s.ShiftId).ToListAsync();

            // Phát hiện xung đột
            var conflicts = bookings
                .GroupBy(b => new { b.PetId, b.WorkDate, b.ShiftId })
                .Where(g => g.Count() > 1)
                .Select(g => $"{g.Key.WorkDate:yyyy-MM-dd}-{g.Key.ShiftId}")
                .ToList();

            return Ok(new
            {
                weekStart = monday.ToString("dd/MM/yyyy"),
                weekEnd = monday.AddDays(4).ToString("dd/MM/yyyy"),
                days = weekDates.Select((d, i) => new {
                    label = new[] { "T2", "T3", "T4", "T5", "T6" }[i],
                    date = d.ToString("dd/MM"),
                    dateStr = d.ToString("yyyy-MM-dd")
                }),
                shifts = shifts.Select(s => new {
                    id = s.ShiftId,
                    label = s.ShiftName,
                    time = $"{s.StartTime:HH\\:mm}–{s.EndTime:HH\\:mm}"
                }),
                bookings = bookings.Select(b => new {
                    id = b.BookingId,
                    petId = b.PetId,
                    petName = b.Pet.Name,
                    species = b.Pet.Species,
                    emoji = b.Pet.Species == "cat" ? "🐱"
                            : b.Pet.Species == "dog" ? "🐶"
                            : b.Pet.Species == "rabbit" ? "🐰" : "🐾",
                    owner = b.Pet.Owner.FullName,
                    shiftId = b.ShiftId,
                    dateStr = b.WorkDate.ToString("yyyy-MM-dd"),
                    status = b.Status,
                    isConflict = conflicts.Contains($"{b.WorkDate:yyyy-MM-dd}-{b.ShiftId}")
                }),
                conflicts
            });
        }

        [HttpGet("whoami")]
        public IActionResult WhoAmI()
        {
            return Ok(new
            {
                userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                role = User.FindFirstValue(ClaimTypes.Role),
                name = User.FindFirstValue(ClaimTypes.Name)
            });
        }

        [HttpGet("activity-logs")]
        public async Task<IActionResult> GetActivityLogs([FromQuery] int? petId)
        {
            var today = DateTime.Today;
            var query = _db.ActivityLogs
                .Where(a => a.LoggedAt >= today && a.LoggedAt < today.AddDays(1))
                .Include(a => a.Pet).ThenInclude(p => p.Owner)
                .AsQueryable();

            if (petId.HasValue)
                query = query.Where(a => a.PetId == petId.Value);

            var logs = await query.OrderByDescending(a => a.LogTime).ToListAsync();

            var todayDate = DateOnly.FromDateTime(today);
            var workingPetIds = await _db.Bookings
                .Where(b => b.WorkDate == todayDate && b.Status == "confirmed")
                .Select(b => b.PetId).Distinct().ToListAsync();

            var workingPets = await _db.Pets
                .Where(p => workingPetIds.Contains(p.PetId))
                .Include(p => p.Owner)
                .Select(p => new {
                    id = p.PetId,
                    name = p.Name,
                    species = p.Species,
                    owner = p.Owner.FullName,
                    emoji = p.Species == "cat" ? "🐱"
                          : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰" : "🐾"
                }).ToListAsync();

            return Ok(new
            {
                workingPets,
                logs = logs.Select(a => new {
                    id = a.LogId,
                    petId = a.PetId,
                    petName = a.Pet.Name,
                    owner = a.Pet.Owner.FullName,
                    emoji = a.Pet.Species == "cat" ? "🐱"
                          : a.Pet.Species == "dog" ? "🐶" : "🐾",
                    type = a.ActivityType,
                    time = a.LogTime.ToString("HH\\:mm"),
                    title = a.Title,
                    desc = a.Description ?? "",
                    hasReview = a.HasReview
                })
            });
        }

        [HttpPost("activity-logs")]
        public async Task<IActionResult> AddActivityLog([FromBody] AddActivityLogRequest req)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var booking = await _db.Bookings
                .FirstOrDefaultAsync(b => b.PetId == req.PetId
                                       && b.WorkDate == today
                                       && b.Status == "confirmed");
            if (booking == null)
                return BadRequest(new { message = "Thú cưng này không có lịch hôm nay!" });

            var log = new PawsWork.Models.ActivityLog
            {
                BookingId = booking.BookingId,
                PetId = req.PetId,
                ActivityType = req.ActivityType,
                LogTime = TimeOnly.Parse(req.LogTime),
                Title = req.Title,
                Description = req.Description,
                HasReview = false,
                LoggedAt = DateTime.Now
            };

            _db.ActivityLogs.Add(log);
            await _db.SaveChangesAsync();
            return Ok(new { id = log.LogId, message = "Đã thêm nhật ký!" });
        }

        [HttpDelete("activity-logs/{id}")]
        public async Task<IActionResult> DeleteActivityLog(int id)
        {
            var log = await _db.ActivityLogs.FindAsync(id);
            if (log == null) return NotFound();
            _db.ActivityLogs.Remove(log);
            await _db.SaveChangesAsync();
            return Ok();
        }

        // ═══ PAYMENTS ═══
        [HttpGet("payments")]
        public async Task<IActionResult> GetPayments([FromQuery] string status = "all")
        {
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            var query = _db.Transactions
                .Include(t => t.Booking).ThenInclude(b => b.Pet).ThenInclude(p => p.Owner)
                .Include(t => t.Booking).ThenInclude(b => b.Shift)
                .Where(t => t.TransactedAt >= monthStart)
                .AsQueryable();

            if (status != "all")
                query = query.Where(t => t.Status == status);

            var txs = await query.OrderByDescending(t => t.TransactedAt).ToListAsync();

            var counts = new
            {
                paid = txs.Count(t => t.Status == "completed"),
                pending = txs.Count(t => t.Status == "pending"),
                overdue = txs.Count(t => t.Status == "overdue"),
                total = txs.Sum(t => Math.Abs(t.AmountVnd))
            };

            return Ok(new
            {
                counts,
                invoices = txs.Select((t, i) => new {
                    id = $"INV-{t.TransactionId:D3}",
                    txId = t.TransactionId,
                    shift = t.Booking?.Shift?.ShiftName ?? "—",
                    pet = t.Booking?.Pet?.Name ?? "—",
                    petEmoji = t.Booking?.Pet?.Species == "cat" ? "🐱"
                             : t.Booking?.Pet?.Species == "dog" ? "🐶" : "🐾",
                    owner = t.Booking?.Pet?.Owner?.FullName ?? "—",
                    date = t.TransactedAt.ToString("dd/MM/yyyy"),
                    amount = Math.Abs(t.AmountVnd),
                    foodCost = 0,
                    status = t.Status,
                    paidAt = t.Status == "completed" ? t.TransactedAt.ToString("dd/MM/yyyy") : ""
                })
            });
        }

        [HttpPut("payments/{id}/mark-paid")]
        public async Task<IActionResult> MarkPaid(int id)
        {
            var tx = await _db.Transactions.FindAsync(id);
            if (tx == null) return NotFound();
            tx.Status = "completed";
            await _db.SaveChangesAsync();
            return Ok(new { message = "Đã xác nhận thanh toán" });
        }

        // ═══ PAYROLL ═══
        [HttpGet("payroll")]
        public async Task<IActionResult> GetPayroll([FromQuery] int? year, [FromQuery] int? month)
        {
            var now = DateTime.Today;
            year ??= now.Year;
            month ??= now.Month;

            var monthStart = DateOnly.FromDateTime(new DateTime(year.Value, month.Value, 1));
            var monthEnd = monthStart.AddMonths(1);

            var bookings = await _db.Bookings
                .Where(b => b.WorkDate >= monthStart
                         && b.WorkDate < monthEnd
                         && b.Status == "confirmed")
                .Include(b => b.Pet).ThenInclude(p => p.Owner)
                .Include(b => b.Shift)
                .Include(b => b.Pet).ThenInclude(p => p.PetRatings)
                .ToListAsync();

            var payroll = bookings
                .GroupBy(b => b.PetId)
                .Select(g => {
                    var pet = g.First().Pet;
                    var shifts = g.Count();
                    var hours = g.Sum(b => {
                        var dur = b.Shift.EndTime - b.Shift.StartTime;
                        return dur.Hours;
                    });
                    var rate = 15000;
                    var gross = hours * rate;
                    var avgRat = pet.PetRatings.Any()
                        ? pet.PetRatings.Average(r => (double)r.Stars) : 0;
                    var bonus = avgRat >= 4.5 ? 50000 : avgRat >= 4.0 ? 30000 : 0;
                    var deduct = 0;
                    return new
                    {
                        petId = pet.PetId,
                        petName = pet.Name,
                        species = pet.Species,
                        emoji = pet.Species == "cat" ? "🐱"
                                 : pet.Species == "dog" ? "🐶" : "🐾",
                        owner = pet.Owner.FullName,
                        shifts,
                        hours,
                        rate,
                        gross,
                        bonus,
                        deduct,
                        net = gross + bonus - deduct,
                        rating = Math.Round(avgRat, 1),
                        status = "pending"
                    };
                }).OrderByDescending(p => p.net).ToList();

            return Ok(new
            {
                month = $"Tháng {month}/{year}",
                count = payroll.Count,
                totalHours = payroll.Sum(p => p.hours),
                totalPay = payroll.Sum(p => p.net),
                payroll
            });
        }

        // ═══ SETTINGS ═══
        [HttpGet("settings/profile")]
        public async Task<IActionResult> GetAdminProfile()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            var user = await _db.Users.FindAsync(int.Parse(userIdStr));
            if (user == null) return NotFound();
            return Ok(new
            {
                fullName = user.FullName,
                email = user.Email,
                phone = user.PhoneNumber ?? ""
            });
        }

        [HttpPut("settings/profile")]
        public async Task<IActionResult> UpdateAdminProfile([FromBody] UpdateAdminProfileRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            var user = await _db.Users.FindAsync(int.Parse(userIdStr));
            if (user == null) return NotFound();
            user.FullName = req.FullName;
            user.PhoneNumber = req.Phone;
            await _db.SaveChangesAsync();
            return Ok(new { message = "Đã lưu thông tin" });
        }

        [HttpPut("settings/change-password")]
        public async Task<IActionResult> ChangeAdminPassword([FromBody] ChangePasswordRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            var user = await _db.Users.FindAsync(int.Parse(userIdStr));
            if (user == null) return NotFound();
            if (user.PasswordHash != req.CurrentPassword)
                return BadRequest(new { message = "Mật khẩu hiện tại không đúng!" });
            user.PasswordHash = req.NewPassword;
            await _db.SaveChangesAsync();
            return Ok(new { message = "Đã đổi mật khẩu" });
        }

    }
    public record AddActivityLogRequest(
    int PetId, string ActivityType, string LogTime,
    string Title, string Description);

    public record UpdateAdminProfileRequest(string FullName, string Phone);
}