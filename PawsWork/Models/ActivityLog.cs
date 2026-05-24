using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class ActivityLog
{
    public int LogId { get; set; }

    public int BookingId { get; set; }

    public int PetId { get; set; }

    public string ActivityType { get; set; } = null!;

    public TimeOnly LogTime { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public bool HasReview { get; set; }

    public DateTime LoggedAt { get; set; }

    public virtual Booking Booking { get; set; } = null!;

    public virtual Pet Pet { get; set; } = null!;
}
