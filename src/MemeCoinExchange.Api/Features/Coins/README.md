# Coins

The meme coins Users create, and the Reserve each one trades against, whose ratio sets the Coin's Price.

- **Owns:** the `coins` table (`Coin`, mapped by `CoinConfiguration`) and the `reserves` table
  (`Reserve`, mapped by `ReserveConfiguration`).
- **Endpoints** (`CoinsEndpoints`, under `/api/coins`):
  - `GET /api/coins/new`: what the Create Coin form shows, the current User's Rand.
  - `GET /api/coins/new/starting-price?totalSupply=&startingLiquidity=`: the starting Price the form
    previews while the User types, or null until both amounts give one.
  - `POST /api/coins` `{ name, ticker, emoji, totalSupply, startingLiquidity }`: create a Coin as the
    current User. 201 with its ticker, or a ValidationProblem with every broken rule under its field:
    400 when a field is blank or not a number, otherwise 422.
  - `GET /api/coins/{ticker}`: the Coin page (emoji, name, ticker, Creator, Price, and the current
    User's Rand and Holding of the Coin for the Order form; its Recent Orders, the latest 20 from
    `Orders`; once delisted, why it can't be Bought or Sold). An unknown ticker is a 404 "Coin not found".
- **Public façade:** `Coin` (with `IsDelisted` and `DelistedError`) and `Reserve`, whose
  constructors are `internal`; `ReserveAmounts` (a Reserve's Rand and Coins at one moment, and
  their Price); `CoinService` (`CreateAsync`, which runs every Create Coin rule and creates the Coin,
  its Reserve and the Creator's Holdings in one transaction; `GetDetailAsync`, for a viewer);
  `NewCoin` (a Coin as typed, which the seed and tests create Coins from too); `CoinDetail`;
  `StartingReserve` (80% of the supply, the starting Price). Placing an Order writes the Reserve
  back, inside the Order's transaction in `Orders`.
- **Web app:** `web/app/features/coins`: `create-coin` (`/coins/new`), the `starting-price` resource
  route its fetcher loads, and `coin` (`/coins/:ticker`), which renders the Orders feature's
  `OrderPanel` and `OrderHistory` and posts its Orders.
- **Depends on:** `Orders` for a Coin's Recent Orders (`OrderHistoryService`, `OrderHistoryView`);
  `Portfolio` for the Creator's Rand and Holdings; `Users` for the current User and
  each Coin's Creator.
