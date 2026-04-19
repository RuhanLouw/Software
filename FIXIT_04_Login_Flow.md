# FixIt 04: Login Navigation Flow

## Scope

This document covers issue `4` from the review:

- the login page navigated to `/Test` before checking whether authentication succeeded

File:

- `ASA110_Test_Jig/Pages/Index.razor`

## Summary Of The Problem

The original login path did this immediately after calling `LogUserIn(...)`:

```csharp
NavManager.NavigateTo("/Test", true);
networkConnectionSentinalValue = false;
```

That happened before checking whether the returned user type was `Unkown`.

## Why This Is A Bug

A failed login could still trigger navigation logic before the error branch ran.

That makes the authentication flow incorrect and can produce inconsistent UI behavior.

## Fix Applied

### Change A: Preserve the old flow in comments

The original navigation-first block was left in comments for traceability.

### Change B: Authenticate first, navigate second

The new flow now:

1. calls `userService.LogUserIn(...)`
2. checks whether the result is `UserTypes.Unkown`
3. only stops the monitor and navigates if login succeeded

### Change C: Keep failure on the login page

On failed login:

- show error toast
- clear password
- stay on the login page

## Result

The login page now navigates only after successful authentication.
