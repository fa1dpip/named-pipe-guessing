# Named Pipe Guessing

This solution contains two console applications:

- `Master` starts one or more `Agent` processes.
- `Agent` connects to the master's named pipe, receives the target number, and guesses it with `Random`.

## Build

```powershell
dotnet build NamedPipeGuessing.sln
```

## Run

Default run with two agents:

```powershell
dotnet run --project Master
```

Run with six agents and CPU affinity:

```powershell
dotnet run --project Master -- --agents 6 --assign-cores
```

## Output

The master prints:

- the generated target number,
- the first agent that guessed correctly,
- the execution time for each agent,
- the CPU core assignment when enabled.

## Notes

- Default two-agent mode uses the names `First` and `Second`.
- If more than two agents are requested, they are named `1..N`.
- Test run outputs can be stored in the `docs/TestRuns` folder.
