# Order Importer: a testing practice project

A small .NET console app that imports sales orders from a messy CSV file into PostgreSQL. The app is simple on purpose. The goal is to practise:

- **a)** unit tests
- **b)** integration tests with Docker, and mocks
- **c)** end-to-end tests with Docker
- **d)** running tests in GitHub Actions
- **e)** structuring code so that it is easy to test

I write all the code and tests myself.

---

## 1. What the app does

```
orders.csv → File check → Normalizer → Parser → Validators → Order (totals) → PostgreSQL
                 │                        │          │                            │
                 └────────────────────────┴──────────┴── every rejection ─────────┴──→ orders.error
```

### Sample input: `orders.csv`

```
OrderNo,OrderDate,Customer,Email,Phone,Sku,Qty,UnitPrice,Currency,Discount
ord-1001,2026-12-01,  Alice   Tan ,ALICE@Example.com,012-345 6789,kb-0042,2,"1,299.90",RM,10%
ORD-1001,01/12/2026,Alice Tan,alice@example.com,+60123456789,MS-0007,1,89.90,MYR,
ORD-1002,15 Dec 2026,Bob Lee,bob@example.com,,KB-0042,0,1299.90,MYR,
ORD-1003,2099-01-01,Carol Ng,carol@,,XX,1,-5,EUR,80%
```

Rows with the same order number form one order.

### Expected result

Console output:

```
Imported 1, rejected 2
```

- `ORD-1001` is saved with 2 lines and a total of **2,429.72** (2,339.82 + 89.90).
- `ORD-1002` and `ORD-1003` are rejected.

`orders.error`, written beside the input file:

```
Line 4 | ORD-1002 | Qty       | Must be between 1 and 1000 (was 0)
Line 5 | ORD-1003 | OrderDate | Cannot be in the future (was 2099-01-01)
Line 5 | ORD-1003 | Email     | Invalid email (was carol@)
Line 5 | ORD-1003 | Sku       | Must look like AB-1234 (was XX)
Line 5 | ORD-1003 | Qty       | Must be at least 10 when discount is above 20% (was 1)
Line 5 | ORD-1003 | UnitPrice | Must be above 0 (was -5)
Line 5 | ORD-1003 | Currency  | Must be MYR, SGD or USD (was EUR)
Line 5 | ORD-1003 | Discount  | Must be between 0 and 50 (was 80)
```

---

## 2. Rules

### File rules

These run first. If one fails, the whole file is rejected and nothing is imported.

| Check | Result when it fails |
|---|---|
| File extension is `.csv` (any case) | `Invalid` |
| File is not empty | `Empty` |
| Header has the expected column names in the expected order | `WrongHeader` |

Counting the header columns isn't enough: if `Customer` and `Email` swap places, there are still 10 columns but the data is mapped wrongly.

If the header is right but one row has the wrong number of columns, only that row's order is rejected. The parser checks this, because the comma in `"1,299.90"` doesn't separate columns.

### Row rules

| Field | Normalize / parse | Valid when |
|---|---|---|
| OrderNo | trim, uppercase | `ORD-` + 4 digits |
| OrderDate | accepts `yyyy-MM-dd`, `dd/MM/yyyy`, `d MMM yyyy` | not in the future, at most 365 days old |
| Customer | trim, collapse repeated spaces | not empty, doesn't start with `=`, `+`, `-` or `@`, has no `<` or `>` |
| Email | trim, lowercase | valid format, doesn't start with `=`, `+`, `-` or `@` |
| Phone | strip spaces and dashes, leading `0` → `+60` | optional; if present, `+` and 8-15 digits |
| Sku | trim, uppercase | 2 letters, `-`, 4 digits |
| Qty | whole number | 1-1000, and at least 10 when the discount is above 20% |
| UnitPrice | remove thousands commas | above 0, at most 2 decimals |
| Currency | trim, uppercase, `RM` → `MYR`, `S$` → `SGD` | `MYR`, `SGD` or `USD` |
| Discount | `10%` or `10` → 10, blank → 0 | 0-50 |

### Security

Scripts inside a CSV never run in this app, because it only reads them as text. These are the real risks:

| Risk | Example | Protection |
|---|---|---|
| SQL injection | `'); DROP TABLE orders;--` | SQL parameters, never SQL built by joining strings |
| Formulas that run when the data is opened in Excel | `=HYPERLINK(...)` | the Customer and Email rules above |
| HTML that runs if the data is shown on a web page | `<script>` | the Customer rule above |

