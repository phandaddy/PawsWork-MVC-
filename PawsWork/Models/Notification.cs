using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class Notification
{
    public int NotifId { get; set; }

    public int UserId { get; set; }

    public string Icon { get; set; } = null!;

    public string Title { get; set; } = null!;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? RedirectUrl { get; set; }

    public string? Message { get; set; }

    public virtual User User { get; set; } = null!;
}
