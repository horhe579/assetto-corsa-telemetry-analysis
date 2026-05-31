using AssettoCorsaSharedMemory;

namespace AcTelemetry.Reader;

internal sealed class TelemetrySnapshot
{
    // Physics
    public float SpeedKmh { get; set; }
    public int Rpms { get; set; }
    public int Gear { get; set; }
    public float Gas { get; set; }
    public float Brake { get; set; }
    public float SteerAngle { get; set; }
    public float Clutch { get; set; }

    // Graphics
    public int CompletedLaps { get; set; }
    public string CurrentTime { get; set; } = string.Empty;
    public string LastTime { get; set; } = string.Empty;
    public string BestTime { get; set; } = string.Empty;
    public int Position { get; set; }
    public AC_STATUS Status { get; set; }
    public AC_SESSION_TYPE Session { get; set; }

    // Static (set once on session load)
    public string CarModel { get; set; } = string.Empty;
    public string Track { get; set; } = string.Empty;
    public int MaxRpm { get; set; }
}
