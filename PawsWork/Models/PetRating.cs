using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class PetRating
{
    public int RatingId { get; set; }

    public int PetId { get; set; }

    public byte Stars { get; set; }

    public string? Review { get; set; }

    public string? ReviewerName { get; set; }

    public string? ReviewerCity { get; set; }

    public DateTime RatedAt { get; set; }

    public int? BookingId { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual Pet Pet { get; set; } = null!;
}
