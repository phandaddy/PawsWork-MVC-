using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class Shift
{
    public byte ShiftId { get; set; }

    public string ShiftName { get; set; } = null!;

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public int BasePayVnd { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ICollection<ShiftCapacity> ShiftCapacities { get; set; } = new List<ShiftCapacity>();
}
