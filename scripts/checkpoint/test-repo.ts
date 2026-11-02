/**
 * Real git repositories for the checkpoint script's tests: a `main` branch, a
 * `course` branch of fake Checkpoints, and a bare `origin` holding both: the
 * course repo. The
 * script only ever talks to git, so anything less than a real repo would test
 * the wrong thing.
 */

import { execFileSync } from "node:child_process";
import {
  mkdirSync,
  mkdtempSync,
  readFileSync,
  renameSync,
  rmSync,
  writeFileSync,
} from "node:fs";
import { tmpdir } from "node:os";
import path from "node:path";
import { onTestFinished } from "vitest";

export type CheckpointSpec = {
  slug: string;
  title: string;
  /** What the Lesson's solution rewrites `app.txt` to, if it touches it. */
  content?: string;
  /** Whether the solution also changes `package-lock.json`. */
  changesLockfile?: boolean;
  /** Whether the solution also changes a .NET package input (a `.csproj`). */
  changesPackages?: boolean;
};

export const DEFAULT_CHECKPOINTS: CheckpointSpec[] = [
  { slug: "01-create-coin", title: "Create a Coin" },
  { slug: "02-exchange-table", title: "List the Coins" },
  { slug: "03-buy-a-coin", title: "Buy a Coin" },
];

export type TestRepo = ReturnType<typeof createTestRepo>;

export function createTestRepo(
  checkpoints: CheckpointSpec[] = DEFAULT_CHECKPOINTS,
) {
  const root = mkdtempSync(path.join(tmpdir(), "checkpoint-"));
  onTestFinished(() => rmSync(root, { recursive: true, force: true }));

  const dir = path.join(root, "repo");
  mkdirSync(dir);
  const run = (...args: string[]) =>
    execFileSync("git", args, { cwd: dir, encoding: "utf8" }).trim();

  run("init", "--quiet", "-b", "main");
  // The real repo pins LF via .gitattributes; these throwaway repos have none,
  // so without this they'd inherit the machine's core.autocrlf (CRLF on Windows).
  run("config", "core.autocrlf", "false");
  run("config", "core.eol", "lf");
  run("config", "user.email", "student@example.com");
  run("config", "user.name", "Student");
  run("config", "commit.gpgsign", "false");

  const write = (file: string, contents: string) =>
    writeFileSync(path.join(dir, file), contents);
  const read = (file: string) => readFileSync(path.join(dir, file), "utf8");

  write(".gitignore", "bin/\nobj/\nnode_modules/\ndata.db\n");
  write("package-lock.json", '{ "lockfileVersion": 3 }\n');
  mkdirSync(path.join(dir, "src", "Api"), { recursive: true });
  write(path.join("src", "Api", "Api.csproj"), csproj());
  write("app.txt", "the scaffold\n");
  run("add", "-A");
  run("commit", "--quiet", "-m", "Scaffold the exchange");

  run("checkout", "--quiet", "-b", "course");
  for (const checkpoint of checkpoints) {
    // A file of its own per Lesson, so solutions can be cherry-picked on top
    // of each other. Rewriting `app.txt` is how a test asks for a conflict.
    write(`${checkpoint.slug}.txt`, `${checkpoint.title}\n`);
    if (checkpoint.content !== undefined) write("app.txt", checkpoint.content);
    if (checkpoint.changesLockfile === true) {
      write(
        "package-lock.json",
        `{ "lockfileVersion": 3, "at": "${checkpoint.slug}" }\n`,
      );
    }
    if (checkpoint.changesPackages === true) {
      write(path.join("src", "Api", "Api.csproj"), csproj(checkpoint.slug));
    }
    run("add", "-A");
    run("commit", "--quiet", "-m", `${checkpoint.slug}: ${checkpoint.title}`);
  }
  run("checkout", "--quiet", "main");

  const origin = path.join(root, "origin.git");
  execFileSync("git", ["init", "--quiet", "--bare", origin]);
  run("remote", "add", "origin", origin);
  run("push", "--quiet", "origin", "main", "course");

  return {
    dir,
    origin,
    git: run,
    write,
    read,
    /** The commit a slug's solution lives on. */
    sha: (slug: string) => run("rev-list", "-1", `--grep=^${slug}: `, "course"),
    /** Where the slug's Lesson starts. */
    parent: (slug: string) =>
      run(
        "rev-parse",
        `${run("rev-list", "-1", `--grep=^${slug}: `, "course")}^`,
      ),
    head: () => run("rev-parse", "HEAD"),
    branch: () => run("rev-parse", "--abbrev-ref", "HEAD"),
    status: () => run("status", "--porcelain"),
    /** Deletes the course branch here and on origin. */
    removeCourse: () => {
      run("branch", "--quiet", "-D", "course");
      run("push", "--quiet", "origin", "--delete", "course");
    },
    /** Moves the course repo away, so the next fetch fails. */
    breakOrigin: () => renameSync(origin, path.join(root, "gone.git")),
    /**
     * Forks the course repo the way `gh repo fork` does from a clone: the
     * fork, with both branches as they are now, becomes origin, and the course
     * repo is kept as upstream.
     */
    fork: () => {
      const fork = path.join(root, "fork.git");
      execFileSync("git", ["clone", "--quiet", "--bare", origin, fork]);
      run("remote", "rename", "origin", "upstream");
      run("remote", "add", "origin", fork);
      run("fetch", "--quiet", "origin");
      return fork;
    },
    /** Adds a Checkpoint to the end of course and pushes it to the course repo. */
    publish: (checkpoint: CheckpointSpec) => {
      run("checkout", "--quiet", "course");
      write(`${checkpoint.slug}.txt`, `${checkpoint.title}\n`);
      run("add", "-A");
      run("commit", "--quiet", "-m", `${checkpoint.slug}: ${checkpoint.title}`);
      run("checkout", "--quiet", "main");
      run("push", "--quiet", origin, "course");
    },
  };
}

/** A project file, with a package reference that a Lesson can add. */
function csproj(packageFrom?: string): string {
  const reference =
    packageFrom === undefined
      ? ""
      : `  <ItemGroup>\n    <PackageReference Include="From.${packageFrom}" />\n  </ItemGroup>\n`;
  return `<Project Sdk="Microsoft.NET.Sdk.Web">\n${reference}</Project>\n`;
}
