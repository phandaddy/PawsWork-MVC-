using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawsWork.Data;
using System.Security.Claims;

namespace PawsWork.Controllers
{
    [Authorize(Roles = "owner")]
    [Route("api/owner")]
    [ApiController]
    public class OwnerApiController : ControllerBase
    {
        private readonly PawsWorkContext _db;

        public OwnerApiController(PawsWorkContext db)
        {
            _db = db;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var user = await _db.Users.FindAsync(userId);
            if (user == null) return Unauthorized();

            // Pets
            var pets = await _db.Pets
                .Where(p => p.OwnerId == userId)
                .ToListAsync();

            var petIds = pets.Select(p => p.PetId).ToList();

            // Bookings
            var bookings = await _db.Bookings
                .Where(b => petIds.Contains(b.PetId))
                .Include(b => b.Pet)
                .Include(b => b.Shift)
                .OrderBy(b => b.WorkDate)
                .ToListAsync();

            // Wallet
            var wallet = await _db.Wallets
                .FirstOrDefaultAsync(w => w.OwnerId == userId);

            // Ratings
            var petRatings = await _db.PetRatings
                .Where(r => petIds.Contains(r.PetId))
                .ToListAsync();

            double avgRating = petRatings.Any()
                ? Math.Round(petRatings.Average(r => (double)r.Stars), 1)
                : 0;

            return Ok(new
            {
                userName = user.FullName ?? "bạn",
                walletBalance = wallet?.BalanceVnd ?? 0,
                activeBookings = bookings.Count(b => b.Status == "confirmed"),
                petCount = pets.Count,
                avgRating,

                pets = pets.Select(p => new
                {
                    id = p.PetId,
                    name = p.Name,
                    breed = p.Breed,
                    species = p.Species,
                    ageDisplay = p.AgeMonths >= 12
                        ? $"{p.AgeMonths / 12} tuổi"
                        : $"{p.AgeMonths} tháng",
                    status = p.Status,
                    rating = petRatings.Where(r => r.PetId == p.PetId).Any()
                        ? Math.Round(petRatings.Where(r => r.PetId == p.PetId)
                            .Average(r => (double)r.Stars), 1)
                        : 0,
                    emoji = p.Species == "cat" ? "🐱"
                          : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰" : "🐾"
                }),

                bookings = bookings.Select(b => new
                {
                    id = b.BookingId,
                    petName = b.Pet.Name,
                    petEmoji = b.Pet.Species == "cat" ? "🐱"
                             : b.Pet.Species == "dog" ? "🐶" : "🐾",
                    date = b.WorkDate.ToString("yyyy-MM-dd"),
                    shiftLabel = $"{b.Shift.ShiftName} {b.Shift.StartTime:HH\\:mm}–{b.Shift.EndTime:HH\\:mm}",
                    status = b.Status,
                    cost = b.CostVnd,
                    canCancel = b.CanCancel
                })
            });
        }

        [HttpGet("pets")]
        public async Task<IActionResult> GetPets()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var pets = await _db.Pets
                .Where(p => p.OwnerId == userId)
                .ToListAsync();

            var petIds = pets.Select(p => p.PetId).ToList();
            var petRatings = await _db.PetRatings
                .Where(r => petIds.Contains(r.PetId))
                .ToListAsync();

            return Ok(pets.Select(p => new
            {
                id = p.PetId,
                name = p.Name,
                species = p.Species,
                breed = p.Breed,
                gender = p.Gender,
                age = p.AgeMonths,
                ageDisplay = p.AgeMonths >= 12 ? $"{p.AgeMonths / 12} tuổi" : $"{p.AgeMonths} tháng",
                weight = p.WeightKg ?? 0,
                color = p.Color ?? "",
                notes = p.Notes ?? "",
                vaccinated = p.Vaccinated,
                health = p.Health,
                status = p.Status,
                photoUrl = p.PhotoUrl ?? "",
                rating = petRatings.Where(r => r.PetId == p.PetId).Any()
                    ? Math.Round(petRatings.Where(r => r.PetId == p.PetId).Average(r => (double)r.Stars), 1)
                    : 0,
                emoji = p.Species == "cat" ? "🐱" : p.Species == "dog" ? "🐶"
                      : p.Species == "rabbit" ? "🐰" : p.Species == "hamster" ? "🐹" : "🐾"
            }));
        }

