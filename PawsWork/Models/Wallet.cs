using System;
using System.Collections.Generic;

namespace PawsWork.Models;

public partial class Wallet
{
    public int WalletId { get; set; }

    public int OwnerId { get; set; }

    public long BalanceVnd { get; set; }

    public long ThisMonthIncome { get; set; }

    public long ThisMonthExpense { get; set; }

    public long LastMonthIncome { get; set; }

    public long LastMonthExpense { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User Owner { get; set; } = null!;

    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