Don't block words such as `DROP` or `script`. That would reject real names like "Drop Shipping Sdn Bhd". Names like `O'Brien` must be accepted too.

### Whole-order rules

- All rows have the same date, email and currency.
- No SKU appears twice.
- One bad row rejects the whole order.
- An order number that is already in the database is rejected.

### Totals

- Line total = quantity × unit price, less the discount.
- Round each line to 2 decimals, with midpoints away from zero.
- Order total = sum of the rounded line totals.

### How errors are reported

- Report every error found, not just the first.
- If any field in a row can't be parsed, report all of that row's parsing errors and skip its validator.
- Run the whole-order rules only when every row in the order is valid.
- A row with an invalid order number counts as its own rejected order.

### The `.error` file

- It logs rejected files, parsing errors, validation errors, duplicate orders and database failures.
- Each run replaces the old file. A clean run leaves no file.
- Errors are written as they happen, so a crash halfway doesn't lose them.

### Exit codes

- `0`: the import finished, even if some orders were rejected.
- `1`: the import couldn't finish, for example because the file was rejected or the database is down.

---

## 3. Structure

```
src/
  OrderImporter/                     File, Normalization, Parsing, Validation, Orders, Storage, Errors, Program.cs
tests/
  OrderImporter.UnitTests/           no Docker, no disk, runs in milliseconds
  OrderImporter.IntegrationTests/    real PostgreSQL and real files
  OrderImporter.EndToEndTests/       app container + PostgreSQL container
```

### Who does what

| Piece | Job | Tested by |
|---|---|---|
| `CsvFileChecker` | checks the file extension and header before any rows are read | unit |
| `OrderNormalizer` | tidies text; never rejects anything | unit |
| `OrderRowParser` | text → typed `OrderRow`, or parsing errors | unit |
| `OrderRowValidator` | row rules (FluentValidation) | unit |
| `OrderValidator` | whole-order rules (FluentValidation) | unit |
| `Order`, `OrderLine` | totals and rounding | unit |
| `Importer` | runs the steps, decides what is saved or logged | unit, with mocks |
| `PostgresOrderRepository` | saves orders | integration |
| `DatabaseSchema` | creates the tables | integration |
| `FileErrorLog` | writes the `.error` file | integration |
| `Program.cs` | wiring only, no logic | end to end |

### Interfaces that make it testable

```csharp
public interface IOrderRepository
{
    Task<bool> SaveAsync(Order order);   // false = order number already exists
}

public interface IErrorLog
{
    Task LogAsync(ImportError error);
}

public record ImportError(int LineNumber, string OrderNo, string Field, string Message);
public record ImportResult(int Imported, int Rejected);
```

`Importer` takes a `TextReader` rather than a file path, so unit tests can pass in a `StringReader`.

### Database tables

```sql
CREATE TABLE IF NOT EXISTS orders (
    id          INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    order_no    TEXT NOT NULL UNIQUE,
    order_date  DATE NOT NULL,
    customer    TEXT NOT NULL,
    email       TEXT NOT NULL,
    phone       TEXT,
    currency    TEXT NOT NULL,
    total       NUMERIC(14, 2) NOT NULL
);

