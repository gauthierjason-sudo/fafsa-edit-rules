# Design decisions

This file explains how the service is built, why, and what I assumed where the assignment left room for judgment.

## The open questions, answered

Short answers to the questions the assignment asks; each links to the full reasoning below.

**Rule Representation: How are rules defined? (code, config file, database, DSL?)**
In code, with configuration for what changes. Each rule is one small C# class implementing `IEditRule` (id, name, default severity, how-to-fix text, and an `Evaluate` method). Whether a rule is enabled, its severity, the minimum age and the rule-set version live in `appsettings.json` and reload without a restart. [Details](#rule-representation)

**Rule Priority: Do some rules run before others? Does order matter?**
No, order does not matter. Rules only read the application; none changes it or depends on another rule's result, so any order gives the same outcome. They run in rule-id order (E001…E007) only so responses and logs are predictable. [Details](#rule-priority-and-order)

**Error Handling: Stop at first error or collect all errors?**
Collect all. Every enabled rule runs on every application, so the applicant sees everything to fix at once. Missing data is reported by the relevant rule rather than rejected; only unreadable input (bad JSON, a malformed date) returns HTTP 400. If a rule itself crashes, it is reported as a failed `Error` and the other rules still run. [Details](#error-handling-collect-all)

**Rule Conflicts: What if rules contradict each other?**
They are designed not to: each rule owns exactly one concern. For example, E002 checks an SSN's *format* while E007 checks that a married student *provides* spouse details; E003 checks parent income is *present* while E004 checks it is *not negative*. Each failure gets its own message, so related failures never contradict. Duplicate rule ids stop the service from starting. [Details](#rule-conflicts)

**Performance: How do you efficiently apply many rules to many applications?**
Rules are stateless, CPU-only and shared as singletons, so evaluating all seven takes microseconds and is thread-safe, and one instance handles thousands of applications per second. The service is stateless, so it scales out behind a load balancer; at very large volume the same engine would run in queue-fed workers. I kept the API to the single-application endpoint the assignment asks for; a batch endpoint would be a small addition on top of the same engine. [Details](#performance-and-throughput)

**Extensibility: How easy is it to add new rules?**
Add one class that implements `IEditRule`, plus its tests. Rules are discovered automatically at startup, so no other code changes; the new rule appears in results, `/api/v1/rules` and metrics. Changing a rule's severity or turning it off is a configuration change, with no redeploy. [Details](#extensibility)

**Severity Levels: How do you categorize different types of violations?**
Three levels: `Error` (must be fixed; makes the application `Invalid`), `Warning` (needs review but does not block; `ValidWithWarnings`) and `Info` (a note; no effect on status). All seven rules default to `Error` because each describes missing or impossible data; severity can be changed per rule in configuration. [Details](#severity-levels)

## Rule representation

**Choice: code, with configuration for the parts that change.**

Each rule is a class implementing:

```csharp
public interface IEditRule
{
    string Id { get; }              // "E001": used in results, logs and config
    string Name { get; }
    Severity DefaultSeverity { get; }
    string HowToFix { get; }
    RuleCheck Evaluate(FafsaApplication application, RuleContext context);
}
```

A rule returns `Passed`, `Failed` (with a message and the JSON fields involved) or `NotApplicable` (with the reason).

Why code rather than a config file, database or DSL:

- **The seven rules are logic, not data.** "If married, spouse name and SSN are required" or "age on the evaluation date, handling Feb 29" are easy and safe to express in code and hard to express in a generic config format without building a small programming language.
- **Type safety and tests.** The compiler catches typos in field names, and every rule has focused unit tests. A DSL would need its own parser, validator and tests before it validated a single application.
- **Reviewable change history.** Rule changes go through code review and git history, which matters for an audited process like financial aid.

What *is* configuration, because it changes without new logic: whether a rule is enabled, its severity, the minimum age, and the rule-set version label. These reload while the service runs.

**Trade-off:** a business analyst cannot add a brand-new kind of rule without a developer. If that became a real need, the next step would be data-driven rules for the common shapes (required-if, range, allowed-values) stored in a database, with code rules kept for complex logic. The `IEditRule` interface already allows that: a "generic range rule" class could be instantiated once per database row.

## Rule priority and order

All rules read the application; none changes it or reads another rule's result. So **order cannot change the outcome**, and there is no priority system. The engine sorts rules by id only so that results always appear in the same order (E001…E007), which makes responses, logs and tests predictable.

If a future rule truly needed another's result (for example "skip income checks if the SSN is invalid"), I would add explicit dependencies (`DependsOn = ["E002"]`) and order by them, rather than relying on implicit order.

## Error handling: collect all

The engine **runs every enabled rule and reports every result**. For an applicant, getting all seven problems at once is far better than fixing one, resubmitting, and discovering the next. It also matches the sample: the invalid application reports all seven violations.

Other failure cases:

- **Unreadable request** (bad JSON, a date like `15/05/2003`, text in a number field): HTTP 400 with ProblemDetails naming the field. These can't be validated because we don't know what was meant.
- **Missing data** (field absent or null): *not* a 400. Every model field is nullable, the request is accepted, and the relevant rule reports the gap (for example, "Student date of birth is missing, so age cannot be checked"). An empty `{}` is validated and comes back `Invalid` with clear messages.
- **A bug in a rule** (it throws): the engine catches it, logs it, and reports that rule as a failed `Error` ("could not be completed because of a system problem"), while the other rules still run. Failing safe means a broken rule holds an application for review instead of silently passing it.
- **Duplicate rule ids**: the service refuses to start, so results and config can never be ambiguous.

## Rule conflicts

Conflicts are prevented by **giving each rule exactly one job** and making the boundaries explicit:

- **E002 (SSN format)** checks the *format* of the student SSN and of a spouse SSN *if one is given*. **E007 (marital status)** checks that a married student *provides* spouse details. A married student with no spouse SSN fails E007 only; one with a malformed spouse SSN fails E002 only.
- **E003 (parent income)** checks that parent income is *present* for dependents. **E004 (income)** checks that amounts are *not negative*. A dependent with parent income of -5 fails E004 only.

Because each rule reports its own message and fields, two rules failing on related fields still give two clear, non-contradictory messages.

Real contradictions in the *data* (for example "single" but spouse details filled in) are not covered by the seven rules; that would be a natural `Warning` rule to add.

## Severity levels

| Severity | Meaning | Effect on status |
|----------|---------|------------------|
| `Error` | Must be corrected before the application can be processed | Makes it `Invalid` |
| `Warning` | Looks wrong or unusual; needs a human look, but processing can continue | `ValidWithWarnings` if no errors |
| `Info` | A note for the record | None |

**All seven rules default to `Error`**, because each one describes data that is either missing or impossible (under-age, malformed SSN, negative income, more people in college than in the household, unknown state, missing required spouse or parent data). None of them is "probably fine".

Severity is set per rule in configuration, so policy can change without code: for example, during a transition period E005 could be downgraded to `Warning`. Warnings exist to support future rules such as "household size above 15 is unusual" or "student income above $500,000".

## Performance and throughput

- **Rules are pure functions**: no I/O, no shared mutable state. They are registered as singletons and shared safely across threads. Evaluating all seven rules takes microseconds, so a single instance handles many thousands of applications per second.
- **No per-request allocation of rules or config**: the engine sorts rules once at startup and reads the current settings once per request.
- **Batch processing, left out on purpose**: the assignment asks for a single-application endpoint, so I kept the API minimal. If callers needed to send many applications at once, a batch endpoint would reuse the same engine: one request, one settings snapshot and evaluation date for the whole batch, and parallel evaluation across CPU cores, since rules are stateless.
- **Horizontal scaling**: the service is stateless (the metrics counters are per instance and informational), so more instances behind a load balancer scale linearly.

At much larger scale (millions of applications, nightly re-validation after a rule change) I would move from request/response to a queue-based worker (for example Kafka or SQS feeding a pool of workers running the same `EditRuleEngine`) and write results to a database, keyed by application id and rule-set version.

## Extensibility

**Adding a rule** is one class plus tests:

```csharp
public sealed class SpouseConsistencyRule : IEditRule
{
    public string Id => "E008";
    public string Name => "Spouse Consistency";
    public Severity DefaultSeverity => Severity.Warning;
    public string HowToFix => "Remove spouse details or change marital status to married.";

    public RuleCheck Evaluate(FafsaApplication app, RuleContext context) =>
        !app.IsMarried && app.SpouseInfo is not null
            ? RuleCheck.Fail("Spouse details were given but the student is not married.", "spouseInfo")
            : RuleCheck.Pass();
}
```

Startup discovers every `IEditRule` in the Core assembly, so no registration code changes. The new rule shows up in `/api/v1/rules`, in results and in metrics automatically.

**Changing rules during the year** ("rules may be added or modified during the year"):

- **Severity or on/off**: edit configuration; it reloads without a restart.
- **A threshold**: minimum age is already configurable; other thresholds can follow the same pattern (add a property to `EditRulesOptions`).
- **Logic**: change the rule class, ship a new version, and bump `RuleSetVersion`. Every result includes `ruleSetVersion`, so it is always clear which rules an application was judged by. If old and new logic must both exist (for example, a change effective from a given date), the rule can branch on `context.EvaluationDate`, or the old and new versions can be separate rules with only one enabled.

**Not built, but the design allows it**: per-rule parameters in config for every rule, rules stored in a database, and an "explain" mode.

## Assumptions

- **Age** is whole years on the *evaluation date* (today, from an injected clock so tests are deterministic). A Feb 29 birthday is reached on Mar 1 in non-leap years. A date of birth in the future or missing fails E001. There is no upper age limit because the rule only asks for a minimum.
- **SSN**: 9 ASCII digits, either `123456789` or `123-45-6789`; surrounding spaces are ignored. I don't apply Social Security Administration issuance rules (such as no `000` area or `9xx`), because the assignment only asks for format. SSNs are never echoed in messages or logs.
- **Dependency and marital status** are compared case-insensitively and trimmed. Any value other than `dependent` / `married` (including missing) means the conditional rule does not apply. Rejecting unknown values would be a separate "allowed values" rule.
- **Parent income** of `0` is valid; only a missing value fails E003. A non-dependent student's parent income, if given, is still checked for negatives by E004.
- **Income** amounts are decimals (cents allowed). Missing amounts are not "negative".
- **Household**: both counts are required and must be at least 1, since the student counts in both.
- **State**: 50 states, DC, and the inhabited territories AS, GU, MP, PR, VI; case-insensitive. Military codes (AA, AE, AP) are not a state of legal residence.
- **Spouse information** means first name, last name and SSN.
- **Names** of the student are accepted but not validated, since no rule asks for them.
- **No persistence or authentication**: the service validates and returns; it stores nothing. In production it would sit behind the organization's API gateway and authentication, and use HTTPS.

## Logging and metrics

- Structured logs via `ILogger` message templates (JSON console output outside Development). Each validation logs status, failed rule ids, rule-set version and duration, and **no personal data**.
- `/metrics` returns simple in-memory counters (validations, by status, failures per rule), useful for spotting a rule that suddenly fails much more often after a change. In production I would publish these through OpenTelemetry/Prometheus instead.
- `/health` for load balancers and container orchestrators.

## Testing

- **Per-rule unit tests**, including boundaries (exactly 14 today vs one day short; leap-day birthdays; 9 vs 8 vs 10 digits; zero vs negative; equal vs one-over household counts; lower-case and padded input; missing sections).
- **Engine tests** with stub rules: collect-all, status roll-up for each severity, ordering, disabled rules, severity overrides, live config reload, a throwing rule, duplicate ids.
- **End-to-end tests** with the real rule set and the two sample applications, plus an empty application.
- **API integration tests** (in-memory server) for the endpoints, 400 cases and the samples sent as raw JSON.

## Time spent and tooling

See [README.md](README.md#time-spent). C# / ASP.NET Core was chosen because it is the stack I know best, so I could focus on the design rather than the tooling and extend it confidently in a live session; the same design (interface per rule, engine, DI discovery, config overrides) maps directly onto Spring Boot (`@Component` rules injected as `List<EditRule>`, `@ConfigurationProperties`) or Python.
