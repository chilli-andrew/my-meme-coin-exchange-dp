/**
 * Reading Checkpoints out of a repo. A Checkpoint is one commit on the
 * `course` branch holding one Lesson's solution, with the subject
 * `<slug>: <title>`. The Lesson starts at that commit's parent.
 */

import { CheckpointError } from "./errors";
import { git, gitResult, resolveRef } from "./git";

export const COURSE_BRANCH = "course";

/** What separates a Checkpoint's slug from its title in the commit subject. */
const SUBJECT_SEPARATOR = ": ";

/** The slug in a commit subject shaped like `<slug>: <title>`, if it is. */
export function slugOf(subject: string): string | undefined {
  const separator = subject.indexOf(SUBJECT_SEPARATOR);
  return separator > 0 ? subject.slice(0, separator) : undefined;
}

export type Checkpoint = {
  slug: string;
  title: string;
  /** The Lesson's solution. */
  sha: string;
  /** Where the Lesson starts. */
  parent: string;
};

/**
 * Fetches `course` from origin so a student picks up new Lessons without
 * thinking about it, and answers with the ref to read Checkpoints from.
 * A fetch that fails falls back to whatever the clone already has, because
 * being offline shouldn't stop anyone moving between Lessons.
 */
export async function fetchCourseRef(
  repoDir: string,
): Promise<string | undefined> {
  const fetch = await gitResult(repoDir, [
    "fetch",
    "--quiet",
    "origin",
    COURSE_BRANCH,
  ]);
  if (fetch.ok) {
    return resolveRef(repoDir, [
      "FETCH_HEAD",
      `origin/${COURSE_BRANCH}`,
      COURSE_BRANCH,
    ]);
  }

  const local = await resolveRef(repoDir, [
    COURSE_BRANCH,
    `origin/${COURSE_BRANCH}`,
  ]);
  // There being no course branch anywhere isn't worth a warning: the "no
  // Checkpoints yet" message says it better. Falling back to a copy that may
  // be out of date is.
  if (local !== undefined) {
    console.warn(
      `Couldn't fetch origin/${COURSE_BRANCH}, so using the copy in this clone.`,
    );
  }
  return local;
}

/**
 * Every Checkpoint from `main` to `course`, oldest first. `origin/main` wins
 * over the local `main`, which a student may have moved with `reset`.
 */
export async function readCheckpoints(
  repoDir: string,
  courseRef: string,
): Promise<Checkpoint[]> {
  const base = await resolveRef(repoDir, ["origin/main", "main"]);
  if (base === undefined) {
    throw new CheckpointError("This repo has no main branch to measure from.");
  }

  const log = await git(repoDir, [
    "log",
    "--reverse",
    "--format=%H%x00%P%x00%s",
    `${base}..${courseRef}`,
  ]);

  const checkpoints: Checkpoint[] = [];
  for (const line of log.split("\n").filter((line) => line !== "")) {
    const [sha, parents, subject] = line.split("\0");
    const slug = slugOf(subject);
    // A commit on course that isn't shaped like a Checkpoint isn't one.
    if (slug === undefined) continue;
    checkpoints.push({
      slug,
      title: subject.slice(slug.length + SUBJECT_SEPARATOR.length),
      sha,
      parent: parents.split(" ")[0],
    });
  }

  const duplicate = checkpoints.find(
    (checkpoint, index) =>
      checkpoints.findIndex((other) => other.slug === checkpoint.slug) !==
      index,
  );
  if (duplicate !== undefined) {
    throw new CheckpointError(
      `Two Checkpoints on ${COURSE_BRANCH} share the slug "${duplicate.slug}". Each Lesson needs its own.`,
    );
  }

  return checkpoints;
}

/** The Checkpoint with that slug, or a "did you mean" failure. */
export function findCheckpoint(
  checkpoints: Checkpoint[],
  slug: string,
): Checkpoint {
  const checkpoint = checkpoints.find((candidate) => candidate.slug === slug);
  if (checkpoint !== undefined) return checkpoint;

  const suggestion = closestSlug(checkpoints, slug);
  throw new CheckpointError(
    suggestion === undefined
      ? `There's no Checkpoint called "${slug}". Run \`npm run checkpoint -- list\` to see them all.`
      : `There's no Checkpoint called "${slug}". Did you mean "${suggestion}"?`,
  );
}

/** The nearest slug, when one is near enough to be worth suggesting. */
function closestSlug(
  checkpoints: Checkpoint[],
  slug: string,
): string | undefined {
  let best: { slug: string; distance: number } | undefined;
  for (const checkpoint of checkpoints) {
    const distance = editDistance(slug, checkpoint.slug);
    if (best === undefined || distance < best.distance) {
      best = { slug: checkpoint.slug, distance };
    }
  }
  if (best === undefined) return undefined;
  const limit = Math.max(3, Math.floor(slug.length / 2));
  return best.distance <= limit ? best.slug : undefined;
}

/** How many single-character edits turn `a` into `b`. */
function editDistance(a: string, b: string): number {
  let previous = Array.from({ length: b.length + 1 }, (_, index) => index);
  for (let i = 1; i <= a.length; i++) {
    const current = [i];
    for (let j = 1; j <= b.length; j++) {
      current[j] = Math.min(
        previous[j] + 1,
        current[j - 1] + 1,
        previous[j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1),
      );
    }
    previous = current;
  }
  return previous[b.length];
}

/** The commit a command should land on: the Lesson's start, or its solution. */
export function targetOf(checkpoint: Checkpoint, solution: boolean): string {
  return solution ? checkpoint.sha : checkpoint.parent;
}

/** How a landing place reads in a message. */
export function describeTarget(
  checkpoint: Checkpoint,
  solution: boolean,
): string {
  const where = solution ? "the solution of" : "the start of";
  return `${where} ${checkpoint.slug}: ${checkpoint.title}`;
}

/**
 * Where a commit sits in the course. One commit can be both a Lesson's
 * solution and the next Lesson's start, so both get said.
 */
export function describeHead(head: string, checkpoints: Checkpoint[]): string {
  const solution = checkpoints.find((checkpoint) => checkpoint.sha === head);
  const start = checkpoints.find((checkpoint) => checkpoint.parent === head);
  if (solution !== undefined && start !== undefined) {
    return `You're at the solution of ${solution.slug}, which is the start of ${start.slug}.`;
  }
  if (solution !== undefined) {
    return `You're at the solution of ${solution.slug}.`;
  }
  if (start !== undefined) return `You're at the start of ${start.slug}.`;
  return "You aren't at a Checkpoint.";
}
