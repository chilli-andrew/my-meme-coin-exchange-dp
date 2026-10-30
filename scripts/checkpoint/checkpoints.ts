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

/** Where the fetched copies of the course repo's branches live. */
const COURSE_COPY = `refs/checkpoints/${COURSE_BRANCH}`;
const MAIN_COPY = "refs/checkpoints/main";

/** The two refs Checkpoints are read between. */
export type CourseRefs = {
  /** The tip of the Checkpoints. */
  course: string;
  /** Where Lesson 01 starts. */
  main: string;
};

/**
 * Fetches `course` and `main` from the course repo so a student picks up new
 * Lessons without thinking about it, and answers with the refs to read
 * Checkpoints between.
 *
 * They come from the course repo itself, not from origin: in a fork, origin
 * is the student's own copy, whose `course` stops at the day they forked and
 * whose `main` they can push to. A remote that already points at the course
 * repo is used if there is one, so the fetch goes through whatever SSH key or
 * credentials the student cloned with; otherwise it fetches the URL directly.
 *
 * A fetch that fails falls back to whatever the clone already has, because
 * being offline shouldn't stop anyone moving between Lessons.
 */
export async function fetchCourseRefs(
  repoDir: string,
  courseRepo: string,
): Promise<CourseRefs | undefined> {
  const source = (await remoteFor(repoDir, courseRepo)) ?? courseRepo;
  const fetch = await gitResult(repoDir, [
    "fetch",
    "--quiet",
    source,
    `+refs/heads/${COURSE_BRANCH}:${COURSE_COPY}`,
    `+refs/heads/main:${MAIN_COPY}`,
  ]);
  if (fetch.ok) return { course: COURSE_COPY, main: MAIN_COPY };

  const course = await resolveRef(repoDir, [
    COURSE_COPY,
    `origin/${COURSE_BRANCH}`,
    COURSE_BRANCH,
  ]);
  // There being no course branch anywhere isn't worth a warning: the "no
  // Checkpoints yet" message says it better. Falling back to a copy that may
  // be out of date is.
  if (course === undefined) return undefined;
  console.warn(
    `Couldn't fetch ${COURSE_BRANCH} from ${source}, so using the copy in this clone.`,
  );

  // The local `main` comes last because a student may have moved it with
  // `reset`.
  const main = await resolveRef(repoDir, [MAIN_COPY, "origin/main", "main"]);
  if (main === undefined) {
    throw new CheckpointError("This repo has no main branch to measure from.");
  }
  return { course, main };
}

/** The first remote whose URL is the course repo, however it's spelled. */
async function remoteFor(
  repoDir: string,
  courseRepo: string,
): Promise<string | undefined> {
  const urls = await gitResult(repoDir, [
    "config",
    "--get-regexp",
    "^remote\\..*\\.url$",
  ]);
  if (!urls.ok) return undefined;

  const wanted = repoIdentity(courseRepo);
  for (const line of urls.stdout.split("\n")) {
    const space = line.indexOf(" ");
    const key = line.slice(0, space);
    const url = line.slice(space + 1);
    if (repoIdentity(url) === wanted) {
      return key.slice("remote.".length, -".url".length);
    }
  }
  return undefined;
}

/**
 * A repo URL stripped of the parts that don't say which repo it is, so
 * `https://github.com/o/r.git` and `git@github.com:o/r` come out the same.
 */
export function repoIdentity(url: string): string {
  return url
    .trim()
    .toLowerCase()
    .replace(/^[a-z+]+:\/\/([^@/]+@)?/, "")
    .replace(/^[^@/]+@([^:/]+):/, "$1/")
    .replace(/\/+$/, "")
    .replace(/\.git$/, "");
}

/** Every Checkpoint from `main` to `course`, oldest first. */
export async function readCheckpoints(
  repoDir: string,
  { course, main }: CourseRefs,
): Promise<Checkpoint[]> {
  const log = await git(repoDir, [
    "log",
    "--reverse",
    "--format=%H%x00%P%x00%s",
    `${main}..${course}`,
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
