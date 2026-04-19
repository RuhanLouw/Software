# FIXIT 15: Create User Page Blocked the Blazor Render Thread

## Problem

The Create User page called `getAllUsers().Result` directly inside Razor markup during render.

That forced an async database call to complete synchronously on the UI render path.

## Affected Code

- `ASA110_Test_Jig/Pages/CreateUser.razor`

## Failure Mode

On Blazor Server this can stall the circuit thread and make the page look hung, especially when the database is slow or temporarily unavailable.

It also risks:

- poor first-load responsiveness
- fragile rendering under transient DB latency
- deadlock-prone sync-over-async behavior in UI code

## Root Cause

The page loaded user data at render time instead of loading it during component initialization and rendering from stored state.

## Fix Applied

The active fix now:

1. adds component state for the user list
2. loads users in `OnInitializedAsync()`
3. renders from the stored `users` collection instead of calling `.Result` in markup
4. shows a simple loading row until the initial fetch completes
5. refreshes the list after create and delete actions
6. removes the duplicate `NavigationManager` injection while touching the page

## Result

After the fix:

- the page renders without blocking on a synchronous database wait
- user data is fetched on the proper async lifecycle path
- create and delete actions keep the table in sync with the DB

## Validation Checklist

- Open the Create User page and confirm it renders immediately with a loading state
- Confirm the user table populates once the async fetch completes
- Create and delete a user and confirm the table refreshes without a full page reload
