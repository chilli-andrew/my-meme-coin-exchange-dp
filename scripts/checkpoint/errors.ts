/**
 * A failure the student is meant to read, not a bug: an unknown slug, a dirty
 * working tree, a locked database. The command prints the message on its own
 * and exits 1, with no stack trace.
 */
export class CheckpointError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "CheckpointError";
  }
}
