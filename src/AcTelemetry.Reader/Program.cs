using AssettoCorsaSharedMemory;
using AcTelemetry.Reader;

var snapshot = new TelemetrySnapshot();
var snapshotLock = new object();

var ac = new AssettoCorsa
{
    PhysicsInterval = 100,
    GraphicsInterval = 500,
    StaticInfoInterval = 5000
};

ac.PhysicsUpdated += (_, e) =>
{
    lock (snapshotLock)
    {
        snapshot.SpeedKmh = e.Physics.SpeedKmh;
        snapshot.Rpms = e.Physics.Rpms;
        snapshot.Gear = e.Physics.Gear;
        snapshot.Gas = e.Physics.Gas;
        snapshot.Brake = e.Physics.Brake;
        snapshot.SteerAngle = e.Physics.SteerAngle;
        snapshot.Clutch = e.Physics.Clutch;
    }
};

ac.GraphicsUpdated += (_, e) =>
{
    lock (snapshotLock)
    {
        snapshot.CompletedLaps = e.Graphics.CompletedLaps;
        snapshot.CurrentTime = e.Graphics.CurrentTime;
        snapshot.LastTime = e.Graphics.LastTime;
        snapshot.BestTime = e.Graphics.BestTime;
        snapshot.Position = e.Graphics.Position;
        snapshot.Status = e.Graphics.Status;
        snapshot.Session = e.Graphics.Session;
    }
};

ac.StaticInfoUpdated += (_, e) =>
{
    lock (snapshotLock)
    {
        snapshot.CarModel = e.StaticInfo.CarModel;
        snapshot.Track = e.StaticInfo.Track;
        snapshot.MaxRpm = e.StaticInfo.MaxRpm;
    }
    TelemetryPrinter.PrintHeader(snapshot);
};

Console.WriteLine("AC Telemetry Reader");
Console.WriteLine("Press Ctrl+C to exit.");

ac.Start();

var timeout = TimeSpan.FromMinutes(3);
var started = DateTimeOffset.UtcNow;
while (!ac.IsRunning)
{
    var elapsed = DateTimeOffset.UtcNow - started;
    if (elapsed > timeout)
    {
        Console.WriteLine("\nAssetto Corsa shared memory not available - start the game and load a session first.");
        ac.Stop();
        Environment.Exit(1);
    }
    Console.Write($"\rWaiting for Assetto Corsa... ({elapsed.TotalSeconds:F0}s)   ");
    await Task.Delay(2000);
}

Console.WriteLine("\rAssetto Corsa connected!                    ");

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

using var printTimer = new System.Timers.Timer(300) { AutoReset = true };
printTimer.Elapsed += (_, _) =>
{
    TelemetrySnapshot current;
    lock (snapshotLock)
    {
        current = new TelemetrySnapshot
        {
            SpeedKmh = snapshot.SpeedKmh,
            Rpms = snapshot.Rpms,
            Gear = snapshot.Gear,
            Gas = snapshot.Gas,
            Brake = snapshot.Brake,
            SteerAngle = snapshot.SteerAngle,
            Clutch = snapshot.Clutch,
            CompletedLaps = snapshot.CompletedLaps,
            CurrentTime = snapshot.CurrentTime,
            LastTime = snapshot.LastTime,
            BestTime = snapshot.BestTime,
            Position = snapshot.Position,
            Status = snapshot.Status,
            Session = snapshot.Session,
            CarModel = snapshot.CarModel,
            Track = snapshot.Track,
            MaxRpm = snapshot.MaxRpm
        };
    }
    TelemetryPrinter.PrintLive(current);
};
printTimer.Start();

try
{
    await Task.Delay(Timeout.Infinite, cts.Token);
}
catch (OperationCanceledException) { }

Console.WriteLine("\nStopping...");
printTimer.Stop();
ac.Stop();
