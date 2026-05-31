namespace AcTelemetry.Reader;

internal static class TelemetryPrinter
{
    private static bool _headerPrinted;

    public static void PrintHeader(TelemetrySnapshot snapshot)
    {
        if (_headerPrinted) return;
        _headerPrinted = true;
        Console.WriteLine();
        Console.WriteLine($"Car: {snapshot.CarModel}  |  Track: {snapshot.Track}  |  Max RPM: {snapshot.MaxRpm}");
        Console.WriteLine(new string('-', 72));
    }

    public static void PrintLive(TelemetrySnapshot snapshot)
    {
        var gear = snapshot.Gear switch
        {
            0 => "N",
            -1 => "R",
            _ => snapshot.Gear.ToString()
        };

        var line =
            $"\r[{snapshot.Status,-6}] " +
            $"Speed: {snapshot.SpeedKmh,6:F1} km/h | " +
            $"RPM: {snapshot.Rpms,5} | " +
            $"Gear: {gear,2} | " +
            $"Throttle: {snapshot.Gas * 100,3:F0}% | " +
            $"Brake: {snapshot.Brake * 100,3:F0}% | " +
            $"Lap: {snapshot.CompletedLaps + 1} | " +
            $"LapTime: {snapshot.CurrentTime}  ";

        var width = Console.IsOutputRedirected ? 0 : Console.WindowWidth - 1;
        Console.Write(width > 0 ? line.PadRight(width) : line);
    }
}
