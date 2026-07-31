using Microsoft.EntityFrameworkCore;
using MiniWallet.Data;
using MiniWallet.DTOs;
using MiniWallet.Models;

namespace MiniWallet.Services;

public class WalletService : IWalletService
{
    private readonly WalletDbContext _db;
    private readonly ILogger<WalletService> _logger;

    public WalletService(WalletDbContext db, ILogger<WalletService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<ApiResponse<WalletResponse>> CreateWalletAsync(CreateWalletRequest request)
    {
        // Check for existing email or mobile
        var existingByEmail = await _db.Wallets
            .AnyAsync(w => w.Email == request.Email);
        if (existingByEmail)
            return new ApiResponse<WalletResponse>(false, "A wallet with this email already exists.", null);

        var existingByMobile = await _db.Wallets
            .AnyAsync(w => w.MobileNumber == request.MobileNumber);
        if (existingByMobile)
            return new ApiResponse<WalletResponse>(false, "A wallet with this mobile number already exists.", null);

        var wallet = new Wallet
        {
            Name = request.Name,
            Email = request.Email,
            MobileNumber = request.MobileNumber,
            Balance = request.InitialBalance ?? 0m
        };

        _db.Wallets.Add(wallet);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Wallet created: {WalletId} for {Email}", wallet.Id, wallet.Email);

        var response = MapWalletResponse(wallet);
        return new ApiResponse<WalletResponse>(true, "Wallet created successfully.", response);
    }

    public async Task<ApiResponse<TransactionResponse>> CreditAsync(Guid walletId, CreditWalletRequest request)
    {
        // Idempotency check: if reference already exists, return existing transaction
        var existing = await _db.Transactions.FirstOrDefaultAsync(t => t.ReferenceId == request.ReferenceId);
        if (existing != null)
        {
            _logger.LogWarning("Duplicate credit request with ReferenceId: {ReferenceId}", request.ReferenceId);
            return new ApiResponse<TransactionResponse>(true, "Duplicate request. Returning existing transaction.", MapTransactionResponse(existing));
        }

        var wallet = await _db.Wallets.FindAsync(walletId);
        if (wallet == null)
            return new ApiResponse<TransactionResponse>(false, "Wallet not found.", null);

        var balanceBefore = wallet.Balance;
        wallet.Balance += request.Amount;
        wallet.UpdatedAt = DateTime.UtcNow;
        wallet.Version++;

        var transaction = new Transaction
        {
            WalletId = walletId,
            Type = TransactionType.Credit,
            Amount = request.Amount,
            BalanceBefore = balanceBefore,
            BalanceAfter = wallet.Balance,
            ReferenceId = request.ReferenceId,
            Status = TransactionStatus.Success
        };

        _db.Transactions.Add(transaction);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Concurrency conflict during credit for wallet {WalletId}", walletId);
            return new ApiResponse<TransactionResponse>(false, "Concurrent modification detected. Please retry.", null);
        }

        _logger.LogInformation("Credit of {Amount} to wallet {WalletId}. Ref: {ReferenceId}", request.Amount, walletId, request.ReferenceId);
        return new ApiResponse<TransactionResponse>(true, "Credit successful.", MapTransactionResponse(transaction));
    }

    public async Task<ApiResponse<TransactionResponse>> DebitAsync(Guid walletId, DebitWalletRequest request)
    {
        // Idempotency check
        var existing = await _db.Transactions.FirstOrDefaultAsync(t => t.ReferenceId == request.ReferenceId);
        if (existing != null)
        {
            _logger.LogWarning("Duplicate debit request with ReferenceId: {ReferenceId}", request.ReferenceId);
            return new ApiResponse<TransactionResponse>(true, "Duplicate request. Returning existing transaction.", MapTransactionResponse(existing));
        }

        var wallet = await _db.Wallets.FindAsync(walletId);
        if (wallet == null)
            return new ApiResponse<TransactionResponse>(false, "Wallet not found.", null);

        if (wallet.Balance < request.Amount)
            return new ApiResponse<TransactionResponse>(false, "Insufficient balance.", null);

        var balanceBefore = wallet.Balance;
        wallet.Balance -= request.Amount;
        wallet.UpdatedAt = DateTime.UtcNow;
        wallet.Version++;

        var transaction = new Transaction
        {
            WalletId = walletId,
            Type = TransactionType.Debit,
            Amount = request.Amount,
            BalanceBefore = balanceBefore,
            BalanceAfter = wallet.Balance,
            ReferenceId = request.ReferenceId,
            Status = TransactionStatus.Success
        };

        _db.Transactions.Add(transaction);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Concurrency conflict during debit for wallet {WalletId}", walletId);
            return new ApiResponse<TransactionResponse>(false, "Concurrent modification detected. Please retry.", null);
        }

