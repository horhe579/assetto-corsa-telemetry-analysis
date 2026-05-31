# Assetto Corsa Telemetry Analysis

## AC Telemetry Reader

Console app that reads live telemetry from Assetto Corsa via Windows shared memory and prints it to the console. Proof-of-concept for data capture - no storage or upload yet.

### Prerequisites

- Windows (shared memory is a Win32 mechanism - no other OS supported)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or newer
- Assetto Corsa running with a session loaded on track

### How to run

```
dotnet run --project src/AcTelemetry.Reader
```

Or build first then run the binary:

```
dotnet build AcTelemetryAnalysis.slnx
.\src\AcTelemetry.Reader\bin\Debug\net8.0-windows\AcTelemetry.Reader.exe
```

### Expected output

If AC is not running, the app waits up to 3 minutes polling every 2 seconds:

```
Waiting for Assetto Corsa... (4s)
```

Once connected, a one-time header is printed from static info (car/track/max RPM), then a live line updates every 300ms:

```
Car: ferrari_458_gt2  |  Track: monza  |  Max RPM: 9000
------------------------------------------------------------------------
[AC_LIVE] Speed:  142.3 km/h | RPM:  6800 | Gear:  4 | Throttle:  87% | Brake:   0% | Lap: 3 | LapTime: 1:23.456
```

If AC never starts within 3 minutes:

```
Assetto Corsa shared memory not available - start the game and load a session first.
```

Press `Ctrl+C` to exit cleanly.

### Library

Uses [mdjarv/assettocorsasharedmemory](https://github.com/mdjarv/assettocorsasharedmemory) vendored under `src/AssettoCorsaSharedMemory/`. The library is not published to NuGet so the source is included directly. It connects to Windows named shared memory regions written by Assetto Corsa:

- `Local\acpmf_physics` - speed, RPM, gear, throttle, brake, etc.
- `Local\acpmf_graphics` - lap times, position, session status
- `Local\acpmf_static` - car model, track, fixed session info

### Project structure

```
AcTelemetryAnalysis.slnx
src/
  AssettoCorsaSharedMemory/   - vendored library (net8.0-windows)
  AcTelemetry.Reader/         - console app (net8.0-windows)
    Program.cs                - wires events, wait loop, print timer
    TelemetrySnapshot.cs      - mutable container for latest merged values
    TelemetryPrinter.cs       - console output helpers
```
