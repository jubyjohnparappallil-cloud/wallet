namespace MiniWallet.DTOs;

public record CreateWalletRequest(
    string Name,
    string Email,
    string MobileNumber,
    decimal? InitialBalance
);

public record CreditWalletRequest(
    decimal Amount,
    string ReferenceId
);

public record DebitWalletRequest(
    decimal Amount,
    string ReferenceId
);

public record TransferRequest(
    Guid FromWalletId,
    Guid ToWalletId,
    decimal Amount,
    string ReferenceId
);

public record TransactionHistoryQuery(
    string? Type,
    DateTime? FromDate,
    DateTime? ToDate,
    int PageNumber = 1,
    int PageSize = 20
);
