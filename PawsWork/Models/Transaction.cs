using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class Transaction
{
    public int TransactionId { get; set; }

    public int WalletId { get; set; }

    public string Type { get; set; } = null!;

    public string Description { get; set; } = null!;

    public long AmountVnd { get; set; }

    public string Status { get; set; } = null!;

    public DateTime TransactedAt { get; set; }

    public int? BookingId { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual Wallet Wallet { get; set; } = null!;
}
