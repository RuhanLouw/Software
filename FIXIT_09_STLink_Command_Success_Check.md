# FIXIT 09: ST-Link Commands Could Be Marked Successful Without Real Success

## Problem

Several ST-Link helper methods started a command, waited with `Task.WhenAny(...)`, and then returned success if the timeout task did not win.

That logic was incomplete.

If the command failed quickly, `Task.WhenAny(...)` still completed, but the code never awaited the command task afterward. That meant:

- a fast command failure could be treated as success
- the calling test path could continue as if erase/read/write operations had succeeded

## Affected Code

- `Core/Helpers/STLinkHelper.cs`

Impacted methods:

- `GetInfoAsync(...)`
- `EraseFlashAsync()`
- `EraseCredentialFlashAsync()`
- `WriteFileToFlashAsync(...)`

## Failure Mode

This is a hardware-integrity bug, not just a logging issue.

Examples:

- flash write fails, but serialization continues as if the write succeeded
- erase fails, but later code assumes clean flash contents
- OTP read fails, but the next step assumes the data file was produced correctly

## Root Cause

`Task.WhenAny(...)` only answers which task finished first.

It does not:

- prove that the command completed successfully
- surface command exceptions by itself

The original code handled timeout, but not actual command failure completion.

## Fix Applied

The old timeout-only blocks were left in comments for traceability.

The active fix introduces a shared helper:

- `ExecuteCommandWithTimeoutAsync(...)`

That helper:

1. starts the command with a cancellation token
2. races it against a timeout
3. throws `STLinkTimeoutException` on timeout
4. awaits the command task after it wins, so failures are surfaced properly

The affected ST-Link methods now use this helper instead of only checking whether the timeout task lost.

## Result

After the fix:

- timeout is still handled explicitly
- non-timeout command failures are no longer misreported as success
- higher-level hardware flows now receive truthful success/failure behavior from ST-Link operations

## Validation Checklist

- Force a bad `st-flash` call and confirm the helper returns failure instead of success
- Force a timeout and confirm `STLinkTimeoutException` is still thrown
- Run a known-good flash/read path and confirm success behavior remains unchanged
