using MiniWallet.DTOs;

namespace MiniWallet.Services;

public interface IWalletService
{
    Task<ApiResponse<WalletResponse>> CreateWalletAsync(CreateWalletRequest request);
    Task<ApiResponse<TransactionResponse>> CreditAsync(Guid walletId, CreditWalletRequest request);
    Task<ApiResponse<TransactionResponse>> DebitAsync(Guid walletId, DebitWalletRequest request);
    Task<ApiResponse<TransactionResponse>> TransferAsync(TransferRequest request);
    Task<ApiResponse<WalletBalanceResponse>> GetBalanceAsync(Guid walletId);
    Task<ApiResponse<PaginatedResponse<TransactionResponse>>> GetTransactionsAsync(Guid walletId, TransactionHistoryQuery query);
}
