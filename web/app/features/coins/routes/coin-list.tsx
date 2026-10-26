const TAGLINE = "Buy and Sell pretend meme Coins for pretend Rand.";

export function meta() {
  return [{ title: "Exchange · Meme Coin Exchange" }];
}

export default function CoinList() {
  return (
    <main className="mx-auto max-w-5xl px-4 py-8">
      <p className="text-lg">{TAGLINE}</p>
    </main>
  );
}
