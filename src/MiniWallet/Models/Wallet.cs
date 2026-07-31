using System.ComponentModel.DataAnnotations;

namespace MiniWallet.Models;

public class Wallet
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string MobileNumber { get; set; } = string.Empty;

    public decimal Balance { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Concurrency token for optimistic concurrency control.
    /// </summary>
    [ConcurrencyCheck]
    public long Version { get; set; }

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
