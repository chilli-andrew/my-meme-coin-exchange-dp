import * as React from "react"
import { Label } from "~/core/components/ui/label"

/** The attributes a field's control needs to be labelled and described. */
type FieldControl = {
  id: string
  "aria-invalid": boolean
  "aria-describedby": string | undefined
}

/**
 * A labelled control with its first error, or its hint when there is none. A
 * control described by something outside the field passes `invalid` and
 * `describedBy` instead of `error`.
 */
function FormField({
  id,
  label,
  hint,
  error,
  invalid,
  describedBy,
  children,
}: {
  id: string
  label: React.ReactNode
  hint?: string
  error?: string[]
  invalid?: boolean
  describedBy?: string
  children: (control: FieldControl) => React.ReactNode
}) {
  const errorId = `${id}-error`
  return (
    <div className="flex flex-col gap-1.5">
      <Label htmlFor={id}>{label}</Label>
      {children({
        id,
        "aria-invalid": invalid ?? error !== undefined,
        "aria-describedby":
          describedBy ?? (error === undefined ? undefined : errorId),
      })}
      {error !== undefined ? (
        <p id={errorId} className="text-sm text-destructive">
          {error[0]}
        </p>
      ) : (
        hint !== undefined && (
          <p className="text-sm text-muted-foreground">{hint}</p>
        )
      )}
    </div>
  )
}

export { FormField }
