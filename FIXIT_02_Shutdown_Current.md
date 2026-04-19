# FixIt 02: Shutdown Current Test Path

## Scope

This document covers issue `2` from the review:

- The shutdown current test path is wired incorrectly.
- The current code can report a false pass for shutdown current.
- The orchestrator also contains a latent null-reference bug for the dedicated shutdown-current test class.

This document is intentionally limited to the shutdown-mode and shutdown-current logic.

## Files Involved

- `ASA110_Test_Jig/Orchestrator's/TestOrchestrator.cs`
- `ASA110_Test_Jig/Tests/StandardTests/EnterShutdownMode.cs`
- `ASA110_Test_Jig/Tests/StandardTests/MeasureShutdownCurrentConsumption.cs`
- `Core/ConfigurationData/TestConfiguration/EnableDisableStandardTests.cs`
- `ASA110_Test_Jig/appsettings.json`

## Summary Of The Problem

The code currently mixes two different responsibilities:

1. Put the unit into shutdown mode.
2. Measure and validate shutdown current against thresholds.

Those responsibilities should be separate and explicit, but the current implementation blends them in a way that can allow a board to pass without proper threshold validation.

There is also code for a dedicated shutdown-current test class, but the orchestrator does not wire it correctly.

## Current Behavior

### 1. The test list advertises a shutdown-current expectation from the wrong step

In `TestOrchestrator.IntitializeTestResults()`, the code adds a test called:

- `TestName = "SFX Shutdown Mode"`

It also assigns this expected outcome:

- `ExpectedOutcome = $"X<{...MaxShutdownCurrentConsumption}"`

This appears in the `EnterShutdownMode` test item, not in a dedicated current-measurement item.

That means the UI presents a current-threshold expectation on a step that is nominally about entering shutdown mode.

## Why this is a design bug

Entering shutdown mode and validating shutdown current are not the same thing:

- A device can enter shutdown mode but still consume too much current.
- A device can fail to respond in a way that looks like shutdown, while the measured current is still wrong.
- A device can produce a current reading that must be validated against configured min/max thresholds before being treated as a pass.

The current test naming and test list blur those concerns.

### 2. `EnterShutdownMode` marks pass without threshold validation

In `EnterShutdownMode.ShutDownDevice(...)`, the code:

- attempts to send shutdown commands repeatedly
- expects a `TimeoutException` as the success path
- disables ST-Link
- reads current
- stores the current as `ImaxShutdown`
- sets:
  - `test.Result = $"Shutdown current: {ShutdownCurrent} uA"`
  - `test.TestStatus = TestStatus.Passed`

The problem is that this path does **not** compare the measured current against:

- `MinShutdownCurrentConsumption`
- `MaxShutdownCurrentConsumption`

So if the unit enters shutdown but consumes too much current, the test can still pass.

## Why this is a real hardware risk

This is not a cosmetic problem. It can produce false-positive production results:

- a board with excessive shutdown leakage can pass
- the database can store a shutdown current value without the test actually enforcing the limit
- operators will see a passed test and assume the current check was applied when it was not

For a production jig, that is a significant validation defect.

### 3. The dedicated shutdown-current class exists but is not correctly wired

There is already a separate class:

- `MeasureShutdownCurrentConsumption`

That class correctly performs threshold validation:

- fail if above max
- fail if below min
- pass only if within range

This is the right place for shutdown-current validation logic.

However, the orchestrator currently has two problems:

- it accepts `MeasureShutdownCurrentConsumption measurementShutdownCurrentConsumption` in the constructor
- but it never assigns it to the field `this.measurementShutdownCurrentConsumption`

As a result, the field remains null.

Later, in `RunTest(...)`, the orchestrator has this case:

- `Tests.MeasureShutdownCurrentConsumption`

and it calls:

- `measurementShutdownCurrentConsumption.MeasureShutdown(...)`

If that case is ever reached, it can null-reference.

## Why this bug may be hidden today

This defect can stay hidden if the dedicated test is not currently scheduled.

That appears to be the current situation:

- the test list includes `EnterShutdownMode`
- the test list does not clearly add a separate `MeasureShutdownCurrentConsumption` item in the active standard-flow path

So the app may appear to work while still using the wrong logic.

This is dangerous because:

- the bug remains in production code
- enabling the proper dedicated test later can immediately trigger runtime failures
- current shutdown-current enforcement is still wrong even when no null-reference occurs

## Root Cause

The root cause is a partial refactor that was not completed.

The codebase shows evidence that shutdown mode and shutdown current were meant to become separate test steps, but the refactor stopped halfway:

- the dedicated measurement class exists
- the config model contains a separate flag for shutdown-current measurement
- the orchestrator has a dedicated field and switch case
- but the field assignment is missing
- and the active initialized test list still relies on the shutdown-mode step for current behavior

So the current state is internally inconsistent.

## Correct Behavior

The correct behavior should be:

1. `EnterShutdownMode` only verifies that the unit entered shutdown mode.
2. `MeasureShutdownCurrentConsumption` performs the actual current measurement and threshold validation.
3. The orchestrator schedules those as separate steps when configured.
4. The UI reflects the correct expected outcome on the correct step.

## Fix Strategy

Per instruction, **do not delete old code**.

For implementation:

- comment out the incorrect old logic
- add new logic below it
- leave enough comments to show why the old code was retired

This should be done even for small blocks, so the historical behavior remains visible in source control.

## Required Code Changes

### Change A: Fix the constructor wiring in `TestOrchestrator`

#### Problem

The constructor receives `MeasureShutdownCurrentConsumption measurementShutdownCurrentConsumption` but never assigns it to the instance field.

#### Fix

Comment out nothing here unless there is conflicting old assignment logic.

