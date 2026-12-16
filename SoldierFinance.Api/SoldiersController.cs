using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SoldierFinance.Shared;

namespace SoldierFinance.Api;

[ApiController]
[Route("api/soldiers")]
public sealed class SoldiersController(FinanceDbContext database) : ControllerBase
{
    [HttpGet]
    public async Task<List<SoldierRecord>> List(CancellationToken cancellationToken) =>
        await database.Soldiers.AsNoTracking().OrderBy(x => x.FullName).ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SoldierRecord>> Get(int id, CancellationToken cancellationToken)
    {
        var record = await database.Soldiers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return record is null ? NotFound() : record;
    }

    [HttpPost]
    public async Task<ActionResult<SoldierRecord>> Create(SoldierDetails input, CancellationToken cancellationToken)
    {
        var record = new SoldierRecord();
        var validationError = ApplyDetails(record, input);
        if (validationError is not null)
            return validationError;
        database.Soldiers.Add(record);
        var error = await SaveAsync(cancellationToken);
        if (error is not null)
            return error;

        return CreatedAtAction(nameof(Get), new { id = record.Id }, record);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SoldierDetails input, CancellationToken cancellationToken)
    {
        var record = await database.Soldiers.FindAsync([id], cancellationToken);
        if (record is null)
            return NotFound();

        var validationError = ApplyDetails(record, input);
        if (validationError is not null)
            return validationError;
        var error = await SaveAsync(cancellationToken);
        return error ?? (ActionResult)NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await database.Soldiers.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 0 ? NotFound() : NoContent();
    }

    private ActionResult? ApplyDetails(SoldierRecord record, SoldierDetails input)
    {
        var profile = input.PayrollProfile ?? record.PayrollProfile;
        PayrollAmounts? payroll;
        try
        {
            payroll = profile?.Calculate(input.PayGrade);
        }
        catch (ArgumentException error)
        {
            return Problem(statusCode: 400, detail: error.Message);
        }

        record.ServiceNumber = input.ServiceNumber;
        record.FullName = string.IsNullOrWhiteSpace(profile?.Name) ? input.FullName.Trim() : profile.Name;
        record.Rank = input.Rank.Trim();
        record.PayrollProfile = profile;
        record.MonthlyPay = payroll?.TotalEntitlements ?? input.MonthlyPay;
        record.MonthlyDeductions = payroll?.TotalDeductions ?? input.MonthlyDeductions;
        return null;
    }

    private async Task<ActionResult?> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Problem(statusCode: 409, detail: "This service number already exists.");
        }
    }
}
