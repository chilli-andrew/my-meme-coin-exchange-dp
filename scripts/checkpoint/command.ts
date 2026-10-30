/**
 * `npm run checkpoint`: moving between Lessons.
 *
 * Everything the script does lives in `runCheckpoint`, which is handed a repo
 * directory, a prompter, whether there's a terminal to prompt on, and a runner
 * for the slow side effects (restoring .NET packages, installing npm packages
 * and rebuilding the database). `scripts/checkpoint.ts` wires up the real ones; the tests wire up
 * a scripted prompter and a recording runner against a real temporary repo.
 */

import {
  COURSE_BRANCH,
  describeHead,
  describeTarget,
  fetchCourseRefs,
  findCheckpoint,
  readCheckpoints,
  slugOf,
  targetOf,
  type Checkpoint,
} from "./checkpoints";
import { CheckpointError } from "./errors";
import {
  currentBranch,
  git,
  gitResult,
  hasUncommittedWork,
  headSha,
} from "./git";

export type Choice = {
  value: string;
  label: string;
};

/** How the script asks a human something. Cancelling answers `undefined`. */
export type Prompter = {
  /** A yes/no question that means No unless the answer is clearly Yes. */
  confirm(question: string): Promise<boolean>;
  ask(question: string): Promise<string | undefined>;
  choose(question: string, choices: Choice[]): Promise<string | undefined>;
};

/** The slow side effects that follow a move. */
export type CheckpointRunner = {
  /** `dotnet restore`, for the projects and their packages. */
  restore(): Promise<void>;
  /** `npm install`. */
  install(): Promise<void>;
  /** Delete `data.db`, then migrate and seed it again. */
  rebuildDatabase(): Promise<void>;
};

/**
 * The files that decide what `dotnet restore` fetches: the projects, the
 * central package versions, the SDK and the local tools.
 */
const DOTNET_PACKAGE_INPUTS = [
  ":(glob)**/*.csproj",
  ":(glob)**/*.slnx",
  ":(glob)**/Directory.Packages.props",
  ":(glob)**/Directory.Build.props",
  ":(glob)**/packages.lock.json",
  ":(glob)**/[Nn]u[Gg]et.[Cc]onfig",
  "global.json",
  "dotnet-tools.json",
];

/** The one lockfile for the root and the web app, an npm workspace. */
const NPM_LOCKFILE = "package-lock.json";

export type CheckpointOptions = {
  repoDir: string;
  /** The arguments after `npm run checkpoint --`. */
  argv: string[];
  prompter: Prompter;
  /** Whether a human is watching. Without one the script won't run at all. */
  isTTY: boolean;
  runner: CheckpointRunner;
  /**
   * The course's own repo, as a URL (a path, in the tests). Checkpoints are
   * always read from here, whatever origin points at.
   */
  courseRepo: string;
};

const USAGE = `Usage: npm run checkpoint -- <command> [slug]

  list                            every Checkpoint, and where you are
  reset <slug> [--solution]       move this branch to a Lesson's start
  branch <slug> [name] [--solution]   start a new branch at a Lesson
  cherry-pick <slug>              apply a Lesson's solution on top of HEAD
  demo <slug>                     the solution as unstaged changes

Leave out the slug to pick from a list.`;

const COMMANDS = ["list", "reset", "branch", "cherry-pick", "demo"] as const;

type Command = (typeof COMMANDS)[number];

type Arguments = {
  command: Command;
  slug?: string;
  /** The branch name for `branch`. */
  name?: string;
  solution: boolean;
};

/** Runs one checkpoint command and answers with the exit code. */
export async function runCheckpoint(
  options: CheckpointOptions,
): Promise<number> {
  try {
    return await run(options);
  } catch (error) {
    if (error instanceof CheckpointError) {
      console.error(error.message);
      return 1;
    }
    throw error;
  }
}

async function run({
  repoDir,
  argv,
  prompter,
  isTTY,
  runner,
  courseRepo,
}: CheckpointOptions): Promise<number> {
  // The script asks questions that discard work, so it only runs where someone
  // can answer them. This comes before anything else, including reading the
  // arguments: there's deliberately no flag to skip the asking.
  if (!isTTY) {
    console.error(
      "`npm run checkpoint` asks questions, so it needs a terminal. Run it yourself rather than through a tool or a script.",
    );
    return 1;
  }

  const args = parseArguments(argv);
  const branch = await currentBranch(repoDir);
  if (branch === COURSE_BRANCH) {
    throw new CheckpointError(
      `You're on ${COURSE_BRANCH}, which holds the Checkpoints themselves. Switch to main (or your own branch) and try again.`,
    );
  }

  const courseRefs = await fetchCourseRefs(repoDir, courseRepo);
  const checkpoints =
    courseRefs === undefined ? [] : await readCheckpoints(repoDir, courseRefs);
  if (checkpoints.length === 0) {
    console.log(
      `There are no Checkpoints yet: ${COURSE_BRANCH} is missing or holds no Lessons.`,
    );
    return 0;
  }

  switch (args.command) {
    case "list":
      return listCheckpoints(repoDir, checkpoints);
    case "reset":
      return resetToCheckpoint(repoDir, checkpoints, args, prompter, runner);
    case "branch":
      return branchAtCheckpoint(repoDir, checkpoints, args, prompter, runner);
    case "cherry-pick":
      return cherryPickCheckpoint(repoDir, checkpoints, args, prompter, runner);
    case "demo":
      return demoCheckpoint(repoDir, checkpoints, args, prompter, runner);
  }
}

