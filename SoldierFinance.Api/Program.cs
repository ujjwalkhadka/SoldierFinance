using Microsoft.EntityFrameworkCore;
using SoldierFinance.Api;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.WriteIndented = true);
builder.Services.AddDbContext<FinanceDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SoldierFinance")));
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
    await database.Database.EnsureCreatedAsync();
    await database.Database.ExecuteSqlRawAsync("""
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        DECLARE @lockResult int;
        EXEC @lockResult = sys.sp_getapplock
            @Resource = N'SoldierFinance.PayrollSchema', @LockMode = 'Exclusive',
            @LockOwner = 'Transaction', @LockTimeout = 10000;
        IF @lockResult < 0
            THROW 50003, 'Could not lock the soldier schema for the payroll upgrade.', 1;
        IF ISNULL(COLUMNPROPERTY(OBJECT_ID(N'dbo.Soldiers'), N'Id', 'IsIdentity'), 0) <> 1
            THROW 50004, 'The Soldiers table requires the original integer identity ID schema.', 1;
        IF COL_LENGTH(N'dbo.Soldiers', N'PayrollProfile') IS NULL
            ALTER TABLE dbo.Soldiers ADD PayrollProfile nvarchar(max) NULL;
        COMMIT TRANSACTION;
        """);
}

app.UseStaticFiles();
app.MapGet("/", () => Results.Redirect("/soldiers.html"));
app.MapControllers();
app.Run();
