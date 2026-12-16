namespace SoldierFinance.Shared;

public sealed record PayrollProfile
{
    public string FirstName { get; init; } = "";
    public string MiddleName { get; init; } = "";
    public string LastName { get; init; } = "";
    public string Unit { get; init; } = "";
    public string DutyStation { get; init; } = "Fort Hood, TX (TX286)";
    public decimal YearsOfService { get; init; } = 5;
    public bool WithDependents { get; init; } = true;
    public bool GovernmentQuarters { get; init; }
    public decimal? ManualBah { get; init; }
    public decimal Oha { get; init; }
    public decimal Clothing { get; init; }
    public decimal Fsa { get; init; }
    public decimal SpecialPay { get; init; }
    public decimal FederalTax { get; init; } = 300;
    public decimal StateTax { get; init; }
    public decimal Insurance { get; init; } = 100;
    public decimal AllotmentsDebt { get; init; }

    public string Name => string.Join(" ", new[] { FirstName, MiddleName, LastName }
        .Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()));

    public PayrollAmounts Calculate(string? grade)
    {
        if (string.IsNullOrWhiteSpace(DutyStation) || DutyStation.Length > 100 || Unit is null || Unit.Length > 100)
            throw new ArgumentException("Enter a duty station and use at most 100 characters for station and unit.");
        if (Name.Length > 100)
            throw new ArgumentException("The combined name must have at most 100 characters.");

        decimal[] entered = [ManualBah ?? 0, Oha, Clothing, Fsa, SpecialPay, FederalTax, StateTax, Insurance, AllotmentsDebt];
        if (entered.Any(value => value < 0 || value > 100_000 || decimal.Round(value, 2) != value))
            throw new ArgumentException("Payroll amounts must be between 0 and 100,000 and have at most two decimals.");

        var basicPay = PayRates2026.BasicPay(grade ?? "", YearsOfService);
        decimal bah = 0;
        if (!GovernmentQuarters && Oha == 0 &&
            !BahRates2026.TryGetRate(DutyStation, grade ?? "", WithDependents, out bah))
            bah = ManualBah ?? throw new ArgumentException("Enter a manual BAH rate for this duty station.");

        return new PayrollAmounts(basicPay, bah, PayRates2026.EnlistedBas, Oha, Clothing, Fsa, SpecialPay,
            FederalTax, StateTax, PayRates2026.Round(basicPay * 0.062m),
            PayRates2026.Round(basicPay * 0.0145m), Insurance, AllotmentsDebt);
    }
}

public sealed record PayrollAmounts(decimal BasicPay, decimal Bah, decimal Bas, decimal Oha, decimal Clothing,
    decimal Fsa, decimal SpecialPay, decimal FederalTax, decimal StateTax, decimal SocialSecurity,
    decimal Medicare, decimal Insurance, decimal AllotmentsDebt)
{
    public decimal TotalEntitlements => BasicPay + Bah + Bas + Oha + Clothing + Fsa + SpecialPay;
    public decimal TotalDeductions => FederalTax + StateTax + SocialSecurity + Medicare + Insurance + AllotmentsDebt;
    public decimal NetPay => TotalEntitlements - TotalDeductions;
    public decimal MidMonthPay => PayRates2026.Round(NetPay / 2);
    public decimal EndMonthPay => NetPay - MidMonthPay;
}
