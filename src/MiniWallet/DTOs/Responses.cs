using MiniWallet.Models;

namespace MiniWallet.DTOs;

public record WalletResponse(
    Guid Id,
    string Name,
    string Email,
    string MobileNumber,
    decimal Balance,
    DateTime CreatedAt
);

public record WalletBalanceResponse(
    Guid WalletId,
    string UserName,
    decimal CurrentBalance,
    DateTime LastUpdated
);

public record TransactionResponse(
    Guid TransactionId,
    Guid WalletId,
    string Type,
    decimal Amount,
    decimal BalanceBefore,
    decimal BalanceAfter,
    string ReferenceId,
    string Status,
    DateTime CreatedAt
);

public record PaginatedResponse<T>(
    IEnumerable<T> Data,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages
);

public record ApiResponse<T>(
    bool Success,
    string Message,
    T? Data
);

public record ErrorResponse(
    bool Success,
    string Message,
    object? Errors = null
);