        _logger.LogInformation("Debit of {Amount} from wallet {WalletId}. Ref: {ReferenceId}", request.Amount, walletId, request.ReferenceId);
        return new ApiResponse<TransactionResponse>(true, "Debit successful.", MapTransactionResponse(transaction));
    }

    public async Task<ApiResponse<TransactionResponse>> TransferAsync(TransferRequest request)
    {
        // Idempotency check
        var existing = await _db.Transactions.FirstOrDefaultAsync(t => t.ReferenceId == request.ReferenceId);
        if (existing != null)
        {
            _logger.LogWarning("Duplicate transfer request with ReferenceId: {ReferenceId}", request.ReferenceId);
            return new ApiResponse<TransactionResponse>(true, "Duplicate request. Returning existing transaction.", MapTransactionResponse(existing));
        }

        // Use a transaction to ensure atomicity
        await using var dbTransaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var fromWallet = await _db.Wallets.FindAsync(request.FromWalletId);
            if (fromWallet == null)
                return new ApiResponse<TransactionResponse>(false, "Sender wallet not found.", null);

            var toWallet = await _db.Wallets.FindAsync(request.ToWalletId);
            if (toWallet == null)
                return new ApiResponse<TransactionResponse>(false, "Receiver wallet not found.", null);

            if (fromWallet.Balance < request.Amount)
                return new ApiResponse<TransactionResponse>(false, "Insufficient balance in sender wallet.", null);

            // Debit sender
            var senderBalanceBefore = fromWallet.Balance;
            fromWallet.Balance -= request.Amount;
            fromWallet.UpdatedAt = DateTime.UtcNow;
            fromWallet.Version++;

            // Credit receiver
            var receiverBalanceBefore = toWallet.Balance;
            toWallet.Balance += request.Amount;
            toWallet.UpdatedAt = DateTime.UtcNow;
            toWallet.Version++;

            // Create debit transaction for sender
            var debitTxn = new Transaction
            {
                WalletId = request.FromWalletId,
                Type = TransactionType.TransferOut,
                Amount = request.Amount,
                BalanceBefore = senderBalanceBefore,
                BalanceAfter = fromWallet.Balance,
                ReferenceId = request.ReferenceId,
                Status = TransactionStatus.Success
            };

            // Create credit transaction for receiver
            var creditTxn = new Transaction
            {
                WalletId = request.ToWalletId,
                Type = TransactionType.TransferIn,
                Amount = request.Amount,
                BalanceBefore = receiverBalanceBefore,
                BalanceAfter = toWallet.Balance,
                ReferenceId = $"{request.ReferenceId}-recv",
                Status = TransactionStatus.Success
            };

            // Link the two transactions
            debitTxn.RelatedTransactionId = creditTxn.Id;
            creditTxn.RelatedTransactionId = debitTxn.Id;

            _db.Transactions.Add(debitTxn);
            _db.Transactions.Add(creditTxn);

            await _db.SaveChangesAsync();
            await dbTransaction.CommitAsync();

            _logger.LogInformation(
                "Transfer of {Amount} from {FromWallet} to {ToWallet}. Ref: {ReferenceId}",
                request.Amount, request.FromWalletId, request.ToWalletId, request.ReferenceId);

            return new ApiResponse<TransactionResponse>(true, "Transfer successful.", MapTransactionResponse(debitTxn));
        }
        catch (DbUpdateConcurrencyException)
        {
            await dbTransaction.RollbackAsync();
            _logger.LogWarning("Concurrency conflict during transfer. Ref: {ReferenceId}", request.ReferenceId);
            return new ApiResponse<TransactionResponse>(false, "Concurrent modification detected. Please retry.", null);
        }
        catch (Exception ex)
        {
            await dbTransaction.RollbackAsync();
            _logger.LogError(ex, "Transfer failed. Ref: {ReferenceId}", request.ReferenceId);
            return new ApiResponse<TransactionResponse>(false, "Transfer failed. Please retry.", null);
        }
    }

    public async Task<ApiResponse<WalletBalanceResponse>> GetBalanceAsync(Guid walletId)
    {
        var wallet = await _db.Wallets.AsNoTracking().FirstOrDefaultAsync(w => w.Id == walletId);
        if (wallet == null)
            return new ApiResponse<WalletBalanceResponse>(false, "Wallet not found.", null);

        var response = new WalletBalanceResponse(
            wallet.Id,
            wallet.Name,
            wallet.Balance,
            wallet.UpdatedAt
        );

        return new ApiResponse<WalletBalanceResponse>(true, "Balance retrieved.", response);
    }

    public async Task<ApiResponse<PaginatedResponse<TransactionResponse>>> GetTransactionsAsync(Guid walletId, TransactionHistoryQuery query)
    {
        var walletExists = await _db.Wallets.AnyAsync(w => w.Id == walletId);
        if (!walletExists)
            return new ApiResponse<PaginatedResponse<TransactionResponse>>(false, "Wallet not found.", null);

        var txnQuery = _db.Transactions
            .AsNoTracking()
            .Where(t => t.WalletId == walletId);

        // Filter by type
        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            if (Enum.TryParse<TransactionType>(query.Type, true, out var txnType))
                txnQuery = txnQuery.Where(t => t.Type == txnType);
        }

        // Filter by date range
        if (query.FromDate.HasValue)
            txnQuery = txnQuery.Where(t => t.CreatedAt >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            txnQuery = txnQuery.Where(t => t.CreatedAt <= query.ToDate.Value);

        var totalCount = await txnQuery.CountAsync();

        var pageNumber = Math.Max(1, query.PageNumber);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var transactions = await txnQuery
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var data = transactions.Select(MapTransactionResponse);

        var paginated = new PaginatedResponse<TransactionResponse>(
            data, pageNumber, pageSize, totalCount, totalPages
        );

        return new ApiResponse<PaginatedResponse<TransactionResponse>>(true, "Transactions retrieved.", paginated);
    }

    // Mapping helpers
    private static WalletResponse MapWalletResponse(Wallet w) =>
        new(w.Id, w.Name, w.Email, w.MobileNumber, w.Balance, w.CreatedAt);

    private static TransactionResponse MapTransactionResponse(Transaction t) =>
        new(t.Id, t.WalletId, t.Type.ToString(), t.Amount, t.BalanceBefore, t.BalanceAfter, t.ReferenceId, t.Status.ToString(), t.CreatedAt);
}
