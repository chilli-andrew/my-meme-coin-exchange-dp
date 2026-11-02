import { existsSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { describe, expect, onTestFinished, test, vi } from "vitest";
import {
  createTestRepo,
  type CheckpointSpec,
  type TestRepo,
} from "./test-repo";
import {
  runCheckpoint,
  type Choice,
  type CheckpointRunner,
  type Prompter,
} from "./command";

/** Answers queued up for the questions a command asks, in order. */
type Script = {
  confirm?: boolean[];
  ask?: (string | undefined)[];
  choose?: (string | undefined)[];
};

function createPrompter(script: Script) {
  const confirms = [...(script.confirm ?? [])];
  const asks = [...(script.ask ?? [])];
  const chooses = [...(script.choose ?? [])];
  const questions: string[] = [];
  const lastChoices: { offered: Choice[] } = { offered: [] };

  function next<T>(queue: T[], question: string): T {
    if (queue.length === 0) {
      throw new Error(`Nothing scripted for: ${question}`);
    }
    const [answer] = queue.splice(0, 1);
    return answer;
  }

  const prompter: Prompter = {
    confirm: (question) => {
      questions.push(question);
      return Promise.resolve(next(confirms, question));
    },
    ask: (question) => {
      questions.push(question);
      return Promise.resolve(next(asks, question));
    },
    choose: (question, choices) => {
      questions.push(question);
      lastChoices.offered = choices;
      return Promise.resolve(next(chooses, question));
    },
  };
  return { prompter, questions, lastChoices };
}

/**
 * Stands in for `dotnet restore`, `npm install` and the database rebuild,
 * remembering each and where HEAD was at the time: `demo` cares about the
 * order.
 */
function createRunner(headAt: () => string) {
  const calls: string[] = [];
  const headsAt: string[] = [];
  const record = (call: string) => {
    calls.push(call);
    headsAt.push(headAt());
    return Promise.resolve();
  };
  const runner: CheckpointRunner = {
    restore: () => record("restore"),
    install: () => record("install"),
    rebuildDatabase: () => record("rebuild"),
  };
  return { runner, calls, headsAt };
}

type RunOptions = {
  script?: Script;
  isTTY?: boolean;
};

async function runIn(
  repo: TestRepo,
  argv: string[],
  { script = {}, isTTY = true }: RunOptions = {},
) {
  const lines: string[] = [];
  for (const method of ["log", "warn", "error"] as const) {
    vi.spyOn(console, method).mockImplementation((...args: unknown[]) => {
      lines.push(args.map(String).join(" "));
    });
  }
  onTestFinished(() => {
    vi.restoreAllMocks();
  });

  const { prompter, questions, lastChoices } = createPrompter(script);
  const { runner, calls, headsAt } = createRunner(() => repo.head());
  const code = await runCheckpoint({
    repoDir: repo.dir,
    argv,
    prompter,
    isTTY,
    runner,
    courseRepo: repo.origin,
  });
  return {
    code,
    output: lines.join("\n"),
    questions,
    calls,
    headsAt,
    lastChoices,
  };
}

/** An ignored file, like the database a student has been playing with. */
function writeDatabase(repo: TestRepo) {
  writeFileSync(path.join(repo.dir, "data.db"), "pretend data");
}

const CONFLICTING: CheckpointSpec[] = [
  { slug: "01-create-coin", title: "Create a Coin", content: "one\n" },
  { slug: "02-exchange-table", title: "List the Coins", content: "two\n" },
];

describe("list", () => {
  test("shows every Checkpoint with its title", async () => {
    const repo = createTestRepo();

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toMatch(/01-create-coin\s+Create a Coin/);
    expect(output).toMatch(/02-exchange-table\s+List the Coins/);
    expect(output).toMatch(/03-buy-a-coin\s+Buy a Coin/);
  });

  test("marks the start of a Lesson", async () => {
    const repo = createTestRepo();

    const { output } = await runIn(repo, ["list"]);

    expect(output).toContain("You're at the start of 01-create-coin.");
  });

  test("marks a solution, and the Lesson it starts", async () => {
    const repo = createTestRepo();
    repo.git("reset", "--hard", "--quiet", repo.sha("01-create-coin"));

    const { output } = await runIn(repo, ["list"]);

    expect(output).toContain(
      "You're at the solution of 01-create-coin, which is the start of 02-exchange-table.",
    );
  });

  test("marks the last solution", async () => {
    const repo = createTestRepo();
    repo.git("reset", "--hard", "--quiet", repo.sha("03-buy-a-coin"));

    const { output } = await runIn(repo, ["list"]);

    expect(output).toContain("You're at the solution of 03-buy-a-coin.");
  });
});

describe("reset", () => {
  test("moves the current branch to the Lesson's start", async () => {
    const repo = createTestRepo();
    repo.git("reset", "--hard", "--quiet", repo.sha("03-buy-a-coin"));

    const { code } = await runIn(repo, ["reset", "02-exchange-table"]);

    expect(code).toBe(0);
    expect(repo.head()).toBe(repo.parent("02-exchange-table"));
    expect(repo.branch()).toBe("main");
  });

  test("moves to the solution with --solution", async () => {
    const repo = createTestRepo();

    const { code } = await runIn(repo, [
      "reset",
      "02-exchange-table",
      "--solution",
    ]);

    expect(code).toBe(0);
    expect(repo.head()).toBe(repo.sha("02-exchange-table"));
  });

  test("picks a Checkpoint when the slug is left out", async () => {
    const repo = createTestRepo();

    const { code, lastChoices } = await runIn(repo, ["reset"], {
      script: { choose: ["03-buy-a-coin"] },
    });

    expect(code).toBe(0);
    expect(lastChoices.offered.map(({ value }) => value)).toEqual([
      "01-create-coin",
      "02-exchange-table",
      "03-buy-a-coin",
    ]);
    expect(repo.head()).toBe(repo.parent("03-buy-a-coin"));
  });

  test("saying No leaves uncommitted work untouched", async () => {
    const repo = createTestRepo();
    const before = repo.head();
    repo.write("app.txt", "my own work\n");
    repo.write("notes.txt", "untracked notes\n");

    const { code, questions, calls } = await runIn(
      repo,
      ["reset", "03-buy-a-coin"],
      { script: { confirm: [false] } },
    );

    expect(code).toBe(0);
    expect(questions).toHaveLength(1);
    expect(repo.head()).toBe(before);
    expect(repo.read("app.txt")).toBe("my own work\n");
    expect(repo.read("notes.txt")).toBe("untracked notes\n");
    expect(calls).toEqual([]);
  });

  test("saying Yes discards tracked and untracked work, but not ignored files", async () => {
    const repo = createTestRepo();
    repo.write("app.txt", "my own work\n");
    repo.write("notes.txt", "untracked notes\n");
    writeDatabase(repo);

    const { code, questions } = await runIn(repo, ["reset", "03-buy-a-coin"], {
      script: { confirm: [true] },
    });

    expect(code).toBe(0);
    expect(questions).toHaveLength(1);
    expect(repo.read("app.txt")).toBe("the scaffold\n");
    expect(existsSync(path.join(repo.dir, "notes.txt"))).toBe(false);
    expect(repo.read("data.db")).toBe("pretend data");
  });

  test("doesn't ask when there's nothing to discard", async () => {
    const repo = createTestRepo();

    const { questions } = await runIn(repo, ["reset", "03-buy-a-coin"]);

    expect(questions).toEqual([]);
  });
});

describe("branch", () => {
  test("creates and checks out the named branch at the Lesson's start", async () => {
    const repo = createTestRepo();

    const { code } = await runIn(repo, [
      "branch",
      "03-buy-a-coin",
      "my-attempt",
    ]);

    expect(code).toBe(0);
    expect(repo.branch()).toBe("my-attempt");
    expect(repo.head()).toBe(repo.parent("03-buy-a-coin"));
  });

  test("asks for a name when one isn't given", async () => {
    const repo = createTestRepo();

    const { code, questions } = await runIn(
      repo,
      ["branch", "01-create-coin"],
      {
        script: { ask: ["from-the-prompt"] },
      },
    );

    expect(code).toBe(0);
    expect(questions).toHaveLength(1);
    expect(repo.branch()).toBe("from-the-prompt");
  });

  test("confirms and discards like reset", async () => {
    const repo = createTestRepo();
    repo.write("app.txt", "my own work\n");

    const { code } = await runIn(
      repo,
      ["branch", "02-exchange-table", "my-attempt", "--solution"],
      { script: { confirm: [true] } },
    );

    expect(code).toBe(0);
    expect(repo.branch()).toBe("my-attempt");
    expect(repo.head()).toBe(repo.sha("02-exchange-table"));
    expect(repo.status()).toBe("");
  });
});

describe("cherry-pick", () => {
  test("applies a Lesson's solution on top of HEAD", async () => {
    const repo = createTestRepo();

    const { code, calls } = await runIn(repo, ["cherry-pick", "03-buy-a-coin"]);

    expect(code).toBe(0);
    expect(repo.git("log", "-1", "--format=%s")).toBe(
      "03-buy-a-coin: Buy a Coin",
    );
    expect(repo.read("03-buy-a-coin.txt")).toBe("Buy a Coin\n");
    expect(calls).toEqual(["rebuild"]);
  });

  test("refuses with uncommitted work", async () => {
    const repo = createTestRepo();
    repo.write("app.txt", "my own work\n");

    const { code, output, calls } = await runIn(repo, [
      "cherry-pick",
      "03-buy-a-coin",
    ]);

    expect(code).toBe(1);
    expect(output).toContain("uncommitted changes");
    expect(repo.read("app.txt")).toBe("my own work\n");
    expect(calls).toEqual([]);
  });

  test("hides solutions already in this branch's history", async () => {
    const repo = createTestRepo();
    await runIn(repo, ["cherry-pick", "01-create-coin"]);

    const { lastChoices } = await runIn(repo, ["cherry-pick"], {
      script: { choose: ["02-exchange-table"] },
    });

    expect(lastChoices.offered.map(({ value }) => value)).toEqual([
      "02-exchange-table",
      "03-buy-a-coin",
    ]);
  });

  test("your own commits don't hide a Checkpoint from the picker", async () => {
    const repo = createTestRepo();
    repo.write("notes.txt", "mine\n");
    repo.git("add", "-A");
    // A subject that isn't shaped like a Checkpoint's.
    repo.git("commit", "--quiet", "-m", "My own work");

    const { code, lastChoices } = await runIn(repo, ["cherry-pick"], {
      script: { choose: [undefined] },
    });

    expect(code).toBe(0);
    expect(lastChoices.offered).toHaveLength(3);
  });

  test("refuses to apply a solution twice", async () => {
    const repo = createTestRepo();
    await runIn(repo, ["cherry-pick", "01-create-coin"]);

    const { code, calls } = await runIn(repo, [
      "cherry-pick",
      "01-create-coin",
    ]);

    expect(code).toBe(1);
    expect(calls).toEqual([]);
  });

  test("leaves a conflict in progress, exits 1 and skips the rebuild", async () => {
    const repo = createTestRepo(CONFLICTING);
    repo.write("app.txt", "mine\n");
    repo.git("commit", "--quiet", "-am", "My own work");

    const { code, output, calls } = await runIn(repo, [
      "cherry-pick",
      "02-exchange-table",
    ]);

    expect(code).toBe(1);
    expect(output).toContain("app.txt");
    expect(output).toContain("git cherry-pick --continue");
    expect(calls).toEqual([]);
    expect(existsSync(path.join(repo.dir, ".git", "CHERRY_PICK_HEAD"))).toBe(
      true,
    );
  });
});

describe("demo", () => {
  test("leaves the solution as unstaged changes on top of the start", async () => {
    const repo = createTestRepo(CONFLICTING);

    const { code, questions } = await runIn(repo, [
      "demo",
      "02-exchange-table",
    ]);

    expect(code).toBe(0);
    expect(questions).toEqual([]);
    expect(repo.head()).toBe(repo.parent("02-exchange-table"));
    expect(repo.read("app.txt")).toBe("two\n");
    // The solution's own file lands as an untracked one; app.txt as a change.
    expect(repo.status()).toContain("M app.txt");
    expect(repo.read("02-exchange-table.txt")).toBe("List the Coins\n");
  });

  test("rebuilds the database from the Lesson's starting schema", async () => {
    const repo = createTestRepo(CONFLICTING);

    const { calls, headsAt } = await runIn(repo, ["demo", "02-exchange-table"]);

    expect(calls).toEqual(["rebuild"]);
    // The rebuild happens before the solution is revealed, so its migration
    // is still there for the presenter to run live.
    expect(headsAt).toEqual([repo.parent("02-exchange-table")]);
  });
});

describe("restore, install and the database rebuild", () => {
  test("installs only when package-lock.json changed", async () => {
    const repo = createTestRepo([
      { slug: "01-create-coin", title: "Create a Coin" },
      {
        slug: "02-exchange-table",
        title: "List the Coins",
        changesLockfile: true,
      },
    ]);

    const untouched = await runIn(repo, [
      "reset",
      "01-create-coin",
      "--solution",
    ]);
    expect(untouched.calls).toEqual(["rebuild"]);

    const changed = await runIn(repo, [
      "reset",
      "02-exchange-table",
      "--solution",
    ]);
    expect(changed.calls).toEqual(["install", "rebuild"]);
  });

  test("restores only when a .NET package input changed", async () => {
    const repo = createTestRepo([
      { slug: "01-create-coin", title: "Create a Coin" },
      {
        slug: "02-exchange-table",
        title: "List the Coins",
        changesPackages: true,
      },
    ]);

    const untouched = await runIn(repo, [
      "reset",
      "01-create-coin",
      "--solution",
    ]);
    expect(untouched.calls).toEqual(["rebuild"]);

    const changed = await runIn(repo, [
      "reset",
      "02-exchange-table",
      "--solution",
    ]);
    expect(changed.calls).toEqual(["restore", "rebuild"]);

    // Moving back undoes the package change, so that needs a restore too.
    const back = await runIn(repo, ["reset", "01-create-coin"]);
    expect(back.calls).toEqual(["restore", "rebuild"]);
  });

  test("restores, then installs, when both changed", async () => {
    const repo = createTestRepo([
      {
        slug: "01-create-coin",
        title: "Create a Coin",
        changesLockfile: true,
        changesPackages: true,
      },
    ]);

    const { calls } = await runIn(repo, ["cherry-pick", "01-create-coin"]);

    expect(calls).toEqual(["restore", "install", "rebuild"]);
  });

  test("demo restores for the Lesson's start, not its solution", async () => {
    const repo = createTestRepo([
      { slug: "01-create-coin", title: "Create a Coin" },
      {
        slug: "02-exchange-table",
        title: "List the Coins",
        changesPackages: true,
      },
    ]);

    const { calls } = await runIn(repo, ["demo", "02-exchange-table"]);

    expect(calls).toEqual(["rebuild"]);
  });

  test("rebuilds after every successful move", async () => {
    const repo = createTestRepo();

    for (const argv of [
      ["reset", "01-create-coin"],
      ["branch", "02-exchange-table", "my-attempt"],
      ["demo", "03-buy-a-coin"],
    ]) {
      const { calls } = await runIn(repo, argv);
      expect(calls).toEqual(["rebuild"]);
    }
  });
});

describe("stopping without moving", () => {
  test("cancelling the picker changes nothing", async () => {
    const repo = createTestRepo();
    const before = repo.head();

    const { code, calls } = await runIn(repo, ["reset"], {
      script: { choose: [undefined] },
    });

    expect(code).toBe(0);
    expect(repo.head()).toBe(before);
    expect(calls).toEqual([]);
  });

  test("giving no branch name changes nothing", async () => {
    const repo = createTestRepo();
    const before = repo.head();

    const { code, calls } = await runIn(repo, ["branch", "03-buy-a-coin"], {
      script: { ask: [undefined] },
    });

    expect(code).toBe(0);
    expect(repo.branch()).toBe("main");
    expect(repo.head()).toBe(before);
    expect(calls).toEqual([]);
  });
});

describe("guards", () => {
  test("without a terminal it stops before doing anything", async () => {
    const repo = createTestRepo();
    const before = repo.head();

    const { code, output, calls } = await runIn(
      repo,
      ["reset", "03-buy-a-coin"],
      { isTTY: false },
    );

    expect(code).toBe(1);
    expect(output).toContain("needs a terminal");
    expect(repo.head()).toBe(before);
    expect(calls).toEqual([]);
  });

  test("refuses to run on the course branch", async () => {
    const repo = createTestRepo();
    repo.git("checkout", "--quiet", "course");

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(1);
    expect(output).toContain("course");
  });

  test("a duplicate slug is an error", async () => {
    const repo = createTestRepo([
      { slug: "01-create-coin", title: "Create a Coin" },
      { slug: "01-create-coin", title: "Create a Coin again" },
    ]);

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(1);
    expect(output).toContain('share the slug "01-create-coin"');
  });

  test("an unknown slug suggests the closest one", async () => {
    const repo = createTestRepo();

    const { code, output } = await runIn(repo, ["reset", "01-create-con"]);

    expect(code).toBe(1);
    expect(output).toContain('Did you mean "01-create-coin"?');
  });

  test("an unknown command explains the usage", async () => {
    const repo = createTestRepo();

    const { code, output } = await runIn(repo, ["rebase"]);

    expect(code).toBe(1);
    expect(output).toContain("Usage: npm run checkpoint");
  });
});

describe("the course branch", () => {
  test("a failed fetch warns and uses the local copy", async () => {
    const repo = createTestRepo();
    repo.breakOrigin();

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toContain("Couldn't fetch course");
    expect(output).toMatch(/01-create-coin\s+Create a Coin/);
  });

  test("a missing course branch means no Checkpoints yet", async () => {
    const repo = createTestRepo();
    repo.removeCourse();

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toContain("There are no Checkpoints yet");
    expect(output).not.toContain("Couldn't fetch");
  });

  test("ignores commits on course that aren't Checkpoints", async () => {
    const repo = createTestRepo();
    repo.git("checkout", "--quiet", "course");
    repo.git("commit", "--quiet", "--allow-empty", "-m", "Tidy up the Lessons");
    repo.git("checkout", "--quiet", "main");
    repo.git("push", "--quiet", "--force", "origin", "course");

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).not.toContain("Tidy up the Lessons");
    expect(output).toMatch(/03-buy-a-coin\s+Buy a Coin/);
  });

  test("reads the course from the course repo's main, not a main you've moved", async () => {
    const repo = createTestRepo();
    repo.git("reset", "--hard", "--quiet", repo.sha("02-exchange-table"));

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toMatch(/01-create-coin\s+Create a Coin/);
    expect(output).toMatch(/03-buy-a-coin\s+Buy a Coin/);
  });

  test("a fork still gets Lessons published after it was made", async () => {
    const repo = createTestRepo();
    repo.fork();
    repo.publish({ slug: "04-sell-a-coin", title: "Sell a Coin" });

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toMatch(/04-sell-a-coin\s+Sell a Coin/);
  });

  test("a fork without the course repo as a remote fetches it by URL", async () => {
    const repo = createTestRepo();
    repo.fork();
    repo.git("remote", "remove", "upstream");
    repo.publish({ slug: "04-sell-a-coin", title: "Sell a Coin" });

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toMatch(/04-sell-a-coin\s+Sell a Coin/);
  });

  test("pushing a moved main to your fork doesn't hide Lessons", async () => {
    const repo = createTestRepo();
    repo.fork();
    repo.git("reset", "--hard", "--quiet", repo.sha("02-exchange-table"));
    repo.git("push", "--quiet", "--force", "origin", "main");

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toMatch(/01-create-coin\s+Create a Coin/);
    expect(output).toMatch(/02-exchange-table\s+List the Coins/);
  });

  test("an empty course branch means no Checkpoints yet", async () => {
    const repo = createTestRepo([]);

    const { code, output } = await runIn(repo, ["list"]);

    expect(code).toBe(0);
    expect(output).toContain("There are no Checkpoints yet");
  });
});

describe("line endings", () => {
  test("a machine that checks out CRLF still gets LF in the test repos", async () => {
    // Git for Windows sets core.autocrlf=true by default. It converts on
    // checkout on any OS, so this catches the Windows failure on Linux CI.
    const home = mkdtempSync(path.join(tmpdir(), "gitconfig-"));
    onTestFinished(() => rmSync(home, { recursive: true, force: true }));
    const config = path.join(home, ".gitconfig");
    writeFileSync(config, "[core]\n\tautocrlf = true\n");
    vi.stubEnv("GIT_CONFIG_GLOBAL", config);
    onTestFinished(() => {
      vi.unstubAllEnvs();
    });
    const repo = createTestRepo();

    const { code } = await runIn(repo, [
      "reset",
      "03-buy-a-coin",
      "--solution",
    ]);

    expect(code).toBe(0);
    expect(repo.read("app.txt")).toBe("the scaffold\n");
    expect(repo.read("03-buy-a-coin.txt")).toBe("Buy a Coin\n");
  });
});
