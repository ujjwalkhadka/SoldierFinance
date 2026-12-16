using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using SoldierFinance.Shared;

namespace SoldierFinance.Desktop;

internal sealed class PayrollWindow : Window
{
    private readonly string? grade;
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
    private readonly StackPanel inputs = new() { Margin = new Thickness(12) };
    private readonly StackPanel entitlements = new() { Margin = new Thickness(12) };
    private readonly StackPanel deductions = new() { Margin = new Thickness(12) };
    private readonly StackPanel summary = new() { Margin = new Thickness(12) };

    public PayrollProfile? Result { get; private set; }

    public PayrollWindow(SoldierDetails soldier)
    {
        grade = soldier.PayGrade;
        var profile = soldier.PayrollProfile ?? new PayrollProfile();
        Title = "Soldier payroll details";
        Width = 680;
        Height = 650;
        MinWidth = 500;
        MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var root = new DockPanel { Margin = new Thickness(16) };
        var heading = new TextBlock
        {
            Text = $"{soldier.FullName}  ·  {soldier.Rank}  ·  {grade ?? "Grade unavailable"}",
            FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12)
        };
        DockPanel.SetDock(heading, Dock.Top);
        root.Children.Add(heading);

        var footer = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        footer.Children.Add(status);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var tabs = new TabControl();
        tabs.Items.Add(Tab("Personal details", inputs));
        tabs.Items.Add(Tab("Entitlements", entitlements));
        tabs.Items.Add(Tab("Deductions", deductions));
        tabs.Items.Add(Tab("Pay summary", summary));
        root.Children.Add(tabs);
        Content = root;

        var first = Field(inputs, "First name", profile.FirstName);
        var middle = Field(inputs, "Middle name", profile.MiddleName);
        var last = Field(inputs, "Last name", profile.LastName);
        var unit = Field(inputs, "Unit", profile.Unit);
        var years = Field(inputs, "Years of service", profile.YearsOfService);
        var station = new ComboBox { IsEditable = true, ItemsSource = BahRates2026.Stations, Text = profile.DutyStation };
        AddField(inputs, "Duty station", station);
        var dependents = Check(inputs, "With dependents", profile.WithDependents);
        var quarters = Check(inputs, "Government quarters", profile.GovernmentQuarters);
        var manualBah = Field(inputs, "Manual BAH for an unlisted station", profile.ManualBah);
        var oha = Field(inputs, "Overseas housing allowance (OHA)", profile.Oha);
        var clothing = Field(inputs, "Clothing allowance", profile.Clothing);
        var fsa = Field(inputs, "Family separation allowance (FSA)", profile.Fsa);
        var special = Field(inputs, "Special pay", profile.SpecialPay);
        var federal = Field(inputs, "Federal tax", profile.FederalTax);
        var state = Field(inputs, "State tax", profile.StateTax);
        var insurance = Field(inputs, "Life insurance (SGLI)", profile.Insurance);
        var allotments = Field(inputs, "Allotments and debt", profile.AllotmentsDebt);

        Button AddButton(string caption, bool cancel = false)
        {
            var button = new Button { Content = caption, IsCancel = cancel, Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(6, 0, 0, 0) };
            actions.Children.Add(button);
            return button;
        }

        PayrollProfile ReadInputs() => new()
        {
            FirstName = first.Text.Trim(), MiddleName = middle.Text.Trim(), LastName = last.Text.Trim(),
            Unit = unit.Text.Trim(), YearsOfService = Amount(years, "Years of service"),
            DutyStation = station.Text.Trim(), WithDependents = dependents.IsChecked == true,
            GovernmentQuarters = quarters.IsChecked == true,
            ManualBah = string.IsNullOrWhiteSpace(manualBah.Text) ? null : Amount(manualBah, "Manual BAH"),
            Oha = Amount(oha, "OHA"), Clothing = Amount(clothing, "Clothing allowance"),
            Fsa = Amount(fsa, "FSA"), SpecialPay = Amount(special, "Special pay"),
            FederalTax = Amount(federal, "Federal tax"), StateTax = Amount(state, "State tax"),
            Insurance = Amount(insurance, "Life insurance"), AllotmentsDebt = Amount(allotments, "Allotments and debt")
        };

