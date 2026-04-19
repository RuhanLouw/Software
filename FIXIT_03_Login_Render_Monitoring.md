# FixIt 03: Login Page Render Loop Monitoring

## Scope

This document covers issue `3` from the review:

- the login page starts the network-monitor loop on every render
- repeated renders can create multiple concurrent monitor loops
- those loops share state and can produce duplicated or noisy behavior

This document only covers the login-page monitoring lifecycle in `ASA110_Test_Jig/Pages/Index.razor`.

## File Involved

- `ASA110_Test_Jig/Pages/Index.razor`

## Summary Of The Problem

The login page uses `OnAfterRenderAsync` to start background monitoring of network connectivity.

The original implementation did this:

```csharp
protected override async Task OnAfterRenderAsync(bool firstRender)
{
    _gpioOrchestrator.EnableInternalUSBPower();
    Task monitoringTask = Task.Run(() => StartMonitoringConnection());
}
```

That implementation ignores `firstRender` and launches a new background task after every render.

Since `StartMonitoringConnection()` is a loop, each render can create another long-running monitor task.

## Why This Is A Bug

`OnAfterRenderAsync` is not a one-time startup hook.

It runs after every render of the component.

That means:

- first page load creates one monitor loop
- a later rerender creates another monitor loop
- further rerenders keep adding more loops

All of those loops share the same component fields:

- `isConnected`
- `networkConnectionSentinalValue`

So the component ends up with multiple background tasks mutating shared state at the same time.

## Practical Failure Modes

### 1. Duplicate connectivity checks

Each active loop pings the same endpoint every five seconds.

If multiple loops exist, the app does multiple redundant checks instead of one.

### 2. Duplicate toast notifications

Each loop can independently decide that the network state changed and call:

- `ToastService.ShowInfo("Network connection is available")`
- `ToastService.ShowWarning("Network connection lost")`

That can create duplicate or repeated operator notifications.

### 3. Unnecessary background work on the Radxa

These loops are small, but they are permanent while the page is open.

Multiple copies add:

- extra ping traffic
- extra task scheduling
- extra UI-side state activity

This is wasteful and avoidable.

### 4. Nondeterministic state updates

Because multiple loops read and write the same state flags, behavior becomes timing-dependent.

That does not always crash the app, but it makes the component less predictable.

## Root Cause

The root cause is that the original code treats `OnAfterRenderAsync` like a startup method instead of a rerender lifecycle method.

The page needed a one-time initialization path, but the code used an every-render hook without a guard.

## Correct Behavior

The correct behavior is:

1. start the monitoring loop only once per component instance
2. keep a flag that records whether monitoring has already started
3. stop the loop when the component is disposed

That gives the page a stable lifecycle:

- one page instance
- one monitor loop
- one stop signal on disposal

## Fix Strategy

Per instruction, do not delete the original code.

Implementation strategy:

- comment out the old `OnAfterRenderAsync` logic
- add a guarded one-time startup path
- add component disposal to stop monitoring cleanly

## Implemented Fix

### Change A: Preserve the old logic in comments

The original `OnAfterRenderAsync` body is left in the file as commented-out code for traceability.

This keeps the previous behavior visible during review without leaving it active.

### Change B: Add a one-time startup guard

The page now uses:

- `firstRender`
- `connectionMonitoringStarted`

to ensure the monitor loop starts only once.

New fields added:

```csharp
private bool connectionMonitoringStarted = false;
private Task? connectionMonitoringTask;
```

New logic:

- only on the first render
- only if monitoring has not already started
- enable internal USB power once
- start the background task once

## Why both checks are used

`firstRender` is the primary lifecycle guard.

`connectionMonitoringStarted` is an extra defensive guard that prevents accidental duplicate startup if the lifecycle changes later or the code is modified again.

### Change C: Stop monitoring on component disposal

The page now implements:

```csharp
@implements IDisposable
```

and adds:

```csharp
public void Dispose()
{
    networkConnectionSentinalValue = false;
}
```

This ensures the loop exits when the page instance is disposed.

## Why disposal matters

Without disposal, a background loop can outlive the useful life of the page instance.

Even if navigation usually stops it elsewhere, disposal is the correct component-level stop point.

## What This Fix Does Not Change

This fix does not change:

- the ping target
- the login flow
- the toast messages
- the network check interval

It only fixes the lifecycle bug that created duplicate monitor loops.

## Validation Plan

After this fix, validate the following:

### Case 1: Initial page load

- one monitor loop starts
- internal USB power is enabled once
- no duplicate toasts appear

### Case 2: Rerender while staying on the login page

- no additional monitor loop starts
- monitoring behavior remains stable

### Case 3: Navigation away from the login page

- the component disposes
- the sentinel is cleared
- the monitor loop exits

### Case 4: Network loss and restoration

- one warning toast appears when connectivity is lost
- one info toast appears when connectivity returns
- repeated duplicate notifications do not appear from stacked loops

## Expected User-Facing Improvement

After the fix:

- the login page runs a single connectivity monitor instead of many
- operator toasts are less noisy
- the page is more predictable during rerenders
- unnecessary background work is removed

## Conclusion

Issue `3` is a genuine runtime lifecycle bug.

It does not directly affect hardware measurements like issue `2`, but it does make the login page behave unreliably by creating duplicated background tasks.

The implemented fix keeps the old code in comments, starts monitoring only once, and stops monitoring when the page is disposed.
