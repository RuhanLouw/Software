# FixIt 06: Serial Port Configuration Guard

## Scope

This document covers issue `6` from the review:

- serial-port configuration lookup could return null
- the serial adapter dereferenced it immediately

Files:

- `Core/Repositories/TestJigRepository.cs`
- `Core/Adapters/SerialAdapter.cs`

## Summary Of The Problem

The repository method used:

```csharp
return await ctx.SerialPortConfigurations.FirstOrDefaultAsync(...);
```

but the adapter constructor immediately dereferenced the result:

```csharp
_waitForMessageTimeout = serialPortConfiguration.WaitForMessageTimeout;
```

If the DB row was missing, the adapter would fail with a null-reference.

## Why This Is A Bug

A missing serial-port configuration is an operational problem that should fail clearly.

The old behavior failed late and opaquely.

## Fix Applied

### Change A: Make repository nullability explicit

`GetSerialPortConfiguration(...)` now returns `Task<SerialPortConfiguration?>`.

This makes the possible absence of a row explicit in the type.

### Change B: Preserve the old adapter constructor block in comments

The original constructor path was kept in comments for traceability.

### Change C: Add a guard with a clear error

The adapter constructor now checks for a missing configuration and throws:

```csharp
throw new InvalidOperationException($"Missing serial port configuration for '{_serialPortTypes}'.");
```

## Result

The app now fails with a clear configuration error instead of an unhelpful null-reference when a serial-port row is missing.