        void Calculate(bool accept)
        {
            try
            {
                var candidate = ReadInputs();
                ShowAmounts(candidate.Calculate(grade));
                status.Text = "2026 estimate. Use Save in the main window to write the record to SQL Server.";
                if (accept)
                {
                    Result = candidate;
                    DialogResult = true;
                }
                else
                {
                    tabs.SelectedIndex = 1;
                }
            }
            catch (ArgumentException error)
            {
                ClearAmounts();
                status.Text = error.Message;
            }
        }

        AddButton("Calculate").Click += (_, _) => Calculate(false);
        AddButton("Use these details").Click += (_, _) => Calculate(true);
        AddButton("Cancel", true);
        if (soldier.PayrollProfile is not null)
        {
            ShowAmounts(profile.Calculate(grade));
            tabs.SelectedIndex = 1;
        }
        else
        {
            ClearAmounts();
            status.Text = "Enter payroll details, then calculate the 2026 estimate.";
        }
    }

    private void ShowAmounts(PayrollAmounts pay)
    {
        ListAmounts(entitlements, ("Basic pay", pay.BasicPay), ("BAH", pay.Bah), ("BAS", pay.Bas),
            ("OHA", pay.Oha), ("Clothing allowance", pay.Clothing), ("FSA", pay.Fsa),
            ("Special pay", pay.SpecialPay), ("Total entitlements", pay.TotalEntitlements));
        ListAmounts(deductions, ("Federal tax", pay.FederalTax), ("State tax", pay.StateTax),
            ("Social Security", pay.SocialSecurity), ("Medicare", pay.Medicare), ("SGLI", pay.Insurance),
            ("Allotments and debt", pay.AllotmentsDebt), ("Total deductions", pay.TotalDeductions));
        ListAmounts(summary, ("Total entitlements", pay.TotalEntitlements), ("Total deductions", pay.TotalDeductions),
            ("Net monthly pay", pay.NetPay), ("Mid-month deposit", pay.MidMonthPay), ("End-of-month deposit", pay.EndMonthPay));
    }

    private void ClearAmounts()
    {
        foreach (var section in new[] { entitlements, deductions, summary })
        {
            section.Children.Clear();
            section.Children.Add(new TextBlock { Text = "Calculate payroll to see these amounts." });
        }
    }

    private static void ListAmounts(Panel panel, params (string Label, decimal Amount)[] amounts)
    {
        panel.Children.Clear();
        foreach (var (label, amount) in amounts)
            panel.Children.Add(new TextBlock { Text = $"{label}: {amount:N2}", Margin = new Thickness(0, 0, 0, 8) });
    }

    private static TabItem Tab(string title, Panel content) => new()
    {
        Header = title, Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
    };

    private static TextBox Field(Panel panel, string label, object? value)
    {
        var input = new TextBox { Text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? "", Padding = new Thickness(4) };
        AddField(panel, label, input);
        return input;
    }

    private static void AddField(Panel panel, string text, Control input)
    {
        panel.Children.Add(new Label { Content = text, Target = input });
        input.Margin = new Thickness(0, 0, 0, 6);
        panel.Children.Add(input);
    }

    private static CheckBox Check(Panel panel, string text, bool value)
    {
        var input = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 7, 0, 4) };
        panel.Children.Add(input);
        return input;
    }

    private static decimal Amount(TextBox input, string label)
    {
        if (decimal.TryParse(input.Text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign |
            NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.CurrentCulture, out var value))
            return value;
        throw new ArgumentException($"Enter a valid number for {label}.");
    }
}
