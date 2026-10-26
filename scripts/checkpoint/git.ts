/**
 * Every git call the checkpoint script makes. Arguments go through `execFile`
 * as an array, so no shell re-parses branch names or paths and the script
 * behaves the same on Windows as on macOS and Linux.
 */

import { execFile } from "node:child_process";
import { promisify } from "node:util";
import { CheckpointError } from "./errors";

const execFileAsync = promisify(execFile);

export type GitResult = {
  ok: boolean;
  stdout: string;
  stderr: string;
};

/** Runs git in `repoDir` and reports how it went, without throwing. */
export async function gitResult(
  repoDir: string,
  args: string[],
): Promise<GitResult> {
  try {
    const { stdout, stderr } = await execFileAsync("git", args, {
      cwd: repoDir,
    });
    return { ok: true, stdout: stdout.trim(), stderr: stderr.trim() };
  } catch (error) {
    const failure = error as { stdout?: string; stderr?: string };
    return {
      ok: false,
      stdout: (failure.stdout ?? "").trim(),
      stderr: (failure.stderr ?? String(error)).trim(),
    };
  }
}

/** Runs git and returns its trimmed stdout, failing loudly. */
export async function git(repoDir: string, args: string[]): Promise<string> {
  const result = await gitResult(repoDir, args);
  if (!result.ok) {
    throw new CheckpointError(
      `git ${args.join(" ")} failed:\n${result.stderr}`,
    );
  }
  return result.stdout;
}

/** The commit HEAD points at. */
export async function headSha(repoDir: string): Promise<string> {
  return git(repoDir, ["rev-parse", "HEAD"]);
}

/** The checked-out branch, or `HEAD` when the repo is detached. */
export async function currentBranch(repoDir: string): Promise<string> {
  return git(repoDir, ["rev-parse", "--abbrev-ref", "HEAD"]);
}

/**
 * Whether there is uncommitted work. Untracked files count; files git ignores,
 * such as `data.db` and `node_modules`, don't.
 */
export async function hasUncommittedWork(repoDir: string): Promise<boolean> {
  const status = await git(repoDir, ["status", "--porcelain"]);
  return status !== "";
}

/** The first of `refs` that this repo can resolve. */
export async function resolveRef(
  repoDir: string,
  refs: string[],
): Promise<string | undefined> {
  for (const ref of refs) {
    const result = await gitResult(repoDir, ["rev-parse", "--verify", ref]);
    if (result.ok) return ref;
  }
  return undefined;
}
