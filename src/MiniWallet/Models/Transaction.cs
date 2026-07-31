using System.ComponentModel.DataAnnotations;

namespace MiniWallet.Models;

public enum TransactionType
{
    Credit,
    Debit,
    TransferIn,
    TransferOut
}

public enum TransactionStatus
{
    Success,
    Failed
}

public class Transaction
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid WalletId { get; set; }

    public TransactionType Type { get; set; }

    public decimal Amount { get; set; }

    public decimal BalanceBefore { get; set; }

    public decimal BalanceAfter { get; set; }

    [Required]
    [MaxLength(100)]
    public string ReferenceId { get; set; } = string.Empty;

    public TransactionStatus Status { get; set; } = TransactionStatus.Success;

    /// <summary>
    /// Links paired transfer transactions (sender debit <-> receiver credit).
    /// </summary>
    public Guid? RelatedTransactionId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Wallet Wallet { get; set; } = null!;
}
