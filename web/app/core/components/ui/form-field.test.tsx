import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, test } from "vitest";
import { FormField } from "./form-field";

function render(field: React.ReactElement) {
  return renderToStaticMarkup(field);
}

describe("FormField", () => {
  test("labels its control and shows the hint while there is no error", () => {
    const html = render(
      <FormField id="name" label="Name" hint="Be brief">
        {(control) => <input {...control} />}
      </FormField>,
    );
    expect(html).toContain('<label data-slot="label"');
    expect(html).toContain('for="name"');
    expect(html).toContain('id="name"');
    expect(html).toContain('aria-invalid="false"');
    expect(html).not.toContain("aria-describedby");
    expect(html).toContain("Be brief");
  });

  test("shows the first error in place of the hint and points the control at it", () => {
    const html = render(
      <FormField
        id="name"
        label="Name"
        hint="Be brief"
        error={["Too long", "Other"]}
      >
        {(control) => <input {...control} />}
      </FormField>,
    );
    expect(html).toContain('aria-invalid="true"');
    expect(html).toContain('aria-describedby="name-error"');
    expect(html).toContain(
      '<p id="name-error" class="text-sm text-destructive">Too long</p>',
    );
    expect(html).not.toContain("Other");
    expect(html).not.toContain("Be brief");
  });

  test("lets the caller describe the control from elsewhere", () => {
    const html = render(
      <FormField id="amount" label="Amount" invalid describedBy="quote">
        {(control) => <input {...control} />}
      </FormField>,
    );
    expect(html).toContain('aria-invalid="true"');
    expect(html).toContain('aria-describedby="quote"');
    expect(html).not.toContain("<p");
  });
});
