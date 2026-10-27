import * as React from "react"
import { cva, type VariantProps } from "class-variance-authority"
import { cn } from "cn"

/**
 * The chrome every table in this app shares: density, rules between rows, and
 * how a column of figures lines up. It knows nothing about Orders, Coins or
 * Holdings, which is what earns it a place in `core/` — a caller brings
 * the columns, this brings the way they look.
 */

const thVariants = cva("py-2 pr-4 font-medium", {
  variants: {
    /** A column of figures: right-aligned, so the digits line up. */
    numeric: { true: "text-right", false: "" },
  },
  defaultVariants: { numeric: false },
})

const tdVariants = cva("py-2 pr-4", {
  variants: {
    numeric: { true: "text-right tabular-nums", false: "" },
  },
  defaultVariants: { numeric: false },
})

function Table({ className, ...props }: React.ComponentProps<"table">) {
  return (
    <table
      data-slot="table"
      className={cn("w-full text-left text-sm", className)}
      {...props}
    />
  )
}

function THead({ className, ...props }: React.ComponentProps<"thead">) {
  return (
    <thead
      data-slot="table-header"
      className={cn("border-b text-muted-foreground", className)}
      {...props}
    />
  )
}

/** Rules the body's rows off from each other, the head's row excepted. */
function TBody({ className, ...props }: React.ComponentProps<"tbody">) {
  return (
    <tbody
      data-slot="table-body"
      className={cn("[&>tr]:border-b", className)}
      {...props}
    />
  )
}

function Tr({ className, ...props }: React.ComponentProps<"tr">) {
  return <tr data-slot="table-row" className={className} {...props} />
}

function Th({
  className,
  numeric = false,
  ...props
}: React.ComponentProps<"th"> & VariantProps<typeof thVariants>) {
  return (
    <th
      data-slot="table-head"
      scope="col"
      className={cn(thVariants({ numeric }), className)}
      {...props}
    />
  )
}

function Td({
  className,
  numeric = false,
  ...props
}: React.ComponentProps<"td"> & VariantProps<typeof tdVariants>) {
  return (
    <td
      data-slot="table-cell"
      className={cn(tdVariants({ numeric }), className)}
      {...props}
    />
  )
}

export { Table, THead, TBody, Tr, Th, Td }
