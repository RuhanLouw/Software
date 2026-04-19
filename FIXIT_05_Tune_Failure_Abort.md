# FixIt 05: Tune Failure Should Not Kill The App

## Scope

This document covers issue `5` from the review:

- a tuning failure on the test page terminated the entire application process

File:

- `ASA110_Test_Jig/Pages/Test.razor`

## Summary Of The Problem

The original code handled a tune failure like this:

```csharp
_logger.LogError("Unable to tune the internal PCB");
Environment.Exit(-1);
```

That means one RF tuning failure could terminate the whole jig application.

## Why This Is A Bug

This is too aggressive for a runtime test failure:

- it kills the UI
- it kills unrelated in-memory state
- it prevents graceful operator recovery

A failed tune should abort the current run, not the process.

## Fix Applied

### Change A: Preserve the old process-exit logic in comments

The original `Environment.Exit(-1)` behavior remains in comments for traceability.

### Change B: Replace process exit with controlled abort

The new behavior:

- logs the failure
- shows an operator-facing error toast
- clears `SharedStates.TestRunning`
- sets `stopThread = true`
- returns from `monitorGPIO()`

## Result

A tuning failure now aborts the current run without terminating the whole application process.
