import { describe, expect, test } from "vitest";
import { repoIdentity } from "./checkpoints";

describe("repoIdentity", () => {
  test("every way of cloning from GitHub names the same repo", () => {
    const https = repoIdentity("https://github.com/trenddreamer/course.git");
    expect(repoIdentity("https://github.com/trenddreamer/course")).toBe(https);
    expect(repoIdentity("https://github.com/trenddreamer/course/")).toBe(https);
    expect(
      repoIdentity("https://student@github.com/trenddreamer/course.git"),
    ).toBe(https);
    expect(repoIdentity("git@github.com:trenddreamer/course.git")).toBe(https);
    expect(repoIdentity("ssh://git@github.com/trenddreamer/course.git")).toBe(
      https,
    );
    expect(repoIdentity("https://github.com/TrendDreamer/Course.git")).toBe(
      https,
    );
  });

  test("a fork is a different repo", () => {
    expect(repoIdentity("git@github.com:student/course.git")).not.toBe(
      repoIdentity("https://github.com/trenddreamer/course.git"),
    );
  });
});
