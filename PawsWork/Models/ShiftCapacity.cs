using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class ShiftCapacity
{
    public int CapacityId { get; set; }

    public DateOnly WorkDate { get; set; }

    public byte ShiftId { get; set; }

    public int MaxSlots { get; set; }

    public int UsedSlots { get; set; }

    public virtual Shift Shift { get; set; } = null!;
}