Add the missing line:

```csharp
this.measurementShutdownCurrentConsumption = measurementShutdownCurrentConsumption;
```

#### Result

If the dedicated shutdown-current test is scheduled, it will no longer fail because of a null field.

### Change B: Stop using `EnterShutdownMode` as the shutdown-current validator

#### Problem

`EnterShutdownMode` currently:

- interprets timeout as success
- measures shutdown current
- marks the test passed
- never validates thresholds

#### Fix

Comment out the old current-measurement-and-pass block inside the `TimeoutException` handler.

Then add new code so that `EnterShutdownMode` does only one thing:

- confirm the device entered shutdown mode successfully

Recommended new behavior:

- if repeated command attempts complete without timeout, treat that as failure to enter shutdown
- if timeout indicates the device actually stopped responding because it shut down, return pass for shutdown-mode entry only
- do not validate current in this class
- do not set shutdown-current-specific result text here

#### Result

This restores a clean separation of responsibilities.

### Change C: Add the dedicated shutdown-current test item to the initialized test list

#### Problem

The active test list currently adds `EnterShutdownMode` with a shutdown-current threshold string.

That is misleading and incomplete.

#### Fix

In `IntitializeTestResults()`:

- comment out the current `ExpectedOutcome` line on the shutdown-mode item if it references current thresholds
- keep or rename the shutdown-mode test item so its expectation reflects mode transition, not current range
- add a second test item for `Tests.MeasureShutdownCurrentConsumption`

Recommended naming:

- `SFX Shutdown Mode`
- `Shutdown current consumption`

Recommended expectations:

- shutdown mode item: a textual expectation such as `"Device enters shutdown mode"`
- shutdown current item:
  - `"{Min}<X<{Max}"`

#### Result

The operator will see the real test sequence:

1. enter shutdown mode
2. measure shutdown current

### Change D: Ensure config drives the dedicated shutdown-current step

#### Problem

The config model already contains:

- `EnableDisableMeasureShutdownCurrentConsumption`

but the active test list appears to rely mainly on `EnableDisableEnterShutdownMode`.

#### Fix

In test initialization:

- retain the shutdown-mode flag for the shutdown-mode step
- use `EnableDisableMeasureShutdownCurrentConsumption` to decide whether the dedicated current step is added

Do not overload one flag to control both behaviors unless that is an intentional product requirement.

#### Result

The config becomes honest and maintainable.

### Change E: Keep database updates aligned with the split flow

#### Problem

Right now `EnterShutdownMode` writes `ImaxShutdown` during its timeout-success path.

If that measurement moves to the dedicated class, this DB write belongs there.

#### Fix

Comment out the old `ImaxShutdown` write in `EnterShutdownMode`.

Leave the real `ImaxShutdown` persistence in `MeasureShutdownCurrentConsumption`.

#### Result

The DB field is updated by the test that actually validates the measurement.

## Recommended Implementation Order

1. Fix constructor assignment in `TestOrchestrator`.
2. Comment out old measurement logic in `EnterShutdownMode`.
3. Add new shutdown-mode-only logic in `EnterShutdownMode`.
4. Update `IntitializeTestResults()` to add the dedicated shutdown-current test item.
5. Ensure `RunTest(...)` keeps the dedicated `MeasureShutdownCurrentConsumption` case.
6. Verify config uses separate flags correctly.
7. Build and run a bench test on the jig.

## Comment-Out Policy For This Fix

Because the instruction is to preserve old code:

- old logic should remain in place but commented out
- each commented block should have a short note such as:
  - `// Old behavior: measured shutdown current here and marked pass without threshold validation`
  - `// Retained for traceability during jig refactor`

New replacement logic should be added immediately below the commented block.

This will make code review easier and reduce confusion during hardware-side verification.

## Validation Plan

After the code changes, validate the following on real hardware:

### Case 1: Normal board

- board enters shutdown mode
- dedicated shutdown-current test runs
- measured current is within threshold
- both tests pass

### Case 2: Board fails to enter shutdown

- shutdown-mode test fails
- shutdown-current test does not run, or fails in a controlled way depending on intended sequencing

### Case 3: Board enters shutdown but current is too high

- shutdown-mode test passes
- shutdown-current test fails
- DB stores measured value
- overall unit fails

### Case 4: Board enters shutdown but current is too low

- shutdown-mode test passes
- shutdown-current test fails

### Case 5: ST-Link / GPIO recovery path

- ensure disabling and re-enabling ST-Link during low-current measurement still leaves the jig in a recoverable state
- verify the external RF reset still behaves as expected after the shutdown-current step

## Expected User-Facing Improvement

After the fix:

- the operator sees accurate test names
- the operator sees accurate expected outcomes
- shutdown current is genuinely validated
- false passes for shutdown current are eliminated
- enabling the dedicated shutdown-current test no longer risks a null-reference from the orchestrator

## Risk Notes

This fix changes test sequencing behavior, so the main risk is not compilation, it is jig timing:

- some boards may require a specific delay between entering shutdown and measuring low current
- ST-Link disable/enable timing may affect repeatability
- reset timing after current measurement may need to stay unchanged

For that reason, the fix should preserve existing delays initially unless hardware testing shows they are wrong.

## Conclusion

Issue `2` is a real production bug, not just untidy code.

The main defect is:

- shutdown current is being treated as passed without threshold validation in the active shutdown path

The supporting defect is:

- the proper dedicated measurement class exists but is not wired correctly

The correct fix is to split responsibilities cleanly:

- shutdown-mode entry in `EnterShutdownMode`
- shutdown-current threshold enforcement in `MeasureShutdownCurrentConsumption`

And per instruction, the incorrect old behavior should be commented out, not removed, before the new code is added.
