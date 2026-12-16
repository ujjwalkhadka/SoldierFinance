using System.ComponentModel.DataAnnotations;
using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;
using SoldierFinance.Shared;

namespace SoldierFinance.Desktop;

public partial class MainWindow : Window
{
    private const string Route = "api/soldiers";
    private HttpClient? client;
    private List<SoldierRecord> allRecords = [];
    private PayrollProfile? payrollDraft;

    public bool LogoutRequested { get; private set; }
    private HttpClient Api => client ??= CreateClient();

    public MainWindow()
    {
        InitializeComponent();
        Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag);
        SetEditor(null);
        Loaded += async (_, _) => await RunAsync(RefreshAsync);
        Closed += (_, _) => client?.Dispose();
    }

    private static HttpClient CreateClient()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        using var settings = JsonDocument.Parse(File.ReadAllText(path));
        var address = settings.RootElement.GetProperty("ApiBaseUrl").GetString();
        if (!Uri.TryCreate(address?.TrimEnd('/') + "/", UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new InvalidOperationException("Set ApiBaseUrl to an absolute HTTP or HTTPS URL in appsettings.json.");

        return new HttpClient { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(15) };
    }

    private async Task RunAsync(Func<Task> operation)
    {
        Workspace.IsEnabled = false;
        Status.Text = "Working...";
        try
        {
            await operation();
        }
        catch (HttpRequestException error)
        {
            Status.Text = error.StatusCode.HasValue
                ? error.Message
                : $"Could not reach {Api.BaseAddress}. Start the API and check ApiBaseUrl. {error.Message}";
        }
        catch (OperationCanceledException)
        {
            Status.Text = "The API request timed out. Check the current record list before retrying.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            Status.Text = error.Message;
        }
        finally
        {
            Workspace.IsEnabled = true;
        }
    }

    private async Task RefreshAsync()
    {
        allRecords = await Api.GetFromJsonAsync<List<SoldierRecord>>(Route) ?? [];
        ApplySearch();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RunAsync(RefreshAsync);

    private void New_Click(object sender, RoutedEventArgs e)
    {
        Records.SelectedItem = null;
        SetEditor(null);
        ServiceNumber.Focus();
        Status.Text = "";
    }

    private void Records_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        SetEditor(Records.SelectedItem as SoldierRecord);

    private void SetEditor(SoldierRecord? record)
    {
        EditorTitle.Text = record is null ? "New soldier record" : $"Edit record {record.ServiceNumber}";
        ServiceNumber.Text = record?.ServiceNumber ?? "";
        FullName.Text = record?.FullName ?? "";
        Rank.Text = record?.Rank ?? "";
        MonthlyPay.Text = record?.MonthlyPay.ToString("F2", CultureInfo.CurrentCulture) ?? "";
        Deductions.Text = (record?.MonthlyDeductions ?? 0m).ToString("F2", CultureInfo.CurrentCulture);
        payrollDraft = record?.PayrollProfile;
        MonthlyPay.IsReadOnly = Deductions.IsReadOnly = payrollDraft is not null;
        FullName.IsReadOnly = !string.IsNullOrWhiteSpace(payrollDraft?.Name);
        DeleteButton.IsEnabled = record is not null;
    }

    private void CancelEdit_Click(object sender, RoutedEventArgs e)
    {
        SetEditor(Records.SelectedItem as SoldierRecord);
        Status.Text = "Unsaved edits discarded.";
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        const NumberStyles amountStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        var culture = CultureInfo.CurrentCulture;
        if (!decimal.TryParse(MonthlyPay.Text.Trim(), amountStyle, culture, out var pay) ||
            !decimal.TryParse(Deductions.Text.Trim(), amountStyle, culture, out var deductions))
        {
            Status.Text = "Enter valid amounts using your local decimal separator and no thousands separators.";
            return;
        }

        var details = new SoldierDetails
        {
            ServiceNumber = ServiceNumber.Text,
            FullName = FullName.Text.Trim(),
            Rank = Rank.Text.Trim(),
            MonthlyPay = pay,
            MonthlyDeductions = deductions,
            PayrollProfile = payrollDraft
        };
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(details, new ValidationContext(details), errors, true))
        {
            Status.Text = string.Join(" ", errors.Select(error => error.ErrorMessage));
            return;
        }

        var selected = Records.SelectedItem as SoldierRecord;
        await RunAsync(async () =>
        {
            using var response = selected is null
                ? await Api.PostAsJsonAsync(Route, details)
                : await Api.PutAsJsonAsync($"{Route}/{selected.Id}", details);
            await CheckResponseAsync(response);
            await RefreshAsync();
            Status.Text = selected is null ? "Record created." : "Record updated.";
        });
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Records.SelectedItem is not SoldierRecord record ||
            MessageBox.Show(this, $"Delete the record for {record.FullName} ({record.ServiceNumber})?",
                "Delete record", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        await RunAsync(async () =>
        {
            using var response = await Api.DeleteAsync($"{Route}/{record.Id}");
            await CheckResponseAsync(response);
            await RefreshAsync();
            Status.Text = "Record deleted.";
        });
    }

    private void ApplySearch()
    {
        var query = Search.Text.Trim();
        var shown = allRecords.Where(row =>
            row.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            row.ServiceNumber.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            row.Rank.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        Records.ItemsSource = shown;
        SetEditor(null);
        Status.Text = $"{shown.Count} of {allRecords.Count} record(s) shown.";
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsInitialized)
            ApplySearch();
    }

    private void ShowAll_Click(object sender, RoutedEventArgs e) => Search.Clear();

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        LogoutRequested = true;
        Close();
    }

    private void Payroll_Click(object sender, RoutedEventArgs e)
    {
        var soldier = new SoldierDetails
        {
            FullName = FullName.Text.Trim(), Rank = Rank.Text.Trim(), PayrollProfile = payrollDraft
        };
        var dialog = new PayrollWindow(soldier) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result is not { } profile)
            return;

        payrollDraft = profile;
        if (!string.IsNullOrWhiteSpace(profile.Name))
            FullName.Text = profile.Name;
        FullName.IsReadOnly = !string.IsNullOrWhiteSpace(profile.Name);
        var totals = profile.Calculate(soldier.PayGrade);
        MonthlyPay.Text = totals.TotalEntitlements.ToString("F2", CultureInfo.CurrentCulture);
        Deductions.Text = totals.TotalDeductions.ToString("F2", CultureInfo.CurrentCulture);
        MonthlyPay.IsReadOnly = Deductions.IsReadOnly = true;
        Status.Text = "Payroll details are ready. Click Save to store them.";
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "Excel workbook (*.xlsx)|*.xlsx", FileName = "SoldierFinance.xlsx" };
        if (dialog.ShowDialog(this) != true)
            return;

        await RunAsync(async () =>
        {
            var records = await Api.GetFromJsonAsync<List<SoldierRecord>>(Route) ?? [];
            ExcelExporter.Save(records, dialog.FileName);
            Status.Text = $"Exported {records.Count} record(s).";
        });
    }

    private async void Samples_Click(object sender, RoutedEventArgs e)
    {
        await RunAsync(async () =>
        {
            var existing = await Api.GetFromJsonAsync<List<SoldierRecord>>(Route) ?? [];
            var numbers = existing.Select(x => x.ServiceNumber).ToHashSet(StringComparer.Ordinal);
            var added = 0;
            foreach (var record in SampleSoldiers.Create().Where(row => !numbers.Contains(row.ServiceNumber)))
            {
                using var response = await Api.PostAsJsonAsync(Route, record);
                if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                    continue;
                await CheckResponseAsync(response);
                added++;
            }
            Search.Clear();
            await RefreshAsync();
            Status.Text = $"Added {added} sample record(s).";
        });
    }

    private static async Task CheckResponseAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        var message = $"The API returned HTTP {(int)response.StatusCode}.";
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (problem.RootElement.TryGetProperty("detail", out var detail))
                message = detail.GetString() ?? message;
        }

        throw new HttpRequestException(message, null, response.StatusCode);
    }
}
