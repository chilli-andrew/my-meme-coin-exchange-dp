/**
 * The real side effects behind a move: `dotnet restore`, `npm install`, and a
 * database rebuilt from the schema you've just landed on. The tests replace
 * this wholesale.
 *
 * It knows the API project and its database file itself rather than asking the
 * C# app, so it works on any commit, whatever state the app is in.
 */

import { spawn } from "node:child_process";
import { rmSync } from "node:fs";
import path from "node:path";
import type { CheckpointRunner } from "./command";
import { CheckpointError } from "./errors";

/** The API project, which owns `db-reset` and the database. */
const API_PROJECT = path.join("src", "MemeCoinExchange.Api");

/** Where `db-reset` keeps SQLite: beside the API project. */
const DATABASE_FILE = "data.db";

/** The verb that deletes, migrates and seeds the database. */
const RESET_VERB = "db-reset";

export function createRunner(repoDir: string): CheckpointRunner {
  return {
    async restore() {
      await run(repoDir, "dotnet", ["restore"]);
      await run(repoDir, "dotnet", ["tool", "restore"]);
    },
    async install() {
      await run(repoDir, "npm", ["install"]);
    },
    async rebuildDatabase() {
      deleteDatabaseFiles(repoDir);
      await run(repoDir, "dotnet", [
        "run",
        "--project",
        API_PROJECT,
        "--no-launch-profile",
        "--",
        RESET_VERB,
      ]);
    },
  };
}

/**
 * Deletes the database ahead of the reset, which is where Windows tells us
 * the dev server still has it open.
 */
function deleteDatabaseFiles(repoDir: string): void {
  for (const suffix of ["", "-wal", "-shm"]) {
    try {
      rmSync(path.join(repoDir, API_PROJECT, `${DATABASE_FILE}${suffix}`), {
        force: true,
      });
    } catch (error) {
      const code = (error as NodeJS.ErrnoException).code;
      if (code !== "EBUSY" && code !== "EPERM") throw error;
      throw new CheckpointError(
        `Something still has ${DATABASE_FILE} open. Stop the dev server and re-run.`,
      );
    }
  }
}

/**
 * Runs a command with the terminal attached. `dotnet` is a real executable
 * everywhere, but npm lives in a `.cmd` shim on Windows, which only runs
 * through a shell. The arguments are ours, never a student's input, so
 * nothing is re-parsed that shouldn't be.
 */
function run(
  repoDir: string,
  command: "dotnet" | "npm",
  args: string[],
): Promise<void> {
  const viaShell = command === "npm" && process.platform === "win32";
  return new Promise((resolve, reject) => {
    const child = spawn(viaShell ? "npm.cmd" : command, args, {
      cwd: repoDir,
      stdio: "inherit",
      shell: viaShell,
    });
    child.on("error", reject);
    child.on("close", (code) => {
      if (code === 0) resolve();
      else
        reject(new CheckpointError(`\`${command} ${args.join(" ")}\` failed.`));
    });
  });
}
