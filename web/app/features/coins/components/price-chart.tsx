import { Link } from "react-router";
import {
  CartesianGrid,
  Line,
  LineChart,
  ReferenceLine,
  XAxis,
  YAxis,
  type TooltipContentProps,
} from "recharts";
import type { Schemas } from "~/core/api/client";
import {
  ChartContainer,
  ChartTooltip,
  type ChartConfig,
} from "~/core/components/ui/chart";

type Chart = Schemas["PriceChartView"];
type ChartPoint = Schemas["PricePointView"];
type AxisTick = Schemas["AxisTickView"];

const chartConfig = {
  rand: { label: "Price", color: "var(--chart-1)" },
} satisfies ChartConfig;

/**
 * The Coin's Price over the chosen Range, as a step line: the Price holds
 * flat until the next Order moves it. A delisted Coin's line ends where it
 * was delisted, marked with a dashed rule. The API sends every position and
 * every label, so this only draws.
 */
export function PriceChart({ chart }: { chart: Chart }) {
  const timeTicks = labels(chart.timeTicks);
  const priceTicks = labels(chart.priceTicks);

  return (
    <section className="mt-8">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-lg font-semibold">Price history</h2>
        <nav className="flex gap-1" aria-label="Range">
          {chart.ranges.map((option) => (
            <Link
              key={option.range}
              to={`?range=${option.range}`}
              aria-current={option.range === chart.range ? "page" : undefined}
              className={
                option.range === chart.range
                  ? "rounded-md bg-secondary px-2.5 py-1 text-sm font-medium"
                  : "rounded-md px-2.5 py-1 text-sm text-muted-foreground hover:text-foreground"
              }
            >
              {option.label}
            </Link>
          ))}
        </nav>
      </div>
      {!chart.hasOrders && (
        <p className="mt-2 text-sm text-muted-foreground">
          No Orders yet, so the Price is still where it started.
        </p>
      )}
      <ChartContainer config={chartConfig} className="mt-2 h-64 w-full">
        <LineChart
          data={chart.points}
          margin={{ left: 12, right: 12, top: 12 }}
        >
          <CartesianGrid vertical={false} />
          <XAxis
            dataKey="at"
            type="number"
            scale="time"
            domain={["dataMin", "dataMax"]}
            ticks={timeTicks.values}
            tickLine={false}
            axisLine={false}
            tickMargin={8}
            minTickGap={24}
            tickFormatter={timeTicks.label}
          />
          <YAxis
            dataKey="rand"
            type="number"
            domain={priceTicks.domain}
            ticks={priceTicks.values}
            tickLine={false}
            axisLine={false}
            tickMargin={8}
            width={80}
            tickFormatter={priceTicks.label}
          />
          {chart.delistedAt !== null && (
            <ReferenceLine
              x={chart.delistedAt}
              stroke="var(--destructive)"
              strokeDasharray="4 4"
              label={{
                value: "Delisted",
                position: "insideTopRight",
                fill: "var(--destructive)",
                fontSize: 12,
              }}
            />
          )}
          <ChartTooltip content={<PriceTooltip />} />
          <Line
            dataKey="rand"
            // Steps after each Order, because a Price holds until the next.
            type="stepAfter"
            stroke="var(--color-rand)"
            strokeWidth={2}
            dot={{ r: 2 }}
            activeDot={{ r: 4 }}
            isAnimationActive={false}
          />
        </LineChart>
      </ChartContainer>
    </section>
  );
}

/**
 * An axis's ticks as Recharts takes them: where they sit, the span they
 * cover, and a formatter that looks each one's label up rather than making it.
 */
function labels(ticks: AxisTick[]) {
  const byValue = new Map(ticks.map((tick) => [tick.value, tick.label]));
  const values = ticks.map((tick) => tick.value);
  return {
    values,
    domain:
      values.length > 0
        ? ([values[0], values[values.length - 1]] as [number, number])
        : (["auto", "auto"] as [string, string]),
    label: (value: number) => byValue.get(value) ?? "",
  };
}

/** The time and the Price of the step under the pointer. */
function PriceTooltip({
  active,
  payload,
}: Partial<TooltipContentProps<number, string>>) {
  const point = payload?.[0]?.payload as ChartPoint | undefined;
  if (active !== true || point === undefined) return null;
  return (
    <div className="rounded-lg border bg-background px-2.5 py-1.5 text-xs shadow-xl">
      <p className="text-muted-foreground">{point.time}</p>
      <p className="font-medium tabular-nums">{point.price}</p>
    </div>
  );
}
