# Orders

Buying and selling: the constant-product maths that fills an Order, every rejection a User can fix,
and Quotes.

- **Owns:** the `orders` table (`Order` and `OrderSide`, mapped by `OrderConfiguration`). Each
  Order records the Reserve it left behind (`reserve_rand`, `reserve_coins`), so its Price is read
  off the row (`Order.RecordedPrice`) rather than replayed through the maths.
- **Endpoints** (`OrdersEndpoints`, under `/api/coins/{ticker}`):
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
  `RecordedReserveService.ListAsync` (the Reserve each Order on some Coins recorded, oldest first,
  as `RecordedReserve`), which Coins folds into Price history.
- **Web app:** `web/app/features/orders`: the `quote` resource route the Order form's fetcher loads,
  and the `OrderPanel` (Buy and Sell tabs over one `OrderForm` each) that the Coin page renders and
  posts to.
- **Depends on:** `Coins` for the Coin, its Reserve (as `ReserveAmounts`) and why a delisted Coin
  can't be traded; `Portfolio` for the two Holdings an Order moves; `Users` for the current User.

`FillOrder` is pure: `PlaceOrderAsync` re-reads the Reserve and both Holdings inside its
transaction and hands them over, so an Order fills against the Reserve as it stands, never against
the Quote the User saw. That transaction also writes the Reserve back, the one write that crosses
into `Coins`.
