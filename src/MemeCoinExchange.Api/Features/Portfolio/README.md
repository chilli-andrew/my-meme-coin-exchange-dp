# Portfolio

A User's Holdings, in Rand and in Coins, and their value at current Prices.

- **Owns:** the `holdings` table (`Holding`, mapped by `HoldingConfiguration`). `HoldingService` is
  the only code that reads or writes it. One INTEGER column holds cents for Rand and millionths for a
  Coin, but `Holding` keeps it private and hands it out only as `Rand` or `CoinAmount`.
- **Endpoints:** `GET /api/portfolio` → the current User's Rand, each Coin Holding above zero
  (amount, value at the current Price rounded down to the cent, share of the total), largest value
  first and ties by ticker, and the total value (`PortfolioService`, `ValuedPortfolio`). Delisted Coins
  are still held, valued at the Price their Reserve was left at.
- **Public façade:** `HoldingService`: `GetRandAsync`, `GetCoinsAsync` (no Holding reads as none),
  `ChangeRandAsync`, `ChangeCoinsAsync` (add a change, which may be negative; no floor),
  `SetRandAsync`, `SetCoinsAsync` (replace the amount exactly, for the Admin's Holding editor). Each saves at
  once, so it joins a caller's transaction on the same scoped `ExchangeDbContext`.
  `HoldingService.ListCoinsHeldAsync` (a User's Coin Holdings above zero) is `internal`, because the
  `Holding` it returns is: only `PortfolioService` uses it.
- **Web app:** `web/app/features/portfolio`: the `portfolio` route (`/portfolio`), whose
  `clientLoader` calls `GET /api/portfolio`.
- **Depends on:** `Coins` (reads `coins` and `reserves`) to value each Holding at its Price; `Users`
  for the current User, and whose table `holdings` refers to.
