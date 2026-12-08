# FAFSA Edit Rule Processor

A small web service that checks FAFSA application data against a set of validation rules ("edits") and reports, for every rule, whether it passed, failed or did not apply, plus what to fix.

Built with **C# / ASP.NET Core (.NET 10)** and tested with **xUnit**. Design choices and trade-offs are in [DECISIONS.md](DECISIONS.md).

## What it does

`POST` an application and get back:

- an overall **status**: `Valid`, `ValidWithWarnings` or `Invalid`
- a **summary** (how many rules passed, failed, did not apply, and failures by severity)
- one **result per rule**: id, name, severity, outcome, a plain-English message, the JSON fields involved, and how to fix it

All rules run on every request. The service never stops at the first problem, so the applicant sees everything to correct at once.

| Id | Rule | Checks |
|----|------|--------|
| E001 | Student Age | Student is at least 14 on the evaluation date (configurable) |
| E002 | SSN Format | Student SSN is 9 digits (`123456789` or `123-45-6789`); spouse SSN too, if given |
| E003 | Dependent Parent Income | If dependent, parent income is reported (0 is allowed) |
| E004 | Income Validation | No reported income is negative |
| E005 | Household Logic | Number in college ≤ number in household; both present and ≥ 1 |
| E006 | State Code | Valid two-letter code: 50 states, DC, 5 inhabited territories |
| E007 | Marital Status | If married, spouse first name, last name and SSN are given |

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download) or later (`dotnet --version`)

## Build, test, run

From the repository root:

```powershell
dotnet build
```

```powershell
dotnet test
```

```powershell
dotnet run --project src/FafsaEdits.Api
```

The service listens on **http://localhost:5080**. Stop it with `Ctrl+C`.

In Visual Studio or VS Code (REST Client extension), open [`src/FafsaEdits.Api/FafsaEdits.Api.http`](src/FafsaEdits.Api/FafsaEdits.Api.http) and click **Send request** on any of the ready-made demo requests: both samples, edge cases, a batch, rules, health and metrics.

## Example API calls

Two sample applications from the assignment are in [`samples/`](samples). The commands below use `curl.exe` (built into Windows 10+, and `curl` on macOS/Linux), run from the repository root while the service is running.

### Validate one application

```powershell
curl.exe -s -X POST http://localhost:5080/api/v1/applications/validate -H "Content-Type: application/json" -d "@samples/valid-application.json"
```

Response (trimmed):

```json
{
  "status": "Valid",
  "ruleSetVersion": "2026-27.1",
  "evaluationDate": "2026-12-07",
  "summary": { "rulesEvaluated": 7, "passed": 6, "failed": 0, "notApplicable": 1, "errors": 0, "warnings": 0, "infos": 0 },
  "results": [
    { "ruleId": "E001", "ruleName": "Student Age", "severity": "Error", "outcome": "Passed", "fields": [] },
    "...",
    { "ruleId": "E007", "ruleName": "Marital Status", "severity": "Error", "outcome": "NotApplicable",
      "message": "Only applies to married students.", "fields": [] }
  ]
}
```

The invalid sample breaks all seven rules:

```powershell
curl.exe -s -X POST http://localhost:5080/api/v1/applications/validate -H "Content-Type: application/json" -d "@samples/invalid-application.json"
```

```json
{
  "status": "Invalid",
  "ruleSetVersion": "2026-27.1",
  "evaluationDate": "2026-12-07",
  "summary": { "rulesEvaluated": 7, "passed": 0, "failed": 7, "notApplicable": 0, "errors": 7, "warnings": 0, "infos": 0 },
  "results": [
    { "ruleId": "E001", "ruleName": "Student Age", "severity": "Error", "outcome": "Failed",
      "message": "Student is 11 years old; the minimum age is 14.",
      "fields": ["studentInfo.dateOfBirth"],
      "howToFix": "Check the student's date of birth (format YYYY-MM-DD). The student must be at least 14 years old." },
    { "ruleId": "E002", "ruleName": "SSN Format", "severity": "Error", "outcome": "Failed",
      "message": "Student SSN must be exactly 9 digits.", "fields": ["studentInfo.ssn"], "howToFix": "..." },
    { "ruleId": "E003", "ruleName": "Dependent Parent Income", "severity": "Error", "outcome": "Failed",
      "message": "Parent income is required because the student is dependent.", "fields": ["income.parentIncome"], "howToFix": "..." },
    { "ruleId": "E004", "ruleName": "Income Validation", "severity": "Error", "outcome": "Failed",
      "message": "Student income cannot be negative.", "fields": ["income.studentIncome"], "howToFix": "..." },
    { "ruleId": "E005", "ruleName": "Household Logic", "severity": "Error", "outcome": "Failed",
      "message": "Number in college (5) cannot exceed number in household (2).",
      "fields": ["household.numberInCollege", "household.numberInHousehold"], "howToFix": "..." },
    { "ruleId": "E006", "ruleName": "State Code", "severity": "Error", "outcome": "Failed",
      "message": "'XX' is not a valid US state or territory code.", "fields": ["stateOfResidence"], "howToFix": "..." },
    { "ruleId": "E007", "ruleName": "Marital Status", "severity": "Error", "outcome": "Failed",
      "message": "Spouse information is required because the student is married.",
      "fields": ["spouseInfo.firstName", "spouseInfo.lastName", "spouseInfo.ssn"], "howToFix": "..." }
  ]
}
```