function parseArguments(argv: string[]): Arguments {
  let solution = false;
  const positional: string[] = [];
  for (const argument of argv) {
    if (argument === "--solution") {
      solution = true;
    } else if (argument === "--help" || argument === "-h") {
      throw new CheckpointError(USAGE);
    } else if (argument.startsWith("-")) {
      throw new CheckpointError(`Unknown option "${argument}".\n\n${USAGE}`);
    } else {
      positional.push(argument);
    }
  }

  const [command, slug, name] = positional;
  if (!COMMANDS.includes(command as Command)) {
    throw new CheckpointError(
      command === undefined
        ? USAGE
        : `Unknown command "${command}".\n\n${USAGE}`,
    );
  }
  return { command: command as Command, slug, name, solution };
}

/** Every Checkpoint in order, then where HEAD is sitting. */
async function listCheckpoints(
  repoDir: string,
  checkpoints: Checkpoint[],
): Promise<number> {
  const width = Math.max(...checkpoints.map(({ slug }) => slug.length));
  for (const { slug, title } of checkpoints) {
    console.log(`  ${slug.padEnd(width)}  ${title}`);
  }
  console.log("");
  console.log(describeHead(await headSha(repoDir), checkpoints));
  return 0;
}

async function resetToCheckpoint(
  repoDir: string,
  checkpoints: Checkpoint[],
  args: Arguments,
  prompter: Prompter,
  runner: CheckpointRunner,
): Promise<number> {
  const checkpoint = await chooseCheckpoint(
    checkpoints,
    args,
    prompter,
    "Which Lesson do you want to move to?",
  );
  if (checkpoint === undefined) return 0;

  const from = await headSha(repoDir);
  if (!(await confirmDiscard(repoDir, prompter))) return 0;

  const target = targetOf(checkpoint, args.solution);
  await git(repoDir, ["reset", "--hard", "--quiet", target]);
  await discardUntrackedFiles(repoDir);
  console.log(`Moved to ${describeTarget(checkpoint, args.solution)}.`);

  return afterMove(repoDir, from, target, runner);
}

async function branchAtCheckpoint(
  repoDir: string,
  checkpoints: Checkpoint[],
  args: Arguments,
  prompter: Prompter,
  runner: CheckpointRunner,
): Promise<number> {
  const checkpoint = await chooseCheckpoint(
    checkpoints,
    args,
    prompter,
    "Which Lesson should the branch start at?",
  );
  if (checkpoint === undefined) return 0;

  const name =
    args.name ?? (await prompter.ask("What should the branch be called?"));
  if (name === undefined || name.trim() === "") return 0;

  const from = await headSha(repoDir);
  if (!(await confirmDiscard(repoDir, prompter))) return 0;

  const target = targetOf(checkpoint, args.solution);
  await git(repoDir, ["reset", "--hard", "--quiet", "HEAD"]);
  await discardUntrackedFiles(repoDir);
  await git(repoDir, ["checkout", "--quiet", "-b", name.trim(), target]);
  console.log(
    `On ${name.trim()}, at ${describeTarget(checkpoint, args.solution)}.`,
  );

  return afterMove(repoDir, from, target, runner);
}

async function cherryPickCheckpoint(
  repoDir: string,
  checkpoints: Checkpoint[],
  args: Arguments,
  prompter: Prompter,
  runner: CheckpointRunner,
): Promise<number> {
  // A cherry-pick merges into what's already here, so unlike reset there's
  // nothing sensible to discard: the work has to be committed first.
  if (await hasUncommittedWork(repoDir)) {
    throw new CheckpointError(
      "You have uncommitted changes. Commit them before cherry-picking a Checkpoint.",
    );
  }

  const applied = await appliedSlugs(repoDir);
  const checkpoint = await chooseCheckpoint(
    checkpoints,
    args,
    prompter,
    "Which Lesson's solution do you want to apply?",
    (candidate) => !applied.has(candidate.slug),
  );
  if (checkpoint === undefined) return 0;

  const from = await headSha(repoDir);
  const result = await gitResult(repoDir, ["cherry-pick", checkpoint.sha]);
  if (!result.ok) {
    const conflicts = (
      await git(repoDir, ["diff", "--name-only", "--diff-filter=U"])
    )
      .split("\n")
      .filter((file) => file !== "");
    // Anything else git refused to do, such as a solution that's already
    // here and would land as an empty commit, it explains better than we can.
    if (conflicts.length === 0) {
      console.error(result.stderr);
      return 1;
    }
    console.error(`${checkpoint.slug} conflicts with your work in:`);
    for (const file of conflicts) console.error(`  ${file}`);
    console.error(
      "Fix those files, then `git cherry-pick --continue`, or `git cherry-pick --abort` to back out.",
    );
    console.error("The database hasn't been rebuilt.");
    return 1;
  }
  console.log(`Applied ${checkpoint.slug}: ${checkpoint.title}.`);

  return afterMove(repoDir, from, "HEAD", runner);
}

