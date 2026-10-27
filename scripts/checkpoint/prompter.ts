/**
 * The questions the script asks a student, on a real terminal. Ctrl-C (or a
 * closed input) counts as "no thanks" and leaves everything alone.
 */

import { createInterface, type Interface } from "node:readline/promises";
import type { Choice, Prompter } from "./command";

export function createPrompter(): { prompter: Prompter; close: () => void } {
  // Only commands that ask something take hold of stdin; `list` leaves the
  // terminal alone.
  let readline: Interface | undefined;
  function open(): Interface {
    if (readline !== undefined) return readline;
    readline = createInterface({
      input: process.stdin,
      output: process.stdout,
    });
    // Answering No and pressing Ctrl-C mean the same thing: nothing happened.
    readline.on("SIGINT", () => {
      readline?.close();
      process.stdout.write("\n");
      process.exit(0);
    });
    return readline;
  }

  async function question(text: string): Promise<string | undefined> {
    try {
      return (await open().question(text)).trim();
    } catch {
      return undefined;
    }
  }

  const prompter: Prompter = {
    async confirm(text) {
      const answer = await question(`${text} [y/N] `);
      return answer === "y" || answer === "yes";
    },
    async ask(text) {
      const answer = await question(`${text} `);
      return answer === "" ? undefined : answer;
    },
    async choose(text, choices: Choice[]) {
      console.log(text);
      choices.forEach(({ label }, index) => {
        console.log(`  ${String(index + 1).padStart(2)}. ${label}`);
      });
      for (;;) {
        const answer = await question(
          `Number (1-${choices.length}), or blank to stop: `,
        );
        if (answer === undefined || answer === "") return undefined;
        const index = Number(answer) - 1;
        if (Number.isInteger(index) && index >= 0 && index < choices.length) {
          return choices[index].value;
        }
        console.log(`Pick a number between 1 and ${choices.length}.`);
      }
    },
  };

  return {
    prompter,
    close: () => readline?.close(),
  };
}
