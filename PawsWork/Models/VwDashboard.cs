using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class VwDashboard
{
    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string AvatarUrl { get; set; } = null!;

    public string Role { get; set; } = null!;

    public long BalanceVnd { get; set; }

    public long ThisMonthIncome { get; set; }

    public long ThisMonthExpense { get; set; }

    public long LastMonthIncome { get; set; }

    public long LastMonthExpense { get; set; }

    public int? TotalPets { get; set; }

    public int? TodayBookings { get; set; }

    public decimal AverageRating { get; set; }

    public int? UnreadNotifs { get; set; }
}
