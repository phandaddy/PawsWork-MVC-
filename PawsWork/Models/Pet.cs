using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class Pet
{
    public int PetId { get; set; }

    public int OwnerId { get; set; }

    public string Name { get; set; } = null!;

    public string Species { get; set; } = null!;

    public string Breed { get; set; } = null!;

    public string Gender { get; set; } = null!;

    public int AgeMonths { get; set; }

    public decimal? WeightKg { get; set; }

    public string? Color { get; set; }

    public string? Notes { get; set; }

    public bool Vaccinated { get; set; }

    public string Health { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? PhotoUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual User Owner { get; set; } = null!;

    public virtual ICollection<PetRating> PetRatings { get; set; } = new List<PetRating>();
}
