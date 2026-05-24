using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class VwPetAvgRating
{
    public int PetId { get; set; }

    public int? TotalRatings { get; set; }

    public decimal? AvgRating { get; set; }
}
