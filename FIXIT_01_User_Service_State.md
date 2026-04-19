# FixIt 01: User Service Session State

## Scope

This document covers issue `1` from the review:

- the signed-in operator state was stored in static fields inside `UserService`
- the service constructor reset that shared state
- pages consumed the static API directly

This document covers:

- `ASA110_Test_Jig/Services/UserService.cs`
- `ASA110_Test_Jig/Pages/Test.razor`
- `ASA110_Test_Jig/Pages/CreateUser.razor`

## Summary Of The Problem

The original `UserService` stored operator state in process-wide static fields:

- `UserCTX`
- `signInStatus`

That means the current user was not scoped to the service instance.

Even in a single-jig deployment, that is still the wrong ownership model for a server-side Blazor service because:

- the state is global instead of service-local
- the constructor resets the global state
- pages call static helpers directly instead of the injected service

## Why This Is A Bug

The service constructor contained:

```csharp
UserCTX = new User { UserId = Guid.Empty };
```

So a new service construction could wipe the current operator state.

Pages also relied on:

- `UserService.GetSignInStatus()`
- `UserService.GetID()`
- `UserService.GetUsername()`
- `UserService.signUserOut()`

That tightly coupled page behavior to static global state.

## Fix Applied

### Change A: Preserve old static state in comments

The original static fields and static helper methods were left in the file as comments for traceability.

### Change B: Replace static session state with instance state

New instance fields now hold the current operator state:

- `_userContext`
- `_signInStatus`

These belong to the `UserService` instance instead of the process.

### Change C: Stop resetting global state in the constructor

The old constructor reset logic was commented out.

The service now starts with a local empty user context instead of mutating shared static state.

### Change D: Replace static page calls with injected service calls

`Test.razor` and `CreateUser.razor` now use the injected `userService` instance:

- `userService.GetSignInStatus()`
- `userService.GetID()`
- `userService.GetUsername()`
- `userService.SignUserOut()`

The old static calls remain in comments beside the new code.

## Result

The signed-in operator is now tied to the active `UserService` instance rather than process-global static fields.

This removes the reviewed issue without deleting the old implementation history.
