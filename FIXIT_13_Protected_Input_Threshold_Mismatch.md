# FIXIT 13: Protected-Input Tests Used Battery-Input Thresholds

## Problem

Several protected-input voltage tests compared their measured value against battery-input configuration instead of protected-input configuration.

The standard tests loaded protected-input min/max values but still used the battery-input max in the actual comparison.

The DCS01 variants were worse:

- they normalized the reading with `DCS01MeasureBatteryInputVoltage`
- they loaded min/max from `DCS01MeasureBatteryInputVoltage`
- they compared against `MeasureBatteryInputVoltage.MaxValue`

## Affected Code

- `ASA110_Test_Jig/Tests/StandardTests/MeasureProtectedInputVoltage.cs`
- `ASA110_Test_Jig/Tests/StandardTests/VoltageMCU.cs`
- `ASA110_Test_Jig/Tests/DCS01Tests/DCS01ProtectedInputVoltage.cs`
- `ASA110_Test_Jig/Tests/DCS01Tests/DCS01ProtInpVoltage.cs`

## Failure Mode

Boards could be incorrectly passed or failed because the protected-input path was judged against the wrong electrical limits.

That risks:

- false failures on otherwise valid boards
- false passes when the protected rail is out of spec but still inside the battery range
- confusing diagnostics because the logged threshold labels do not match the actual comparison

## Root Cause

The code was partially copied from battery-voltage tests and the threshold references were not updated consistently for the protected-input path.

## Fix Applied

The active fix now:

1. compares standard protected-input readings against `MeasureProtectedInputVoltage.MaxValue`
2. uses `DCS01MeasureProtectedInputVoltage` for DCS01 normalization
3. uses `DCS01MeasureProtectedInputVoltage` for DCS01 min/max bounds
4. compares the DCS01 protected-input paths against the corrected protected-input max value

## Result

After the fix:

- protected-input tests evaluate against their intended thresholds
- DCS01 protected-input paths no longer inherit battery-input limits by mistake
- the configured expected electrical window now matches the actual pass/fail logic

## Validation Checklist

- Set protected-input values just below and just above the protected-input limits and confirm pass/fail behavior matches configuration
- Confirm changing battery-input thresholds no longer changes protected-input outcomes
- Confirm DCS01 protected-input normalization now follows the protected-input config section