CREATE TABLE IF NOT EXISTS order_lines (
    id          INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    order_id    INTEGER NOT NULL REFERENCES orders (id),
    sku         TEXT NOT NULL,
    quantity    INTEGER NOT NULL CHECK (quantity > 0),
    unit_price  NUMERIC(12, 2) NOT NULL,
    discount    NUMERIC(5, 2) NOT NULL,
    line_total  NUMERIC(14, 2) NOT NULL
);
```

Keep this SQL in `DatabaseSchema.EnsureCreatedAsync(connection)` only. `Program.cs` calls it at startup and the integration tests call it during setup. Never paste a second copy into the tests.

### Libraries

| Library | Used for | Why |
|---|---|---|
| CsvHelper | reading the CSV | quoted commas are tricky to parse |
| FluentValidation | validation rules | common in real projects, reports every error |
| Dapper + Npgsql | database access | handwritten SQL without the ADO.NET boilerplate |
| xUnit | test framework | already used in this repo |
| NSubstitute | mocks | easier to read than Moq |
| Microsoft.Extensions.TimeProvider.Testing | `FakeTimeProvider` | freezes "today" in tests |
| Testcontainers.PostgreSql | throwaway databases | starts and removes containers from test code |

---

## 4. Milestones

One branch and one PR per milestone. Run `dotnet build` and `dotnet test` before each push.

For each behaviour:

1. **Skeleton:** write just enough code to compile, with no logic.
2. **Red:** write one test and watch it fail.
3. **Green:** write the simplest logic that passes.
4. **Refactor:** tidy up while the tests stay green.

### Milestone 0: Setup

Branch: `feat/order-importer-setup`

- [ ] `git fetch`, then `git switch -c feat/order-importer-setup origin/main`
- [ ] Pin the SDK, because this machine defaults to .NET 11 and CI uses .NET 10:

  ```
  dotnet new globaljson --sdk-version 10.0.405 --roll-forward latestFeature
  ```

- [ ] Create the projects:

  ```
  dotnet new console -n OrderImporter -o src/OrderImporter
  dotnet new xunit -n OrderImporter.UnitTests -o tests/OrderImporter.UnitTests
  dotnet new xunit -n OrderImporter.IntegrationTests -o tests/OrderImporter.IntegrationTests
  dotnet new xunit -n OrderImporter.EndToEndTests -o tests/OrderImporter.EndToEndTests
  ```

- [ ] Add all four to `unit-test.slnx` with `dotnet sln add`.
- [ ] Reference `OrderImporter` from the unit and integration test projects. The end-to-end project doesn't need it, because it only runs the finished app from the outside.
- [ ] Add `*.error` to `.gitignore`.

**Done when:** `dotnet build` and `dotnet test` pass.

### Milestone 1: File check and normalization (unit tests)

Branch: `feat/file-check-and-normalization`

Plain C#, no libraries.

`CsvFileChecker`:

- [x] Extension: `.csv` and `.CSV` are accepted; `.xlsx` gives `Invalid`
- [x] The correct header is accepted
- [x] A missing column, an extra column and two swapped columns give `WrongHeader`
- [x] An empty or blank header gives `Empty`

`OrderNormalizer`:

- [ ] Order number and SKU: spaces, lowercase, already clean
- [ ] Customer: spaces at the ends, repeated spaces inside
- [ ] Email: spaces, uppercase
- [ ] Phone: dashes, spaces, leading `0`, already starts with `+60`, blank
- [ ] Currency: `RM`, `rm`, `S$`, `MYR`, unknown value left alone

**Done when:** every file rule and normalization rule has a test. Use `[Theory]` for similar cases.

### Milestone 2: Parsing and row validation (unit tests)

Branch: `feat/row-validation`

Parser:

- [ ] Each of the three date formats, plus an impossible date such as `31/02/2026`
- [ ] `01/12/2026` is 1 December, not 12 January
- [ ] Price with and without commas, and text that isn't a number
- [ ] Quantity `abc` and `1.5` give an error
- [ ] Discount `10%`, `10`, blank and `abc`
- [ ] A row with two unparseable fields reports both
- [ ] A row with too few or too many columns gives an error, but `"1,299.90"` counts as one column

`OrderRowValidator`:

- [ ] Write a `ValidRow()` helper, and change one field per test
- [ ] A fully valid row has no errors
- [ ] Quantity: 0, 1, 1000, 1001
- [ ] Discount: -1, 0, 50, 51
- [ ] Discount above 20%: 20% with quantity 1, 21% with quantity 9, 21% with quantity 10
- [ ] Date: today, tomorrow, 365 days ago, 366 days ago
- [ ] Price: 0, 0.01, 1.999
- [ ] Order number, SKU, phone, currency and email: valid and invalid examples
- [ ] Customer: `=HYPERLINK(...)` and `<script>` are rejected; `O'Brien` and `Drop Shipping Sdn Bhd` are accepted
- [ ] Email: `=a@example.com` is rejected
- [ ] A row with several bad fields reports all of them

**Watch out for:**

- Never use `DateTime.Now`. Inject `TimeProvider`, and use `FakeTimeProvider` in tests.
- Read the clock inside a `Must(...)` lambda, not once in the validator's constructor.
- FluentValidation's `EmailAddress()` accepts `a@b`. Decide whether that is good enough, and write a test for the decision.
- Parse with `CultureInfo.InvariantCulture`, so that results don't depend on the machine.

**Done when:** both sides of every limit are tested.

### Milestone 3: Order rules and totals (unit tests)

Branch: `feat/order-rules`

