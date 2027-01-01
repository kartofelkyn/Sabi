
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sabi.Api.Data;
using Sabi.Api.DTOs;
using Sabi.Api.Enums;
using Sabi.Api.Models;

namespace Sabi.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransferTransactionController : ControllerBase
{
    private readonly SabiDbContext _context;

    public TransferTransactionController(SabiDbContext context)
    {
        _context = context;
    }

    // GET: api/TransferTransactions
    [HttpGet]
    public async Task<IActionResult> GetTransferTransactions()
    {
        var transferTransactions = await _context.TransferTransactions
            .AsNoTracking()
            .Where(t => !t.IsDeleted)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync();

        var response = transferTransactions.Select(ToResponseDto);

        return Ok(response);
    }

    // GET: api/TransferTransactions/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTransferTransaction(int id)
    {
        var transferTransaction = await _context.TransferTransactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

        if (transferTransaction == null)
        {
            return NotFound("Transaction not found.");
        }

        return Ok(ToResponseDto(transferTransaction));
    }

    // POST: api/TransferTransactions
    [HttpPost]
    public async Task<IActionResult> CreateTransferTransaction(
        CreateTransferTransactionDto request
    )
    {
        if (request.SourceAccountId == request.DestinationAccountId)
        {
            return BadRequest("Source and destination accounts cannot be the same.");
        }

        var sourceAccount = await _context.Accounts
            .FirstOrDefaultAsync(a => 
                a.Id == request.SourceAccountId && 
                !a.IsDeleted
            );

        if (sourceAccount == null)
        {
            return BadRequest("Source account not found.");
        }

        if (sourceAccount.Type == AccountType.Credit)
        {
            return BadRequest("Source account cannot be a credit account.");
        }

        var destinationAccount = await _context.Accounts
            .FirstOrDefaultAsync(a => 
                a.Id == request.DestinationAccountId && 
                !a.IsDeleted
            );
        
        if (destinationAccount == null)
        {
            return BadRequest("Destination account not found.");
        }

        if (destinationAccount.Type == AccountType.Credit)
        {
            return BadRequest("Destination account cannot be a credit account.");
        }

        bool isSourcePhysicalCash = sourceAccount.Type == AccountType.PhysicalCash;
        bool isDestinationPhysicalCash = destinationAccount.Type == AccountType.PhysicalCash;

        var sourceCashDenomination = request.SourceCashDenomination ?? new List<TransactionCashDenominationDto>();
        var destinationCashDenomination = request.DestinationCashDenomination ?? new List<TransactionCashDenominationDto>();
        
        // Source Physical Cash Denomination Validation
        if (isSourcePhysicalCash)
        {
            if (request.SourceCashDenomination == null || !request.SourceCashDenomination.Any())
            {
                return BadRequest("Source cash denomination is required for physical cash accounts.");
            }

            if (sourceCashDenomination.All(item => item.Quantity == 0))
            {
                return BadRequest("At least one denomination must have a non-zero quantity.");
            }

            if (sourceCashDenomination.Any(item => !Denominations.Contains(item.DenominationValue)))
            {
                return BadRequest("Invalid cash denomination.");
            }

            if (sourceCashDenomination.GroupBy(item => item.DenominationValue).Any(group => group.Count() > 1))
            {
                return BadRequest("Duplicate denominations are not allowed.");
            }

            decimal total = sourceCashDenomination.Sum(
                item => item.DenominationValue * item.Quantity
            );

            decimal expectedTotal = -request.Amount;

            if (total != expectedTotal)
            {
                return BadRequest("Total amount does not match the total of the cash denominations.");
            }
        }
        else if (request.SourceCashDenomination != null && request.SourceCashDenomination.Any())
        {
            return BadRequest("Cash denominations can only be provided for Physical Cash accounts.");
        }

        // Destination Physical Cash Denomination Validation
        if (isDestinationPhysicalCash)
        {
            if (request.DestinationCashDenomination == null || !request.DestinationCashDenomination.Any())
            {
                return BadRequest("Destination cash denomination is required for physical cash accounts.");
            }

            if (destinationCashDenomination.Any(item => item.Quantity < 0))
                {
                    return BadRequest("Cash denomination quantities cannot be negative.");
                }

            if (destinationCashDenomination.Any(item => !Denominations.Contains(item.DenominationValue)))
            {
                return BadRequest("Invalid cash denomination.");
            }

            if (destinationCashDenomination.GroupBy(item => item.DenominationValue).Any(group => group.Count() > 1))
            {
                return BadRequest("Duplicate denominations are not allowed.");
            }

            decimal total = destinationCashDenomination.Sum(
                item => item.DenominationValue * item.Quantity
            );

            decimal expectedTotal = request.Amount;

            if (total != expectedTotal)
            {
                return BadRequest("Total amount does not match the total of the cash denominations.");
            }
        }
        else if (request.DestinationCashDenomination != null && request.DestinationCashDenomination.Any())
        {
            return BadRequest("Cash denominations can only be provided for Physical Cash accounts.");
        }

        // Start transaction for rollback

        await using var dbTransaction = await _context.Database.BeginTransactionAsync();

        try
        {
            
        }
        catch
        {
            await dbTransaction.RollbackAsync();
            throw;
        }

        // Calculate the source account balance
        var sourceTransaction = _context.Transactions
            .Where(t => 
                !t.IsDeleted &&
                t.AccountId == sourceAccount.Id
            );
        
        var sourceTotalIncome = await sourceTransaction
            .Where(t => 
                t.Type == TransactionType.Income &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var sourceTotalExpense = await sourceTransaction
            .Where(t => 
                t.Type == TransactionType.Expense &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var sourceTotalCreditPayments = await _context.CreditPayments
            .Where(cp => 
                !cp.IsDeleted &&
                cp.SourceAccountId == sourceAccount.Id
            )
            .SumAsync(cp => cp.Amount);

        var sourceTotalTransfers = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.SourceAccountId == sourceAccount.Id
            )
            .SumAsync(tt => tt.Amount);
        
        var sourceTotalTransfersReceived = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.DestinationAccountId == sourceAccount.Id
            )
            .SumAsync(tt => tt.Amount);

        var currentBalance =
            sourceAccount.InitialBalance
            + sourceTotalIncome
            - sourceTotalExpense
            - sourceTotalCreditPayments
            + sourceTotalTransfersReceived
            - sourceTotalTransfers;
            
        if (request.Amount > currentBalance)
        {
            return BadRequest(
                "Insufficient funds in source account."
            );
        }
        
        var transferTransaction = new TransferTransaction
        {
            SourceAccountId = request.SourceAccountId,
            DestinationAccountId = request.DestinationAccountId,
            Amount = request.Amount,
            Description = request.Description?.Trim() ?? "",
            PaymentDate = request.PaymentDate
        };

        _context.TransferTransactions.Add(transferTransaction);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTransferTransaction),
            new { id = transferTransaction.Id },
            ToResponseDto(transferTransaction)
        );
    }

    // PUT: api/TransferTransactions/{id}
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTransferTransaction(
        int id,
        UpdateTransferTransactionDto request
    )
    {
        var transferTransaction = await _context.TransferTransactions
            .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

        if (transferTransaction == null)
        {
            return NotFound("Transaction not found.");
        }

        if (request.SourceAccountId == request.DestinationAccountId)
        {
            return BadRequest("Source and destination accounts cannot be the same.");
        }

        var sourceAccount = await _context.Accounts
            .FirstOrDefaultAsync(a => 
                a.Id == request.SourceAccountId && 
                !a.IsDeleted
            );

        if (sourceAccount == null)
        {
            return BadRequest("Source account not found.");
        }

        if (sourceAccount.Type == AccountType.Credit)
        {
            return BadRequest("Source account cannot be a credit account.");
        }

        var destinationAccount = await _context.Accounts
            .FirstOrDefaultAsync(a => 
                a.Id == request.DestinationAccountId && 
                !a.IsDeleted
            );
        
        if (destinationAccount == null)
        {
            return BadRequest("Destination account not found.");
        }

        if (destinationAccount.Type == AccountType.Credit)
        {
            return BadRequest("Destination account cannot be a credit account.");
        }

        // Calculate the previous source account balance before the update
        var previousSourceAccount = await _context.Accounts
            .FirstOrDefaultAsync(a => 
                a.Id == transferTransaction.SourceAccountId && 
                !a.IsDeleted
            );
        
        var previousSourceTransaction = _context.Transactions
            .Where(t => 
                !t.IsDeleted &&
                t.AccountId == previousSourceAccount!.Id
            );
        
        var previousSourceTotalIncome = await previousSourceTransaction
            .Where(t => 
                t.Type == TransactionType.Income &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var previousSourceTotalExpense = await previousSourceTransaction
            .Where(t => 
                t.Type == TransactionType.Expense &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var previousSourceTotalCreditPayments = await _context.CreditPayments
            .Where(cp => 
                !cp.IsDeleted &&
                cp.SourceAccountId == previousSourceAccount!.Id
            )
            .SumAsync(cp => cp.Amount);
        
        var previousSourceTotalTransfers = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.SourceAccountId == previousSourceAccount!.Id &&
                tt.Id != transferTransaction.Id // Exclude the current transaction being updated
            )
            .SumAsync(tt => tt.Amount);
        
        var previousSourceTotalTransfersReceived = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.DestinationAccountId == previousSourceAccount!.Id &&
                tt.Id != transferTransaction.Id // Exclude the current transaction being updated
            )
            .SumAsync(tt => tt.Amount);
        
        var previousBalance =
            previousSourceAccount!.InitialBalance
            + previousSourceTotalIncome
            - previousSourceTotalExpense
            - previousSourceTotalCreditPayments
            + previousSourceTotalTransfersReceived
            - previousSourceTotalTransfers;
        
        if (request.Amount > previousBalance)
        {
            return BadRequest(
                "Insufficient funds in source account."
            );
        }

        // Calculate the source account balance
        var sourceTransaction = _context.Transactions
            .Where(t => 
                !t.IsDeleted &&
                t.AccountId == sourceAccount.Id
            );
        
        var sourceTotalIncome = await sourceTransaction
            .Where(t => 
                t.Type == TransactionType.Income &&
                t.AccountId == sourceAccount.Id &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var sourceTotalExpense = await sourceTransaction
            .Where(t => 
                t.Type == TransactionType.Expense &&
                t.AccountId == sourceAccount.Id &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var sourceTotalCreditPayments = await _context.CreditPayments
            .Where(cp => 
                !cp.IsDeleted &&
                cp.SourceAccountId == sourceAccount.Id
            )
            .SumAsync(cp => cp.Amount);
        
        var sourceTotalTransfers = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.SourceAccountId == sourceAccount.Id &&
                tt.Id != transferTransaction.Id // Exclude the current transaction being updated
            )
            .SumAsync(tt => tt.Amount);

        var sourceTotalTransfersReceived = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.DestinationAccountId == sourceAccount.Id &&
                tt.Id != transferTransaction.Id // Exclude the current transaction being updated
            )
            .SumAsync(tt => tt.Amount);

        var currentBalance =
            sourceAccount.InitialBalance
            + sourceTotalIncome
            - sourceTotalExpense
            - sourceTotalCreditPayments
            + sourceTotalTransfersReceived
            - sourceTotalTransfers;

        if (request.Amount > currentBalance)
        {
            return BadRequest(
                "Insufficient funds in source account."
            );
        }

        transferTransaction.SourceAccountId = request.SourceAccountId;
        transferTransaction.DestinationAccountId = request.DestinationAccountId;
        transferTransaction.Amount = request.Amount;
        transferTransaction.Description = request.Description?.Trim() ?? "";
        transferTransaction.PaymentDate = request.PaymentDate;

        await _context.SaveChangesAsync();
        
        return Ok(ToResponseDto(transferTransaction));
    }

    // DELETE: api/TransferTransactions/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTransferTransaction(int id)
    {
        var transferTransaction = await _context.TransferTransactions
            .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

        if (transferTransaction == null)
        {
            return NotFound("Transaction not found.");
        }

        // Calculate the source account balance before the update
        var deletedSourceAccount = await _context.Accounts
            .FirstOrDefaultAsync(a => 
                a.Id == transferTransaction.SourceAccountId && 
                !a.IsDeleted
            );
        
        var deletedSourceTransaction = _context.Transactions
            .Where(t => 
                !t.IsDeleted &&
                t.AccountId == deletedSourceAccount!.Id
            );
        
        var deletedSourceTotalIncome = await deletedSourceTransaction
            .Where(t => 
                t.Type == TransactionType.Income &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var deletedSourceTotalExpense = await deletedSourceTransaction
            .Where(t => 
                t.Type == TransactionType.Expense &&
                !t.IsDeleted
            )
            .SumAsync(t => t.Amount);
        
        var deletedSourceTotalCreditPayments = await _context.CreditPayments
            .Where(cp => 
                !cp.IsDeleted &&
                cp.SourceAccountId == deletedSourceAccount!.Id
            )
            .SumAsync(cp => cp.Amount);
        
        var deletedSourceTotalTransfers = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.SourceAccountId == deletedSourceAccount!.Id &&
                tt.Id != transferTransaction.Id // Exclude the current transaction being updated
            )
            .SumAsync(tt => tt.Amount);
        
        var deletedSourceTotalTransfersReceived = await _context.TransferTransactions
            .Where(tt => 
                !tt.IsDeleted &&
                tt.DestinationAccountId == deletedSourceAccount!.Id &&
                tt.Id != transferTransaction.Id // Exclude the current transaction being updated
            )
            .SumAsync(tt => tt.Amount);
        
        var deletedSourceBalance =
            deletedSourceAccount!.InitialBalance
            + deletedSourceTotalIncome
            - deletedSourceTotalExpense
            - deletedSourceTotalCreditPayments
            + deletedSourceTotalTransfersReceived
            - deletedSourceTotalTransfers;
        
        if (transferTransaction.Amount > deletedSourceBalance)
        {
            return BadRequest(
                "Insufficient funds in source account."
            );
        }

        transferTransaction.IsDeleted = true;
        transferTransaction.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Reusable mapping
    private static TransferTransactionResponseDto ToResponseDto(
        TransferTransaction transferTransaction
    )
    {
        return new TransferTransactionResponseDto
        {
            Id = transferTransaction.Id,
            SourceAccountId = transferTransaction.SourceAccountId,
            TransferAccountId = transferTransaction.DestinationAccountId,
            Amount = transferTransaction.Amount,
            Description = transferTransaction.Description,
            PaymentDate = transferTransaction.PaymentDate,
            CreatedAt = transferTransaction.CreatedAt
        };
    }

     private static readonly decimal[] Denominations =
    {
        1000m, 500m, 200m, 100m, 50m, 20m,
        10m, 5m, 1m, 0.25m
    };
}
