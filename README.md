# Meme Coin Exchange

A simulated meme coin exchange. No real crypto is involved; all value is pretend.

This is the C# version: an ASP.NET Core API (`src/MemeCoinExchange.Api`) that owns every rule and
every amount of money, and the React web app (`web/`) that shows it.

## Getting started

You need the .NET 10 SDK and Node.js 22.22 or newer. Open `MemeCoinExchange.slnx` in Visual Studio,
Rider, or VS Code with the C# Dev Kit, or work from a terminal.

```bash
npm install
npm run db:reset   # delete data.db, migrate and seed
npm run dev        # http://localhost:5173
```

`npm run dev` is `dotnet run` in `src/MemeCoinExchange.Api`, so running the API project from your
IDE does the same. It starts the API on http://localhost:5180, which starts the web app's dev server
on http://localhost:5173 and opens the browser there. If no browser opens, go to
http://localhost:5173 yourself. Stopping the API stops both.

The database is `src/MemeCoinExchange.Api/data.db`. Stop the dev server before `npm run db:reset`:
on Windows the reset can't delete the file while the app has it open, and says so.

## Scripts

- `npm run dev`: start the API and the web app's dev server
- `npm run build`: build the API and the web app. `dotnet publish src/MemeCoinExchange.Api` builds
  both for production, with the API serving the web app
- `npm run typecheck`: build the API, which writes its OpenAPI document, then generate the web app's
  API types and route types and run TypeScript
- `npm run lint`: check C# formatting with `dotnet format`, and run ESLint
- `npm run format`: fix C# formatting
- `npm test`: run the xUnit tests and the web app's Vitest tests
- `npm run db:reset`: delete `data.db`, migrate and seed
- `npm run verify`: build with warnings as errors, the xUnit tests and the formatting check, then the
  web app's typecheck, lint and tests, then the checkpoint script's and the request logger's tests,
  stopping at the first failure
- `npm run checkpoint`: move between Lessons
- `npm run request-logger`: log every request your agent sends to the model; see
  `request-logger/README.md`. Borrowed, with thanks, from Matt Pocock's AI Coding
  Crash Course

## Architecture

`docs/architecture-steering.md` is the architecture contract: where code lives, the rules that
keep features apart, and how to write code here. Read it before adding an endpoint, moving a type,
or deciding where new code goes.

## Working through the course

You build one app across the whole course, on your own branch:

1. Clone this repo, or fork it and clone your fork, and follow Getting started.
2. Make your branch off `main`, once:
   ```bash
   git switch -c <your-name>/course
   ```
3. Do every Lesson on that branch, committing as you go.
4. Stuck or behind? Pick up from the end of any Lesson on a fresh branch:
   ```bash
   npm run checkpoint -- branch <slug> <your-name>/<slug> --solution
   ```

Don't create a branch called `course`; that name is for the Checkpoints. The
script always reads them from this repo, even in a fork, so new Lessons reach
you without syncing anything.

## Moving between Lessons

Each Lesson's solution is a Checkpoint: one commit on the `course` branch,
subject `<slug>: <title>`. A Lesson starts at that commit's parent.

```bash
npm run checkpoint -- list                  # every Checkpoint, and where you are
npm run checkpoint -- reset <slug>          # move this branch to a Lesson's start
npm run checkpoint -- reset <slug> --solution
npm run checkpoint -- branch <slug> [name]  # start a new branch there instead
npm run checkpoint -- cherry-pick <slug>    # apply a solution on top of your work
npm run checkpoint -- demo <slug>           # the solution as unstaged changes
```

Leave the slug out to pick from a list. `reset` and `branch` throw away
uncommitted work after asking once, `cherry-pick` refuses until you've
committed, and `demo` (for presenting a Lesson) discards without asking. Every
move then restores the .NET packages if the projects or their packages changed,
runs `npm install` if `package-lock.json` changed, and rebuilds `data.db` from
the schema you land on, so keep anything you want in a commit. As with
`db:reset`, stop the dev server first. The script asks questions, so it only
runs on a terminal: run it yourself rather than through an agent or a script.
