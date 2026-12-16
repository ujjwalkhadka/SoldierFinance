const search = document.querySelector("#search");
const rank = document.querySelector("#rank");
const refresh = document.querySelector("#refresh");
const status = document.querySelector("#status");
const tableBody = document.querySelector("#records");
const sortButtons = [...document.querySelectorAll("[data-sort]")];
const textOrder = new Intl.Collator(undefined, { numeric: true, sensitivity: "base" });
const amountFormat = new Intl.NumberFormat(undefined, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
});

let records = [];
let sortField = "fullName";
let ascending = true;
let loading = false;
let loadFailed = false;
let selectedId = null;

function renderRecords() {
    const query = search.value.trim().toLocaleLowerCase();
    const filtered = records.filter(record =>
        (!rank.value || record.rank === rank.value) &&
        (record.fullName.toLocaleLowerCase().includes(query) ||
         String(record.serviceNumber).includes(query)));
    filtered.sort((left, right) => {
        const a = left[sortField] ?? "";
        const b = right[sortField] ?? "";
        const order = typeof a === "number" ? a - b : textOrder.compare(a, b);
        return (ascending ? order : -order) || textOrder.compare(left.serviceNumber, right.serviceNumber);
    });

    tableBody.replaceChildren();
    if (filtered.length === 0) {
        const cell = tableBody.insertRow().insertCell();
        cell.colSpan = sortButtons.length;
        cell.className = "empty";
        cell.textContent = loading ? "Loading records..." :
            loadFailed ? "Records are unavailable." :
            records.length ? "No records match these filters." : "No soldier records yet.";
    }

    for (const record of filtered) {
        const row = tableBody.insertRow();
        const fields = [
            [record.id, "service"],
            [record.serviceNumber, "service"],
            [record.fullName, "name"],
            [record.rank, ""],
            [record.payGrade ?? "—", "service"],
            [amountFormat.format(record.monthlyPay), "number"],
            [amountFormat.format(record.monthlyDeductions), "number"],
            [amountFormat.format(record.netMonthlyPay), "number net"]
        ];

        for (const [value, className] of fields) {
            const cell = row.insertCell();
            cell.className = className;
            if (className === "name") {
                const link = document.createElement("button");
                link.type = "button";
                link.className = "record-link";
                link.textContent = value;
                link.addEventListener("click", () => showPayroll(record, true));
                cell.append(link);
            } else {
                cell.textContent = value;
            }
        }
    }

    if (!loading && !loadFailed)
        status.textContent = filtered.length === records.length
            ? `${records.length} ${records.length === 1 ? "record" : "records"}`
            : `Showing ${filtered.length} of ${records.length} records`;
}

async function loadRecords() {
    loading = true;
    refresh.disabled = true;
    status.classList.remove("error");
    status.textContent = "Loading records...";
    renderRecords();

    try {
        const response = await fetch("/api/soldiers", { cache: "no-store" });
        if (!response.ok)
            throw new Error(`HTTP ${response.status}`);

        records = await response.json();
        const selectedRank = rank.value;
        const ranks = [...new Set(records.map(record => record.rank))].sort(textOrder.compare);
        rank.replaceChildren(new Option("All ranks", ""),
            ...ranks.map(value => new Option(value, value)));
        if (ranks.includes(selectedRank))
            rank.value = selectedRank;
        const selected = records.find(record => record.id === selectedId);
        if (selected)
            showPayroll(selected);
        else
            document.querySelector("#payroll-details").hidden = true;
        loadFailed = false;
    } catch {
        loadFailed = true;
        status.classList.add("error");
        status.textContent = records.length
            ? "Could not refresh. Showing the last loaded records."
            : "Could not load records. Check that the API is running and try Refresh.";
    } finally {
        loading = false;
        refresh.disabled = false;
        renderRecords();
    }
}

function showPayroll(record, focus = false) {
    selectedId = record.id;
    const details = document.querySelector("#payroll-details");
    const heading = document.querySelector("#payroll-heading");
    const meta = document.querySelector("#payroll-meta");
    const breakdown = document.querySelector("#payroll-breakdown");
    const pay = record.payroll;
    const profile = record.payrollProfile;
    details.hidden = false;
    heading.textContent = record.fullName;
    breakdown.replaceChildren();

    if (!pay || !profile) {
        meta.textContent = `${record.rank} · No payroll breakdown saved. Add payroll details in WPF.`;
    } else {
        meta.textContent = `${record.rank} · ${record.payGrade} · 2026 monthly pay estimate`;
        const group = (title, items) => {
            const section = document.createElement("section");
            const label = document.createElement("h3");
            label.textContent = title;
            const list = document.createElement("dl");
            for (const [name, value] of items) {
                const row = document.createElement("div");
                const term = document.createElement("dt");
                const amount = document.createElement("dd");
                term.textContent = name;
                amount.textContent = typeof value === "number" ? amountFormat.format(value) : value;
                row.append(term, amount);
                list.append(row);
            }
            section.append(label, list);
            breakdown.append(section);
        };

        group("Personal details", [
            ["Service number", record.serviceNumber], ["Unit", profile.unit || "—"],
            ["Duty station", profile.dutyStation], ["Years of service", String(profile.yearsOfService)],
            ["Dependents", profile.withDependents ? "Yes" : "No"],
            ["Government quarters", profile.governmentQuarters ? "Yes" : "No"]
        ]);
        group("Entitlements", [
            ["Basic pay", pay.basicPay], ["BAH", pay.bah], ["BAS", pay.bas], ["OHA", pay.oha],
            ["Clothing allowance", pay.clothing], ["FSA", pay.fsa], ["Special pay", pay.specialPay],
            ["Total entitlements", pay.totalEntitlements]
        ]);
        group("Deductions", [
            ["Federal tax", pay.federalTax], ["State tax", pay.stateTax],
            ["Social Security", pay.socialSecurity], ["Medicare", pay.medicare], ["SGLI", pay.insurance],
            ["Allotments and debt", pay.allotmentsDebt], ["Total deductions", pay.totalDeductions]
        ]);
        group("Pay summary", [
            ["Total entitlements", pay.totalEntitlements], ["Total deductions", pay.totalDeductions],
            ["Net monthly pay", pay.netPay], ["Mid-month deposit", pay.midMonthPay],
            ["End-of-month deposit", pay.endMonthPay]
        ]);
    }

    if (focus) {
        heading.focus();
        details.scrollIntoView({ block: "nearest" });
    }
}

search.addEventListener("input", renderRecords);
rank.addEventListener("change", renderRecords);
refresh.addEventListener("click", loadRecords);
for (const button of sortButtons) {
    button.addEventListener("click", () => {
        ascending = sortField === button.dataset.sort ? !ascending : true;
        sortField = button.dataset.sort;

        for (const heading of sortButtons) {
            const active = heading === button;
            if (active)
                heading.parentElement.setAttribute("aria-sort", ascending ? "ascending" : "descending");
            else
                heading.parentElement.removeAttribute("aria-sort");
            heading.querySelector("span").textContent = active ? (ascending ? "↑" : "↓") : "";
        }
        renderRecords();
    });
}

loadRecords();
