using System.ComponentModel.DataAnnotations;

namespace Fundwise.Models;

/// <summary>
/// Total / allocated / unallocated figures of the main account.
///   Allocated   = sum of the positive balances of the mini accounts
///   Unallocated = Total - Allocated  (an overspend of a mini account therefore reduces it)
///   Locked      = Total &lt; Allocated  (mini accounts cannot be opened until allocations are lowered)
/// </summary>
public class AccountSummary
{
    public decimal Total { get; set; }
    public decimal Allocated { get; set; }
    public decimal Overspent { get; set; }

    public decimal Unallocated => Total - Allocated;
    public bool IsLocked => Total < Allocated;
}

/// <summary>The "wallet" a page works on: either the main account or one mini account.</summary>
public class WalletContext
{
    public Account Account { get; init; } = default!;
    public MiniAccount? Mini { get; init; }
    public AccountSummary Summary { get; init; } = default!;

    public bool IsMini => Mini is not null;
    public int? MiniId => Mini?.Id;
    public string Title => Mini?.Name ?? Account.HolderName;
    public decimal Balance => Mini?.Balance ?? Account.Balance;
}

public enum WalletStatus { Ok, NotFound, Locked }

public class WalletLoad
{
    public WalletStatus Status { get; init; }
    public WalletContext? Wallet { get; init; }
}

public class StatementVm
{
    public WalletContext Wallet { get; set; } = default!;
    public string Range { get; set; } = "week";
    public string? Type { get; set; }
    public bool OutgoingOnly { get; set; }
    public List<BankTransaction> Items { get; set; } = new();

    public decimal TotalIn => Items.Where(i => i.IsCredit).Sum(i => i.Amount);
    public decimal TotalOut => Items.Where(i => !i.IsCredit).Sum(i => i.Amount);
}

public class CardVm
{
    public WalletContext Wallet { get; set; } = default!;
    public Card Card { get; set; } = default!;
}

public class AccountsVm
{
    public WalletContext Main { get; set; } = default!;
    public List<MiniAccount> Minis { get; set; } = new();
}

public class MiniCardVm
{
    public MiniAccount Mini { get; set; } = default!;
    public bool Locked { get; set; }
}

/// <summary>Posted by the Send / Receive / Pay Bill / Top Up forms through AJAX.</summary>
public class TxnForm
{
    [Required]
    public string Type { get; set; } = string.Empty;

    public int? Mini { get; set; }

    [Range(1, 10000000, ErrorMessage = "Enter an amount between Rs 1 and Rs 10,000,000.")]
    public decimal Amount { get; set; }

    public string? Reference { get; set; }
    public string? Counterparty { get; set; }
    public string? Category { get; set; }

    [StringLength(200)]
    public string? Note { get; set; }

    /// <summary>True when the user accepted a warning (overspend / lock) and the request is re-sent.</summary>
    public bool Confirmed { get; set; }
}

public class TxnOutcome
{
    public bool Success { get; private set; }
    public bool RequiresConfirm { get; private set; }
    public string? Message { get; private set; }
    public Dictionary<string, string> Errors { get; private set; } = new();

    public static TxnOutcome Ok(string message) => new() { Success = true, Message = message };
    public static TxnOutcome Fail(string message) => new() { Message = message };
    public static TxnOutcome Confirm(string message) => new() { RequiresConfirm = true, Message = message };
    public static TxnOutcome Invalid(Dictionary<string, string> errors) => new() { Errors = errors };
}

//public class OpResult
//{
//    public bool Success { get; private set; }
//    public string? Error { get; private set; }

//    public static OpResult Ok() => new() { Success = true };
//    public static OpResult Fail(string error) => new() { Error = error };
//}

public class MiniAccountForm
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string Name { get; set; } = "";

    [Required]
    [StringLength(30)]
    public string Tag { get; set; } = "";

    [StringLength(200)]
    public string? Description { get; set; }

    [Range(0.01, 100000000)]
    public decimal Budget { get; set; }
}

/// <summary>One database movement. Applied atomically by the transaction repository.</summary>
public class WalletMovement
{
    public int AccountId { get; set; }
    public int? MiniAccountId { get; set; }
    public string Type { get; set; } = string.Empty;
    public bool IsCredit { get; set; }
    public decimal Amount { get; set; }
    public string? Counterparty { get; set; }
    public string? Reference { get; set; }
    public string? Category { get; set; }
    public string? Note { get; set; }

    // Send Money to another registered Fundwise account: credit that user too.
    public int? RecipientAccountId { get; set; }
    public string? SenderLabel { get; set; }
    public string? SenderAccountNumber { get; set; }
    public string? MiniAccountName { get; set; }
}
