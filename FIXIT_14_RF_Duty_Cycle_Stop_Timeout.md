# FIXIT 14: RF TX/RSSI Test Could Hang While Waiting for the Send Loop to Stop

## Problem

The DCS01 RF transmission-power test started a background send loop, cancelled it, and then called `.Wait()` on the task without any timeout.

That made the test vulnerable to hanging forever if the loop did not exit promptly after cancellation.

## Affected Code

- `ASA110_Test_Jig/Tests/DCS01Tests/DCS01RFTransmissionPowerTXRSSI.cs`

## Failure Mode

If the RF send loop got stuck in blocking serial work, the test sequence could stall indefinitely instead of failing cleanly.

That could:

- freeze the active test run
- block the operator until manual intervention
- hide the real RF communication issue behind an apparent kiosk hang

## Root Cause

The code relied on cooperative cancellation, but the shutdown path used an unconditional blocking wait:

- cancel token
- `asyncTask.Wait()`

There was no timeout and no explicit failure if the send loop failed to stop.

## Fix Applied

The active fix now:

1. removes the `Task.Run(...).Wait()` pattern
2. starts the send loop directly as a task
3. replaces `Thread.Sleep(100)` in the loop with `await Task.Delay(100, cancellationToken)`
4. waits for loop shutdown with `Task.WhenAny(...)` and a bounded timeout
5. throws a timeout failure if the loop does not stop in time
6. lets real send-loop exceptions propagate instead of being silently swallowed

## Result

After the fix:

- the test no longer blocks forever waiting for loop shutdown
- cancellation is handled through an async path
- RF communication failures surface as controlled test failures instead of hidden hangs

## Validation Checklist

- Run a normal RF TX/RSSI flow and confirm it still completes
- Force the send loop to block or ignore cancellation and confirm the test fails with the new timeout path
- Force a send-loop exception and confirm the outer test now records failure instead of silently continuing
