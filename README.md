# Meme Coin Exchange (C#)

A simulated meme coin exchange. No real crypto is involved; all value is pretend.

The C# version of the course's student repo: an ASP.NET Core API with a React web app.

## Getting started

You need the .NET 10 SDK and Node.js 22.22 or newer.

```bash
npm install
npm run db:reset   # delete the database, migrate and seed
npm run dev        # the same as `dotnet run` in src/MemeCoinExchange.Api
```

`npm run dev` starts the API on http://localhost:5180 and the web app on http://localhost:5173, and
opens the browser. `npm run verify` builds, tests, checks formatting, typechecks, lints and tests the
web app, and tests the checkpoint CLI, stopping at the first failure. CI runs the same checks on
this commit, on `main` and on every Checkpoint on `course` (`scripts/ci-checkpoints.sh`).

## Architecture

`docs/architecture-steering.md` is the architecture contract: where code lives, the rules that
keep features apart, and how to write code here. Read it before adding an endpoint, moving a type,
or deciding where new code goes.
