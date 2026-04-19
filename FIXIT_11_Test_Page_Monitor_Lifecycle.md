# FIXIT 11: Test Page GPIO Monitor Was Bound to the Render Lifecycle

## Problem

The test page started the GPIO monitor loop from `OnAfterRenderAsync(...)` and then immediately awaited the long-running monitor task.

That meant the component render lifecycle was tied to a loop that:

- tunes hardware
- waits on lid state changes
- runs the full test sequence
- polls with blocking sleeps

## Affected Code

- `ASA110_Test_Jig/Pages/Test.razor`

## Failure Mode

Even if it appears to work on a single kiosk, this is a brittle lifecycle model.

It can cause:

- navigation/disposal edge cases
- reconnection fragility
- unnecessary coupling between UI rendering and long-lived hardware monitoring

## Root Cause

`OnAfterRenderAsync(...)` is part of the component lifecycle and should not be used as the place to await a monitor loop that effectively lives for the whole page session.

The original code did exactly that:

- start monitor task
- immediately await it

## Fix Applied

The old render-bound monitor startup was left in comments for traceability.

The active fix:

1. adds `IDisposable` to the page
2. adds a guard so the monitor is started only once
3. starts the monitor task without awaiting it from the render lifecycle
4. sets the shared monitoring state when the loop starts
5. stops the loop in `Dispose()`

## Result

After the fix:

- the page can render normally after initialization
- the GPIO monitor still runs in the background for the page lifetime
- teardown is cleaner because disposal explicitly stops the loop

## Validation Checklist

- Open the test page and confirm tests initialize normally
- Confirm the lid monitor still starts and responds as before
- Navigate away from the page and confirm the monitor stop flag is set
- Confirm no duplicate monitor loop is created on rerender
