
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

        var currentBalance =
            sourceAccount.InitialBalance
            + sourceTotalIncome
            - sourceTotalExpense
            - sourceTotalCreditPayments;
            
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

        var currentBalance =
            sourceAccount.InitialBalance
            + sourceTotalIncome
            - sourceTotalExpense
            - sourceTotalCreditPayments;
            
        if (request.Amount > currentBalance)
        {
            return BadRequest(
                "Insufficient funds in source account."
            );
        }
        return Ok(ToResponseDto(transferTransaction));
    }

    // DELETE: api/TransferTransactions/{id}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTransferTransaction(int id)
    {
    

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
}
