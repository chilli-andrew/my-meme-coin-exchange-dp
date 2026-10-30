/**
 * `npm run checkpoint -- <command> [slug]`: move between Lessons.
 *
 * This only wires the real terminal, the real dotnet, npm and database to
 * `runCheckpoint`, which holds the behaviour.
 */

import path from "node:path";
import { runCheckpoint } from "./checkpoint/command";
import { createPrompter } from "./checkpoint/prompter";
import { createRunner } from "./checkpoint/runner";

const repoDir = path.resolve(import.meta.dirname, "..");

/** Where the Checkpoints live, so a fork still gets each new Lesson. */
const COURSE_REPO =
  "https://github.com/trenddreamer/meme-coin-exchange-dp-dotnet.git";

const { prompter, close } = createPrompter();

const exitCode = await runCheckpoint({
  repoDir,
  argv: process.argv.slice(2),
  prompter,
  isTTY: process.stdin.isTTY === true && process.stdout.isTTY === true,
  runner: createRunner(repoDir),
  courseRepo: COURSE_REPO,
});

close();
process.exit(exitCode);