/**
 * Leaves the Lesson's solution as unstaged changes on top of its start, so a
 * presenter can talk through the diff and then run it.
 */
async function demoCheckpoint(
  repoDir: string,
  checkpoints: Checkpoint[],
  args: Arguments,
  prompter: Prompter,
  runner: CheckpointRunner,
): Promise<number> {
  const checkpoint = await chooseCheckpoint(
    checkpoints,
    args,
    prompter,
    "Which Lesson do you want to demo?",
  );
  if (checkpoint === undefined) return 0;

  const from = await headSha(repoDir);
  // The install and the rebuild happen at the Lesson's start, so the database
  // has the schema the Lesson begins with and the solution's migration is
  // still there to run live.
  await git(repoDir, ["reset", "--hard", "--quiet", checkpoint.parent]);
  await afterMove(repoDir, from, checkpoint.parent, runner);

  await git(repoDir, ["reset", "--hard", "--quiet", checkpoint.sha]);
  await git(repoDir, ["reset", "--quiet", checkpoint.parent]);
  console.log(
    `HEAD is at the start of ${checkpoint.slug}, with the solution as unstaged changes.`,
  );
  return 0;
}

/** The named Checkpoint, or one picked from a list. */
async function chooseCheckpoint(
  checkpoints: Checkpoint[],
  args: Arguments,
  prompter: Prompter,
  question: string,
  isOffered: (checkpoint: Checkpoint) => boolean = () => true,
): Promise<Checkpoint | undefined> {
  if (args.slug !== undefined) return findCheckpoint(checkpoints, args.slug);

  const offered = checkpoints.filter(isOffered);
  if (offered.length === 0) {
    console.log("Every Checkpoint is already in this branch's history.");
    return undefined;
  }
  const slug = await prompter.choose(
    question,
    offered.map((checkpoint) => ({
      value: checkpoint.slug,
      label: `${checkpoint.slug}  ${checkpoint.title}`,
    })),
  );
  if (slug === undefined) return undefined;
  return findCheckpoint(checkpoints, slug);
}

/** The slugs of Checkpoints already applied on this branch. */
async function appliedSlugs(repoDir: string): Promise<Set<string>> {
  const subjects = await git(repoDir, ["log", "--format=%s", "HEAD"]);
  return new Set(
    subjects
      .split("\n")
      .map(slugOf)
      .filter((slug) => slug !== undefined),
  );
}

/**
 * Asks once before throwing uncommitted work away. Answering No is an ordinary
 * outcome, not an error: nothing is touched and the script stops.
 */
async function confirmDiscard(
  repoDir: string,
  prompter: Prompter,
): Promise<boolean> {
  if (!(await hasUncommittedWork(repoDir))) return true;

  const discard = await prompter.confirm(
    "This throws away your uncommitted changes, including untracked files. Continue?",
  );
  if (!discard) console.log("Nothing changed.");
  return discard;
}

/**
 * Removes untracked files, but not ignored ones: `data.db` and `node_modules`
 * are rebuilt rather than carried between Lessons.
 */
async function discardUntrackedFiles(repoDir: string): Promise<void> {
  await git(repoDir, ["clean", "-fd", "--quiet"]);
}

/**
 * What every successful move ends with: packages when their inputs moved,
 * then a database that matches the schema you've landed on.
 */
async function afterMove(
  repoDir: string,
  from: string,
  to: string,
  runner: CheckpointRunner,
): Promise<number> {
  if (await changedBetween(repoDir, from, to, DOTNET_PACKAGE_INPUTS)) {
    console.log("The .NET projects or packages changed, so restoring them.");
    await runner.restore();
  }
  if (await changedBetween(repoDir, from, to, [NPM_LOCKFILE])) {
    console.log(`${NPM_LOCKFILE} changed, so installing dependencies.`);
    await runner.install();
  }
  console.log("Rebuilding the database: deleting data.db, migrating, seeding.");
  await runner.rebuildDatabase();
  return 0;
}

/** Whether any file matching the pathspecs differs between two commits. */
async function changedBetween(
  repoDir: string,
  from: string,
  to: string,
  pathspecs: string[],
): Promise<boolean> {
  const result = await gitResult(repoDir, [
    "diff",
    "--quiet",
    from,
    to,
    "--",
    ...pathspecs,
  ]);
  return !result.ok;
}