PowerShell alternative, which prints the results as a table:

```powershell
(Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/v1/applications/validate -ContentType "application/json" -InFile samples/invalid-application.json).results | Format-Table ruleId, outcome, message
```

### Validate a batch

Send a JSON array (up to 1,000 applications; configurable). Results come back in the same order, each with its `index`.

```powershell
curl.exe -s -X POST http://localhost:5080/api/v1/applications/validate-batch -H "Content-Type: application/json" -d "@samples/batch.json"
```

```json
{ "total": 2, "valid": 1, "validWithWarnings": 0, "invalid": 1,
  "results": [
    { "index": 0, "result": { "status": "Valid", "...": "..." } },
    { "index": 1, "result": { "status": "Invalid", "...": "..." } }
  ] }
```

### Other endpoints

| Method | Path | Purpose |
|--------|------|---------|
| `GET` | `/api/v1/rules` | Lists every rule with its current severity and whether it is enabled |
| `GET` | `/health` | Health check (`Healthy`) |
| `GET` | `/metrics` | Counters: applications validated, by status, failures per rule |

### Status codes

- **200**: the application was read and validated. A failing application is still a 200, because "invalid" is a normal business answer, not an HTTP error.
- **400**: the body could not be read (malformed JSON, empty body, a date that is not `YYYY-MM-DD`, text where a number is expected). The response is a standard ProblemDetails object naming the field, for example `$.studentInfo.dateOfBirth`.

## Configuration

Rule settings live in [`src/FafsaEdits.Api/appsettings.json`](src/FafsaEdits.Api/appsettings.json) under `EditRules`:

```json
"EditRules": {
  "RuleSetVersion": "2026-27.1",
  "MinimumStudentAge": 14,
  "Rules": {
    "E004": { "Enabled": true, "Severity": "Error" }
  }
}
```

- `Severity` (`Error`, `Warning`, `Info`) and `Enabled` can be changed per rule.
- Changes to `appsettings.json` are picked up **while the service is running**, with no restart; the next request uses them.
- Any setting can also come from environment variables, for example `EditRules__MinimumStudentAge=16` or `EditRules__Rules__E005__Severity=Warning`.

Logs are JSON lines in production (easy to ship to a log platform) and single-line text in Development. Logs record outcomes and rule ids only, never names, SSNs or dates of birth.

## Project layout

```
src/FafsaEdits.Core/       Rules and engine (no web dependencies)
  Model/                   FafsaApplication and its parts
  Engine/                  IEditRule, EditRuleEngine, results, severity, options
  Rules/                   One class per rule (E001–E007)
src/FafsaEdits.Api/        ASP.NET Core API: controllers, metrics, configuration
tests/FafsaEdits.Tests/    Unit tests per rule, engine tests, API integration tests
samples/                   The two sample applications from the assignment
```

## Adding a rule

1. Add a class in `src/FafsaEdits.Core/Rules/` that implements `IEditRule` (give it the next id, such as `E008`).
2. Add tests in `tests/FafsaEdits.Tests/Rules/`.

That's it: rules are discovered automatically at startup. See [DECISIONS.md](DECISIONS.md#extensibility) for more.

## Time spent

About **1 hour 30 minutes** in total, tracked by clock from first setup to final docs (13:22–14:52 on 7 December 2026). That includes roughly 10 minutes of tooling setup at the start before I settled on .NET.
