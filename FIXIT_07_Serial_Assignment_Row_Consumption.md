# FIXIT 07: Serial Assignment Consumes the Wrong Credential Rows

## Problem

The serial-assignment flow fetched two "next serial number" rows during one assignment attempt:

- one row was used to generate the serialization file
- a second row was used only to populate `testInfo.Key`

That made the database state inconsistent with the actual unit state. One credential row could be burned without being written to hardware, and the test record could store a key that did not match the serialized unit.

There was a second defect in the same area:

- the code checked `if (newSerialNumber == null)`
- but the repository method used `FirstAsync()`

That meant an empty serial-number pool threw before the null check ever ran.

## Affected Code

- `ASA110_Test_Jig/Tests/StandardTests/AssignSerialNumber.cs`
- `Core/Repositories/TestJigRepository.cs`

## Failure Mode

On the production floor, this could cause:

- a unit being serialized with one PAC/key set while the DB records another key
- serial-number inventory being consumed faster than expected
- a hard exception when the serial pool is empty instead of a controlled test failure with a clear reason

## Root Cause

The assignment logic assumed it could fetch two independent "next" records safely, but the operation is conceptually single-row:

- one unit
- one credential row
- one serialized identity

The null-handling path also assumed repository semantics that did not match the actual implementation.

## Fix Applied

The old code was left in comments for traceability. The active fix does the following:

1. Adds a new repository method:

- `GetNextSerialNumberOrNull()`

This returns `FirstOrDefaultAsync(...)` instead of throwing when the pool is empty.

2. Updates `AssignSerialNumber` to use only one serial-number row for the assignment.

3. Ensures the DB test record uses the same key that is written to the device.

4. Replaces active `.Result` and `.Wait()` calls in the assignment path with `await`, so the flow stays consistent with the rest of the async code.

## Result

After the fix:

- a single assignment consumes only one credential row
- the written key and recorded key stay aligned
- an empty credential pool fails cleanly with a user-visible failure reason instead of throwing first

## Validation Checklist

- Run with at least one valid unused serial row and confirm:
  - the written serial matches the DB row
  - the PAC/key in the DB match the row actually consumed
- Run with no unused serial rows and confirm:
  - the test fails gracefully
  - the result shows "No more serial numbers available"
- Confirm no second unused row is marked fetched during one assignment