        // POST /api/owner/pets — thêm pet mới
        [HttpPost("pets")]
        public async Task<IActionResult> AddPet([FromBody] AddPetRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var pet = new PawsWork.Models.Pet
            {
                OwnerId = userId,
                Name = req.Name,
                Species = req.Species,
                Breed = req.Breed,
                Gender = req.Gender,
                AgeMonths = req.Age,
                WeightKg = req.Weight > 0 ? req.Weight : null,
                Color = req.Color,
                Notes = req.Notes,
                Vaccinated = req.Vaccinated,
                Health = "under-review",
                Status = "pending",
                PhotoUrl = null,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _db.Pets.Add(pet);
            await _db.SaveChangesAsync();

            return Ok(new { id = pet.PetId, message = "Đã đăng ký thành công" });
        }

        // PUT /api/owner/pets/{id} — sửa pet
        [HttpPut("pets/{id}")]
        public async Task<IActionResult> EditPet(int id, [FromBody] EditPetRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var pet = await _db.Pets.FirstOrDefaultAsync(p => p.PetId == id && p.OwnerId == userId);
            if (pet == null) return NotFound();

            pet.Name = req.Name ?? pet.Name;
            pet.Breed = req.Breed ?? pet.Breed;
            pet.WeightKg = req.Weight > 0 ? req.Weight : pet.WeightKg;
            pet.Color = req.Color ?? pet.Color;
            pet.Notes = req.Notes ?? pet.Notes;
            pet.Vaccinated = req.Vaccinated;
            pet.UpdatedAt = DateTime.Now;

            await _db.SaveChangesAsync();
            return Ok(new { message = "Đã cập nhật" });
        }

        // POST /api/owner/pets/upload-photo
        [HttpPost("pets/upload-photo")]
        public async Task<IActionResult> UploadPhoto(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Không có file" });

            if (file.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "Ảnh quá lớn, tối đa 5MB" });

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLower();
            if (!allowed.Contains(ext))
                return BadRequest(new { message = "Chỉ chấp nhận jpg, png, webp" });

            // Lưu vào wwwroot/uploads/pets/
            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "pets");
            Directory.CreateDirectory(uploadDir);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
                await file.CopyToAsync(stream);

