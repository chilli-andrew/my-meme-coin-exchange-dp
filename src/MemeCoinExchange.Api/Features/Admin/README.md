# Admin

Moderation: the Admin page, for delisting and relisting Coins and editing Holdings, guarded by
`RequireAdmin`, the app's only permission check.

- **Owns:** no table. It reads the `coins` table to list every Coin, delisted ones too. Its writes go
  through `Coins` (`CoinService.DelistAsync` / `RelistAsync`) and `Portfolio`
  (`HoldingService.SetRandAsync` / `SetCoinsAsync`). Neither a Delist nor a Holding edit is
  recorded anywhere: there is no audit log.
- **Endpoints** (`AdminEndpoints`, under `/api/admin`). `RequireAdmin` is an endpoint filter on the
  whole route group, so every endpoint here answers a non-Admin with a 403 "Only an Admin can do
  that", and `RequireAdminTests` sends a non-Admin to every endpoint mapped under `/api/admin`:
  - `GET /api/admin?user=&holding=`: every Coin, oldest first, with its status (`Listed`, or
    `Delisted 14 Mar 2026, 11:00`), and the Holding editor on that User's Holding of that Coin
    (`holding` is a ticker, or `rand`). A User or Coin the pickers don't name falls back to the
    Admin's own Rand.
  - `POST /api/admin/coins/{ticker}/delist`: delist the Coin now (delisting it again restamps
    when), and answer its row as the table shows it. An unknown ticker is a 404.
  - `POST /api/admin/coins/{ticker}/relist`: relist the Coin, and answer its row. An unknown ticker
    is a 404.
  - `PUT /api/admin/holdings` `{ user, holding, amount }`: replace that Holding with the amount
    typed, Rand to the cent or a Coin to a millionth. An unknown User or Coin is a 404; an amount
    that isn't a number or has too many decimal places is a 400; a negative one ("Enter zero or more")
    or one too large to hold ("Enter a smaller amount") is a 422.
- **Public façade:** none. No other feature uses `Admin`.
- **Web app:** `web/app/features/admin`: the `admin` route (`/admin`), whose `clientAction` calls
  the endpoint its form's `intent` names, with the `ModerationTable` and `HoldingEditor`.
- **Depends on:** `Coins` for the `Coin` type it lists and to delist and relist Coins; `Portfolio` to read and set Holdings;
  `Users` for the current User, `RequireAdmin`'s check and the User picker.
