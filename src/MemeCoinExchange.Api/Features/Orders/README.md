# Orders

Buying and selling: the constant-product maths that fills an Order, every rejection a User can fix,
Quotes, and the Order history.

- **Owns:** the `orders` table (`Order` and `OrderSide`, mapped by `OrderConfiguration`). Each
  Order records the Reserve it left behind (`reserve_rand`, `reserve_coins`), so its Price is read
  off the row (`Order.RecordedPrice`) rather than replayed through the maths.
- **Endpoints** (`OrdersEndpoints`):
  - `GET /api/orders`: Your Orders, every Order the current User has placed, newest first (ties
    broken by the later Order), naming each Coin, on one page with no paging.
  - `GET /api/coins/{ticker}/quote?side=buy|sell&amount=`: the live Quote for the current User:
    the Rand and Coins the Order would give and get and the Price it would leave behind, or the
    rejection the Order would get.
  - `POST /api/coins/{ticker}/orders` `{ side, amount }`: place a Buy (amount in Rand) or a Sell
    (amount in Coins) as the current User. 200 with what it gave and got and the Price it recorded.
  - Both answer a ValidationProblem: 400 under `side` (`Choose Buy or Sell`) for a side that isn't
    `buy` or `sell`, 400 under `amount` for an amount that isn't a number or has too many decimal
    places, and 422 under `amount` for a broken rule (not above zero, more than the User holds, too
    small to get any Coins or Rand, a delisted Coin). An unknown ticker is a 404 "Coin not found",
    before the amount is judged.
- **Public façade:** `OrderService` (`QuoteOrderAsync`; `PlaceOrderAsync`, which takes the instant
  the Order is placed at); `ConstantProduct.FillOrder`, the pure maths both use; `Fill` (what an
  Order gives and gets, and the Reserve it records, with its `RecordedPrice`); `OrderSide`;
  `OrderHistoryService` (`ReadForCoinAsync`, a Coin's latest 20 Orders naming each User, which the
  Coin page shows as Recent Orders; `ReadForUserAsync`, all of a User's naming each Coin), returning
  an `OrderHistory` (its `OrderHistoryScope`, Coin or User) of `OrderHistoryEntry`s whose identity
  is `PlacedBy` or `PlacedIn`; and `OrderHistoryView` with its `OrderHistoryRowView`s, the
  display-ready history, public because the Coin page embeds it. Each row's
  Price is the one the Order recorded, never recomputed. `RecordedReserveService.ListAsync` (the
  Reserve each Order on some Coins recorded, oldest first, as `RecordedReserve`), which Coins folds
  into Price history.
- **Web app:** `web/app/features/orders`: the `quote` resource route the Order form's fetcher loads,
  the `OrderPanel` (Buy and Sell tabs over one `OrderForm` each) that the Coin page renders and
  posts to, `your-orders` (`/orders`), and the `OrderHistory` table both pages render.
- **Depends on:** `Coins` for the Coin and its Reserve (`CoinService.FindAsync`, re-read inside the
  Order's transaction), why a delisted Coin can't be traded, and each Coin's emoji and ticker in Your Orders; `Portfolio` for the two Holdings
  an Order moves; `Users` for the current User and to name who placed each Order.

`FillOrder` is pure: `PlaceOrderAsync` re-reads the Reserve and both Holdings inside its
transaction and hands them over, so an Order fills against the Reserve as it stands, never against
the Quote the User saw. That transaction also writes the Reserve back, the one write that crosses
into `Coins`.
