# Portfolio

What each User holds: their Rand and their Coins.

- **Owns:** the `holdings` table (`Holding`, mapped by `HoldingConfiguration`). `HoldingService` is
  the only code that reads or writes it. One INTEGER column holds cents for Rand and millionths for a
  Coin, but `Holding` keeps it private and hands it out only as `Rand` or `CoinAmount`.
- **Endpoints:** none yet.
- **Public façade:** `HoldingService`: `GetRandAsync`, `GetCoinsAsync` (no Holding reads as none),
  `ChangeRandAsync`, `ChangeCoinsAsync` (add a change, which may be negative; no floor),
  `SetRandAsync`, `SetCoinsAsync` (replace the amount exactly, for the Admin's Holding editor). Each saves at
  once, so it joins a caller's transaction on the same scoped `ExchangeDbContext`.
- **Depends on:** `Coins` and `Users`, whose tables `holdings` refers to.
