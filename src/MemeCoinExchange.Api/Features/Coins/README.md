# Coins

The meme coins Users create, and the Reserve each one trades against, whose ratio sets the Coin's Price.
An Admin can delist a Coin: it leaves the Exchange and can't be Bought or Sold, but its page, Orders,
Price history and Holdings stay, and its Price chart stops where it was delisted until it is relisted.

- **Owns:** the `coins` table (`Coin`, mapped by `CoinConfiguration`) and the `reserves` table
  (`Reserve`, mapped by `ReserveConfiguration`).
- **Endpoints** (`CoinsEndpoints`, under `/api/coins`):
  - `GET /api/coins?sort=emoji|name|ticker|price|change|creator&dir=asc|desc`: the Exchange, every
    listed Coin (delisted Coins are left off) with its emoji, name, ticker, Price, 24h change and
    Creator, in that ordering (`CoinOrdering`: name ascending for an unknown column, ascending for
    an unknown direction, ties by ticker), with the columns and the ordering it used. The 24h change
    runs from the Coin's Price history over 24h (`PriceSeriesService`) to its Price now. There is no
    search or filter.
  - `GET /api/coins/new`: what the Create Coin form shows, the current User's Rand.
  - `GET /api/coins/new/starting-price?totalSupply=&startingLiquidity=`: the starting Price the form
    previews while the User types, or null until both amounts give one (and for an amount too
    large to hold).
  - `POST /api/coins` `{ name, ticker, emoji, totalSupply, startingLiquidity }`: create a Coin as the
    current User. 201 with its ticker, or a ValidationProblem with every broken rule under its field:
    400 when a field is blank or not a number, otherwise 422.
  - `GET /api/coins/{ticker}?range=24h|7d|30d|all`: the Coin page (emoji, name, ticker, Creator,
    Price, and the current User's Rand and Holding of the Coin for the Order form; its Recent Orders,
    the latest 20 from `Orders`; once delisted, when it was delisted and why it can't be Bought or Sold), and its Price chart
    over the Range (7d for anything else): the Range picker, each step's position, time and Price,
    both axes' ticks with their labels, and where the Delisted marker goes. An unknown ticker is a
    404 "Coin not found".
- **Public façade:** `Coin` (with `IsDelisted` and `DelistedError`) and `Reserve`, whose
  constructors are `internal`; `ReserveAmounts` (a Reserve's Rand and Coins at one moment, and
  their Price); `CoinService` (`CreateAsync`, which runs every Create Coin rule and creates the Coin,
  its Reserve and the Creator's Holdings in one transaction; `GetDetailAsync`, for a viewer; `FindAsync`, a Coin with its
  Creator's handle and its Reserve as a `CoinWithReserve`, the one query every read of a Coin builds
  on, which Orders and the seed use too; `DelistAsync`, which takes the instant it delists at, and
  `RelistAsync`, which the Admin endpoints and the seed call);
  `NewCoin` (a Coin as typed, which the seed and tests create Coins from too); `CoinDetail`;
  `StartingReserve` (80% of the supply, the starting Price); `ChartRange` (24h, 7d, 30d, all, and
  parsing `?range=`); `PriceSeriesService` (`GetAsync` for one Coin, `GetByCoinAsync` for many in two
  queries), the one home of Price history, giving a `PriceSeries` of `PricePoint` steps. The chart's
  axes (`PriceChartAxes`) are `internal`. Placing an Order writes the Reserve
  back, inside the Order's transaction in `Orders`.
- **Web app:** `web/app/features/coins`: `coin-list` (`/`, the Exchange, whose column headings link
  to the next ordering), `create-coin` (`/coins/new`), the `starting-price` resource
  route its fetcher loads, and `coin` (`/coins/:ticker`), which renders the `PriceChart`
  (`components/price-chart.tsx`, Recharts) and the Orders feature's `OrderPanel` and
  `OrderHistory`, and posts its Orders.
- **Depends on:** `Orders` for a Coin's Recent Orders (`OrderHistoryService`, `OrderHistoryView`)
  and for the Reserves Orders recorded (`RecordedReserveService`), which are what a Price history
  is made of; `Portfolio` for the Creator's Rand and Holdings, and the current User's Rand and Holding on the
  Create Coin form and the Coin page; `Users` for the current User and
  each Coin's Creator.
