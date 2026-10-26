# Coins

The meme coins Users create, and the Reserve each one trades against.

- **Owns:** the `coins` table (`Coin`, mapped by `CoinConfiguration`) and the `reserves` table
  (`Reserve`, mapped by `ReserveConfiguration`).
- **Endpoints:** none yet.
- **Public façade:** `Coin` and `Reserve`, whose constructors are `internal`. Placing an Order will
  write the Reserve back, inside the Order's transaction.
- **Depends on:** `Core` only.
