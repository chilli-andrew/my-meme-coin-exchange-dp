# Architecture Steering

The API is split into features named for domain concepts (`Coins`, `Orders`, `Portfolio`, `Users`,
`Admin`), not URLs, plus a domain-ignorant `Core`. All of it is one project,
`src/MemeCoinExchange.Api`, so the boundaries live in the code (`public` or `internal`) and in the
architecture tests, not in project references. Use the domain words exactly, in code and prose: a
Reserve, not a pool; a Holding, not a balance.

## Where code lives

| File                                    | Holds                                                                                                           | Never                                                  |
| --------------------------------------- | --------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------ |
| `Features/X/XEndpoints.cs`              | The feature's route group under `/api`: bind and validate the request, get the current User, call one service, map the result to `TypedResults` | The `DbContext`, queries, business rules               |
| `Features/X/*Service.cs`                | Queries, transactions, rules that need data. Takes the `ExchangeDbContext`                                      | `TypedResults`, status codes, ProblemDetails           |
| `Features/X/<Concept>.cs`               | Pure domain logic (such as `FillOrder`), unit-testable with no framework                                        | Reading anything: the database, HTTP, the clock        |
| `Features/X/*View.cs`, `*Views.cs`      | The request and response records: display-ready view models, money already formatted, `internal` unless another feature's response embeds one | Rules, money units                                     |
| `Features/X/*Configuration.cs`          | The EF mapping of each table the feature owns, with explicit snake_case table and column names                  | Another feature's tables                               |
| `public` types in `Features/X`          | The feature's public façade: the services and types other features and the seed may use                          | Endpoints and mappings: those are `internal`           |
| `Core/`                                 | Money, time, database plumbing, results, anything every feature uses alike                                     | Queries, business rules, references to `Features/`     |
| `web/`                                  | The React SPA: routes whose `clientLoader` or `clientAction` calls one endpoint, and the UI                     | Business rules, money arithmetic, hand-written API types |

- A type lives with the feature that owns its concept, however many features use it.
- `Seed/` holds the seed's story and the `db-reset` verb, and replays the story through the
  features' façades. `Migrations/` holds the one EF migration.
- `Core` is only for what every feature uses identically and no feature owns.
- No `Utils`, `Helpers`, `Common` or `Extensions` types or namespaces. Name the concept instead: a
  static class of extension methods is named for what it adds, as `UsersEndpoints` maps the Users
  endpoints.
- Each feature's `README.md` says what it owns, its endpoints, its public façade, and what it
  depends on and why. Keep it current in the same commit as the code.

## Rules

- **Across features:** use only another feature's `public` types, and keep everything else
  `internal`. Record the edge under "Depends on" in the README. The seed goes through the same
  façades.
- **Thin endpoints:** a handler is at most about 20 lines. It binds and validates the request, gets
  the current User from `UserService.GetCurrentAsync`, calls one service, and maps what comes back
  to `TypedResults`. It never touches the `DbContext`.
- **Tables:** a feature writes only its own tables. Others may read them. A write may cross only
  inside a transaction that already re-reads the owner's data. There is exactly one such write:
  placing an Order writes the Coin's Reserve back, inside the Order's transaction.
- **Money is exact:** amounts are `Core.Money`'s unit types, never `decimal`, `double` or a bare
  integer: `Rand` (cents), `CoinAmount` (millionths of a Coin), `Price` (10^-18 Rand) and `Percent`
  (hundredths of a percent). The Coin unit is `CoinAmount`, not `Coins`, because `Coins` would
  clash with the `Features.Coins` namespace. An integer becomes a unit only through that unit's own
  factory (such as `Rand.FromCents`), so mixing units fails to compile. Endpoints format amounts into
  display strings with each unit's own `ToString`, so no unit reaches the web app. A chart is no
  exception: the API sends each point's position as a plain number for plotting only, and every axis
  tick with its label already made, so the web app never formats or rounds a Price itself.
- **Expected failures are results:** services return a `Core.Results` `Result<T>` (the value, or a
  `Rejection` with `FieldErrors`, or `Missing`) for anything a User can cause, and throw only for
  bugs. Endpoints map a failure to ProblemDetails with `failure.ToProblem()`:
  - malformed input (missing, not a number, too many decimal places) is a 400 `ValidationProblem`;
  - a rule the User broke (not enough Rand, a Delisted Coin) is a 422 `ValidationProblem`;
  - a missing Coin or User is a 404 ProblemDetails, "Coin not found" or "User not found".

  Field errors are keyed by the request's camelCase JSON field, so the web app shows each one under
  its field. A request with both kinds of error is a 400, and lists every message. Anything thrown becomes a 500 ProblemDetails.
- **Transactions:** every multi-step write is one EF transaction, opened inside one service.
  Re-read what the write depends on inside it: placing an Order re-reads the Reserve and both
  Holdings, then passes them to the pure `FillOrder`.
- **Time:** a service never reads the clock. It takes the instant it acts at (such as a Coin's
  `createdAt`), so the seed can replay the story at the times it happened. An endpoint passes
  `TimeProvider.GetUtcNow()` from the injected `TimeProvider`, which the tests stop at a fixed time.
- **Routing:** each feature maps its endpoints in one `Map<Feature>Endpoints` method and names each
  one with `WithName`. The web app declares each feature's routes in its `routes.ts` with explicit
  ids, builds links with `href()`, and imports from `react-router`, never `react-router-dom`.
- **One contract:** the build writes the OpenAPI document to `web/openapi/exchange.json`, and the
  web typecheck generates its API types from it, so a DTO change the web app doesn't follow fails
  `npm run verify`.
- **No authentication:** a User is picked by the user switcher cookie. `RequireAdmin` is the only
  permission check.

The architecture tests (`tests/MemeCoinExchange.Api.Tests/Boundaries`) and the web app's ESLint
config enforce the boundary rules, and each failure says what to do instead.

## Writing code here

- Write for a human reader: short methods, domain names, and comments that say _why_, not what.
- Move code and change behaviour in separate commits.
- Test pure logic directly, and endpoints over HTTP through `TestExchange`, each test on a fresh
  database. The seed's tests are the one exception: they share one database, seeded once for
  them all by the `SeededExchange` collection fixture, and only read it. Assert with xUnit's built-in `Assert`.
- Before merging, run `npm run verify` and `npm run build` (CI skips the web app's production
  build), and wait for green CI.
