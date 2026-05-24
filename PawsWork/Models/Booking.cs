using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class Booking
{
    public int BookingId { get; set; }

    public int PetId { get; set; }

    public byte ShiftId { get; set; }

    public DateOnly WorkDate { get; set; }

    public bool IncludeFood { get; set; }

    public string Status { get; set; } = null!;

    public int CostVnd { get; set; }

    public bool CanCancel { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();

    public virtual Pet Pet { get; set; } = null!;

    public virtual PetRating? PetRating { get; set; }

    public virtual Shift Shift { get; set; } = null!;

    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
