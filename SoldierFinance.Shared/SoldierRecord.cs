using System.ComponentModel.DataAnnotations;

namespace SoldierFinance.Shared;

public class SoldierDetails : IValidatableObject
{
    [Required, StringLength(30), RegularExpression("[0-9]{9}", ErrorMessage = "Enter exactly nine digits for the service number.")]
    public string ServiceNumber { get; set; } = "";

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, StringLength(50)]
    public string Rank { get; set; } = "";

    [Range(typeof(decimal), "0", "9999999999.99")]
    public decimal MonthlyPay { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99")]
    public decimal MonthlyDeductions { get; set; }

    public PayrollProfile? PayrollProfile { get; set; }

    public string? PayGrade => Rank.Trim().ToUpperInvariant() switch
    {
        "PRIVATE" => "E-1 / E-2",
        "PV1" or "PRIVATE E-1" or "PRIVATE ENLISTED ONE" => "E-1",
        "PV2" or "PRIVATE E-2" or "PRIVATE ENLISTED TWO" => "E-2",
        "PFC" or "PRIVATE FIRST CLASS" => "E-3",
        "SPC" or "SPECIALIST" or "CPL" or "CORPORAL" => "E-4",
        "SGT" or "SERGEANT" => "E-5",
        "SSG" or "STAFF SERGEANT" => "E-6",
        "SFC" or "SERGEANT FIRST CLASS" => "E-7",
        "MSG" or "MASTER SERGEANT" or "1SG" or "FIRST SERGEANT" => "E-8",
        "SGM" or "SERGEANT MAJOR" or "CSM" or "COMMAND SERGEANT MAJOR"
            or "SMA" or "SERGEANT MAJOR OF THE ARMY" => "E-9",
        "WO1" or "WARRANT OFFICER 1" or "WARRANT OFFICER ONE" => "W-1",
        "CW2" or "CHIEF WARRANT OFFICER 2" or "CHIEF WARRANT OFFICER TWO" => "W-2",
        "CW3" or "CHIEF WARRANT OFFICER 3" or "CHIEF WARRANT OFFICER THREE" => "W-3",
        "CW4" or "CHIEF WARRANT OFFICER 4" or "CHIEF WARRANT OFFICER FOUR" => "W-4",
        "CW5" or "CHIEF WARRANT OFFICER 5" or "CHIEF WARRANT OFFICER FIVE" => "W-5",
        "2LT" or "SECOND LIEUTENANT" => "O-1",
        "1LT" or "FIRST LIEUTENANT" => "O-2",
        "CPT" or "CAPTAIN" => "O-3",
        "MAJ" or "MAJOR" => "O-4",
        "LTC" or "LIEUTENANT COLONEL" => "O-5",
        "COL" or "COLONEL" => "O-6",
        "BG" or "BRIGADIER GENERAL" => "O-7",
        "MG" or "MAJOR GENERAL" => "O-8",
        "LTG" or "LIEUTENANT GENERAL" => "O-9",
        "GEN" or "GENERAL" => "O-10",
        _ => null
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PayrollProfile is null && MonthlyDeductions > MonthlyPay)
            yield return new ValidationResult("Deductions cannot exceed monthly pay.",
                [nameof(MonthlyDeductions)]);

        if (decimal.Round(MonthlyPay, 2) != MonthlyPay ||
            decimal.Round(MonthlyDeductions, 2) != MonthlyDeductions)
            yield return new ValidationResult("Enter amounts with up to two decimal places.",
                [nameof(MonthlyPay), nameof(MonthlyDeductions)]);
    }
}

public sealed class SoldierRecord : SoldierDetails
{
    public int Id { get; set; }

    public PayrollAmounts? Payroll => PayrollProfile?.Calculate(PayGrade);

    public decimal NetMonthlyPay => MonthlyPay - MonthlyDeductions;
}