            var url = $"/uploads/pets/{fileName}";
            return Ok(new { url });
        }

        // PUT /api/owner/pets/{id}/photo — cập nhật PhotoUrl sau khi upload
        [HttpPut("pets/{id}/photo")]
        public async Task<IActionResult> UpdatePhoto(int id, [FromBody] UpdatePhotoRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var pet = await _db.Pets.FirstOrDefaultAsync(p => p.PetId == id && p.OwnerId == userId);
            if (pet == null) return NotFound();

            pet.PhotoUrl = req.Url;
            pet.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            return Ok(new { message = "Đã cập nhật ảnh" });
        }

        // GET /api/owner/calendar — lấy shifts + bookings
        [HttpGet("calendar")]
        public async Task<IActionResult> Calendar()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var petIds = await _db.Pets
                .Where(p => p.OwnerId == userId)
                .Select(p => p.PetId)
                .ToListAsync();

            var pets = await _db.Pets
                .Where(p => p.OwnerId == userId && (p.Status == "working" || p.Status == "staying"))
                .Select(p => new {
                    id = p.PetId,
                    name = p.Name,
                    breed = p.Breed,
                    species = p.Species,
                    status = p.Status,
                    emoji = p.Species == "cat" ? "🐱" : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰" : "🐾"
                })
                .ToListAsync();

            var bookings = await _db.Bookings
                .Where(b => petIds.Contains(b.PetId))
                .Include(b => b.Pet)
                .Include(b => b.Shift)
                .OrderByDescending(b => b.WorkDate)
                .Select(b => new {
                    id = b.BookingId,
                    petId = b.PetId,
                    petName = b.Pet.Name,
                    petEmoji = b.Pet.Species == "cat" ? "🐱" : b.Pet.Species == "dog" ? "🐶" : "🐾",
                    date = b.WorkDate.ToString("yyyy-MM-dd"),
                    shiftId = b.ShiftId,
                    shiftLabel = b.Shift.ShiftName + " " + b.Shift.StartTime.ToString("HH\\:mm") + "–" + b.Shift.EndTime.ToString("HH\\:mm"),
                    includeFood = b.IncludeFood,
                    status = b.Status,
                    cost = b.CostVnd,
                    canCancel = b.CanCancel
                })
                .ToListAsync();

            // Shift capacity theo ngày
            var shifts = await _db.Shifts.ToListAsync();
            var shiftCapacities = await _db.ShiftCapacities
                .Select(c => new {
                    shiftId = c.ShiftId,
                    workDate = c.WorkDate.ToString("yyyy-MM-dd"),
                    maxCapacity = c.MaxSlots,
                    bookedCount = c.UsedSlots
                })
                .ToListAsync();

            return Ok(new
            {
                pets,
                bookings,
                shifts = shifts.Select(s => new {
                    id = s.ShiftId,
                    name = s.ShiftName,
                    startTime = s.StartTime.ToString("HH\\:mm"),
                    endTime = s.EndTime.ToString("HH\\:mm"),
                    basePayVnd = s.BasePayVnd
                }),
                shiftCapacities
            });
        }

        // POST /api/owner/bookings — đặt lịch mới
        [HttpPost("bookings")]
        public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            // Kiểm tra pet thuộc owner
            var pet = await _db.Pets.FirstOrDefaultAsync(p => p.PetId == req.PetId && p.OwnerId == userId);
            if (pet == null) return BadRequest(new { message = "Thú cưng không hợp lệ" });

            // Kiểm tra trùng lịch
            var duplicate = await _db.Bookings.AnyAsync(b =>
                b.PetId == req.PetId &&
                b.WorkDate == req.WorkDate &&
                b.ShiftId == req.ShiftId &&
                b.Status != "cancelled");
            if (duplicate) return BadRequest(new { message = "Thú cưng này đã có lịch vào ca này!" });

            // Kiểm tra capacity
            var capacity = await _db.ShiftCapacities
                .FirstOrDefaultAsync(c => c.ShiftId == req.ShiftId && c.WorkDate == req.WorkDate);
            if (capacity != null && capacity.UsedSlots >= capacity.MaxSlots)
                return BadRequest(new { message = "Ca này đã đủ thú cưng rồi!" });

            var shift = await _db.Shifts.FindAsync(req.ShiftId);
            if (shift == null) return BadRequest(new { message = "Ca không hợp lệ" });

            var booking = new PawsWork.Models.Booking
            {
                PetId = req.PetId,
                ShiftId = req.ShiftId,
                WorkDate = req.WorkDate,
                IncludeFood = req.IncludeFood,
                Status = "pending",
                CostVnd = shift.BasePayVnd + (req.IncludeFood ? 10000 : 0),
                CanCancel = true,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync();

            return Ok(new { id = booking.BookingId, message = "Đặt lịch thành công!" });
        }

        // PUT /api/owner/bookings/{id}/cancel — hủy lịch
        [HttpPut("bookings/{id}/cancel")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var petIds = await _db.Pets
                .Where(p => p.OwnerId == userId)
                .Select(p => p.PetId)
                .ToListAsync();

            var booking = await _db.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == id && petIds.Contains(b.PetId));
            if (booking == null) return NotFound();
            if (!booking.CanCancel) return BadRequest(new { message = "Không thể hủy lịch này" });

            booking.Status = "cancelled";
            booking.CanCancel = false;
            booking.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            return Ok(new { message = "Đã hủy lịch thành công" });
        }

        // ═══ WALLET ═══

        [HttpGet("wallet")]
        public async Task<IActionResult> GetWallet()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.OwnerId == userId);
            if (wallet == null) return NotFound(new { message = "Chưa có ví" });

            var transactions = await _db.Transactions
                .Where(t => t.WalletId == wallet.WalletId)
                .OrderByDescending(t => t.TransactedAt)
                .ToListAsync();

            return Ok(new
            {
                balanceVnd = wallet.BalanceVnd,
                thisMonthIncome = wallet.ThisMonthIncome,
                thisMonthExpense = wallet.ThisMonthExpense,
                lastMonthIncome = wallet.LastMonthIncome,
                lastMonthExpense = wallet.LastMonthExpense,
                transactions = transactions.Select(t => new
                {
                    id = t.TransactionId,
                    type = t.AmountVnd > 0 ? "earning" : "expense",
                    desc = t.Description,
                    date = t.TransactedAt.ToString("yyyy-MM-dd"),
                    amount = t.AmountVnd
                })
            });
        }

        [HttpPost("wallet/transaction")]
        public async Task<IActionResult> CreateTransaction([FromBody] WalletTransactionRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.OwnerId == userId);
            if (wallet == null) return NotFound();

            if (req.Type == "withdraw")
            {
                if (req.Amount > wallet.BalanceVnd)
                    return BadRequest(new { message = "Số dư không đủ để rút!" });
                wallet.BalanceVnd -= req.Amount;
                wallet.ThisMonthExpense += req.Amount;
            }
            else
            {
                wallet.BalanceVnd += req.Amount;
                wallet.ThisMonthIncome += req.Amount;
            }

            wallet.UpdatedAt = DateTime.Now;

            var methodNames = new Dictionary<string, string>
    {
        { "bank", "Ngân hàng" }, { "momo", "MoMo" }, { "zalopay", "ZaloPay" }
    };

            var tx = new PawsWork.Models.Transaction
            {
                WalletId = wallet.WalletId,
                Type = req.Type,
                Description = req.Type == "withdraw"
                    ? $"Rút tiền qua {methodNames.GetValueOrDefault(req.Method, req.Method)}"
                    : $"Nạp tiền qua {methodNames.GetValueOrDefault(req.Method, req.Method)}",
                AmountVnd = req.Type == "withdraw" ? -req.Amount : req.Amount,
                Status = "completed",
                TransactedAt = DateTime.Now
            };

            _db.Transactions.Add(tx);
            await _db.SaveChangesAsync();

            return Ok(new { balanceVnd = wallet.BalanceVnd, message = "Thành công" });
        }

        // ═══ ACTIVITY LOG ═══

        [HttpGet("activities")]
        public async Task<IActionResult> GetActivities()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var petIds = await _db.Pets
                .Where(p => p.OwnerId == userId)
                .Select(p => p.PetId)
                .ToListAsync();

            var pets = await _db.Pets
                .Where(p => p.OwnerId == userId && p.Status == "working")
                .Select(p => new {
                    id = p.PetId,
                    name = p.Name,
                    species = p.Species,
                    emoji = p.Species == "cat" ? "🐱" : p.Species == "dog" ? "🐶"
                          : p.Species == "rabbit" ? "🐰" : "🐾"
                })
                .ToListAsync();

            // Lọc activity hôm nay qua LoggedAt
            var todayStart = DateTime.Today;
            var todayEnd = todayStart.AddDays(1);

            var activities = await _db.ActivityLogs
                .Where(a => petIds.Contains(a.PetId)
                         && a.LoggedAt >= todayStart
                         && a.LoggedAt < todayEnd)
                .Include(a => a.Pet)
                .OrderBy(a => a.LogTime)
                .ToListAsync();

            var todayRatings = await _db.PetRatings
                .Where(r => petIds.Contains(r.PetId)
                         && r.RatedAt >= todayStart
                         && r.RatedAt < todayEnd)
                .ToListAsync();

            double avgRatingToday = todayRatings.Any()
                ? Math.Round(todayRatings.Average(r => (double)r.Stars), 1)
                : 0;

            return Ok(new
            {
                pets,
                avgRatingToday,
                totalActivities = activities.Count,
                activities = activities.Select(a => new
                {
                    id = a.LogId,
                    petId = a.PetId,
                    petName = a.Pet.Name,
                    petEmoji = a.Pet.Species == "cat" ? "🐱"
                             : a.Pet.Species == "dog" ? "🐶" : "🐾",
                    type = a.ActivityType,
                    time = a.LogTime.ToString("HH\\:mm"),
                    title = a.Title,
                    desc = a.Description ?? "",
                    hasReview = a.HasReview
                })
            });
        }

        // GET /api/owner/profile
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();

            return Ok(new
            {
                fullName = user.FullName ?? "",
                email = user.Email ?? "",
                phone = user.PhoneNumber ?? "",
                address = user.Address ?? ""
            });
        }

        // PUT /api/owner/profile
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();

            user.FullName = req.FullName;
            user.PhoneNumber = req.Phone;
            user.Address = req.Address;
            await _db.SaveChangesAsync();

            return Ok(new { message = "Đã cập nhật thông tin" });
        }

        // PUT /api/owner/change-password
        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();

            // Kiểm tra mật khẩu hiện tại
            if (user.PasswordHash != req.CurrentPassword)
                return BadRequest(new { message = "Mật khẩu hiện tại không đúng!" });

            user.PasswordHash = req.NewPassword;
            await _db.SaveChangesAsync();

            return Ok(new { message = "Đã đổi mật khẩu thành công" });
        }

        // GET /api/owner/notifications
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

            int unreadCount = notifs.Count(n => !n.isRead);

            return Ok(new { notifs, unreadCount });
        }

        // PUT /api/owner/notifications/read-all
        [HttpPut("notifications/read-all")]
        public async Task<IActionResult> MarkAllRead()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var unread = await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            unread.ForEach(n => n.IsRead = true);
            await _db.SaveChangesAsync();

            return Ok(new { message = "Đã đọc tất cả" });
        }

        // PUT /api/owner/notifications/{id}/read
        [HttpPut("notifications/{id}/read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();
            int userId = int.Parse(userIdStr);

            var notif = await _db.Notifications
                .FirstOrDefaultAsync(n => n.NotifId == id && n.UserId == userId);
            if (notif == null) return NotFound();

            notif.IsRead = true;
            await _db.SaveChangesAsync();

            return Ok();
        }

    }

    public record AddPetRequest(string Name, string Species, string Breed, string Gender,
    int Age, decimal Weight, string Color, string Notes, bool Vaccinated);

    public record EditPetRequest(string? Name, string? Breed, decimal Weight,
        string? Color, string? Notes, bool Vaccinated);

    public record UpdatePhotoRequest(string Url);
    public record CreateBookingRequest(int PetId, byte ShiftId, DateOnly WorkDate, bool IncludeFood);

    public record WalletTransactionRequest(string Type, long Amount, string Method);
    public record UpdateProfileRequest(string FullName, string Phone, string Address);
    public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
}