- [ ] Rows with the same order number become one order
- [ ] Different dates, emails or currencies within an order are rejected
- [ ] A repeated SKU is rejected
- [ ] Line total without a discount
- [ ] Line total with a discount: 2 × 1,299.90 less 10% = 2,339.82
- [ ] Rounding: 1 × 0.05 less 10% = 0.045, which rounds to 0.05 (.NET's default rounding gives 0.04)
- [ ] Order total adds up the lines

**Watch out for:** use `decimal` for money, never `double`.

**Done when:** the total for `ORD-1001` is 2,429.72.

### Milestone 4: Importer (unit tests with mocks)

Branch: `feat/importer`

Mock `IOrderRepository` and `IErrorLog` with NSubstitute. Use the real normalizer, parser and validators.

- [ ] A valid order is saved once and logs nothing
- [ ] A rejected order is logged and never saved
- [ ] One bad row rejects its whole order
- [ ] A bad order doesn't stop the good orders after it
- [ ] When `SaveAsync` returns `false`, the order is logged and counted as rejected
- [ ] When `SaveAsync` throws, the failure is logged and the import stops
- [ ] Logged errors have the right line number and field
- [ ] A file with only a header imports nothing
- [ ] The sample file, with the clock frozen at 25 December 2026, gives 1 imported and 2 rejected

**Done when:** all of this passes without a real file or database.

### Milestone 5: Database and error file (integration tests)

Branch: `feat/storage`

Start Docker Desktop first.

`DatabaseSchema` and `PostgresOrderRepository`, using Testcontainers:

- [ ] Calling `EnsureCreatedAsync` twice works
- [ ] A saved order can be read back with all its lines and exact amounts
- [ ] An order without a phone number can be saved
- [ ] SQL injection: a customer named `'); DROP TABLE orders;--` is saved as plain text and the table still exists
- [ ] Saving the same order number twice returns `false` and leaves one order
- [ ] If a line fails, the order isn't saved either. Force this by saving a line with quantity 0, which breaks the table's `CHECK` rule.

`FileErrorLog`, using a real temporary folder (no Docker needed):

- [ ] Errors are written in the expected format
- [ ] An old `.error` file is replaced
- [ ] A clean run leaves no `.error` file

**Watch out for:**

- Share one container across the tests, and empty the tables before each test:

  ```sql
  TRUNCATE order_lines, orders RESTART IDENTITY;
  ```

- Save the order and its lines in one transaction.
- Use `ON CONFLICT (order_no) DO NOTHING` instead of checking first and then inserting.
- If Dapper has trouble with `DateOnly`, convert to `DateTime` in the repository.

**Done when:** the tests pass repeatedly and in any order.

### Milestone 6: The whole app (end-to-end tests)

Branch: `feat/end-to-end`

- [ ] Write `Program.cs`: the file path is an argument, and the connection string is an environment variable
- [ ] Write a `Dockerfile`
- [ ] Start the app and PostgreSQL containers on one Docker network
- [ ] Mixed file: check the exit code, console output, database rows and `.error` contents
- [ ] Clean file: exit code 0 and no `.error` file
- [ ] Wrong header: exit code 1, nothing is saved and the reason is in the `.error` file
- [ ] Database unavailable: exit code 1 and the failure is in the `.error` file

**Watch out for:**

- Inside the app container, `localhost` is not the database. Use the database's network alias.
- The app uses the real clock here, so fixed dates will become more than 365 days old and start failing. Have the test write its CSV with recent dates.
- Keep these tests few. Detailed rules are already covered by the unit tests.

**Done when:** the tests pass using only the containers and the CSV file.

### Milestone 7: GitHub Actions

Branch: `ci/split-test-steps`

`ci.yml` already runs `dotnet test` on every push, and GitHub's Ubuntu runners include Docker, so earlier milestones are already tested in CI.

- [ ] Split the tests into separate steps, fastest first: unit, integration, end to end
- [ ] Break a unit test on purpose and confirm that the PR goes red and the later steps are skipped
- [ ] Fix it and confirm that the PR goes green

**Done when:** a failed run shows which type of test broke without opening the logs.

---

## 5. Things to remember

**Which type of test is it?**

| Type | Uses | Answers |
|---|---|---|
| Unit | only code in memory, with mocks where needed | Is my logic right? |
| Integration | one real thing: a database or a disk | Does my code work with the real thing? |
| End to end | the whole running app | Does it all work together? |

**Is this test worth writing?** Ask: "if it fails, whose bug is it?" If it's mine (wrong limit, missing rule, wrong condition), write it. If it's the library's, skip it.

**A validator is not a test.** The validator is part of the app and rejects bad *orders*. The unit test checks the validator and catches bad *code*, such as typing 100 instead of 1000.

**Mocks only pretend.** A mock that returns `false` for a duplicate shows that the importer handles `false`. Only the integration test proves that PostgreSQL really rejects the duplicate.

**Hard to test usually means badly structured.** If a test needs a lot of setup, the class is probably doing more than one job.
