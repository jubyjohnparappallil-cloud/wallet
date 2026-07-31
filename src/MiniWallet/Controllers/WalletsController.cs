
using Microsoft.AspNetCore.Mvc;
using MiniWallet.DTOs;
using MiniWallet.Services;

namespace MiniWallet.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class WalletsController : ControllerBase
{
    private readonly IWalletService _walletService;

    public WalletsController(IWalletService walletService)
    {
        _walletService = walletService;
    }

    /// <summary>
    /// Create a new wallet for a user.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<WalletResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateWallet([FromBody] CreateWalletRequest request)
    {
        var result = await _walletService.CreateWalletAsync(request);

        if (!result.Success)
            return Conflict(new ErrorResponse(false, result.Message));

        return CreatedAtAction(nameof(GetBalance), new { id = result.Data!.Id }, result);
    }

    /// <summary>
    /// Credit amount into a wallet.
    /// </summary>
    [HttpPost("{id:guid}/credit")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreditWallet(Guid id, [FromBody] CreditWalletRequest request)
    {
        var result = await _walletService.CreditAsync(id, request);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(new ErrorResponse(false, result.Message));
            return Conflict(new ErrorResponse(false, result.Message));
        }

        return Ok(result);
    }

    /// <summary>
    /// Debit amount from a wallet.
    /// </summary>
    [HttpPost("{id:guid}/debit")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DebitWallet(Guid id, [FromBody] DebitWalletRequest request)
    {
        var result = await _walletService.DebitAsync(id, request);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(new ErrorResponse(false, result.Message));
            if (result.Message.Contains("Insufficient"))
                return BadRequest(new ErrorResponse(false, result.Message));
            return Conflict(new ErrorResponse(false, result.Message));
        }

        return Ok(result);
    }

    /// <summary>
    /// Transfer amount from one wallet to another.
    /// </summary>
    [HttpPost("transfer")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transfer([FromBody] TransferRequest request)
    {
        var result = await _walletService.TransferAsync(request);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(new ErrorResponse(false, result.Message));
            if (result.Message.Contains("Insufficient"))
                return BadRequest(new ErrorResponse(false, result.Message));
            return Conflict(new ErrorResponse(false, result.Message));
        }

        return Ok(result);
    }

    /// <summary>
    /// Get wallet balance.
    /// </summary>
    [HttpGet("{id:guid}/balance")]
    [ProducesResponseType(typeof(ApiResponse<WalletBalanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBalance(Guid id)
    {
        var result = await _walletService.GetBalanceAsync(id);

        if (!result.Success)
            return NotFound(new ErrorResponse(false, result.Message));

        return Ok(result);
    }

    /// <summary>
    /// Get transaction history for a wallet with pagination and filters.
    /// </summary>
    [HttpGet("{id:guid}/transactions")]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<TransactionResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTransactions(
        Guid id,
        [FromQuery] string? type,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var query = new TransactionHistoryQuery(type, fromDate, toDate, pageNumber, pageSize);
        var result = await _walletService.GetTransactionsAsync(id, query);

        if (!result.Success)
            return NotFound(new ErrorResponse(false, result.Message));

        return Ok(result);
    }
}
