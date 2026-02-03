using System.Diagnostics;

public class SystemMonitor
{
    private readonly Process _process = Process.GetCurrentProcess();
    private readonly Queue<Exception> _recentExceptions = new(5);

    public double GetCpuUsage() 
    {
        // Simple cross-platform CPU calculation
        var startTime = DateTime.UtcNow;
        var startCpu = _process.TotalProcessorTime;
        Thread.Sleep(100); // Small sample window
        var endCpu = _process.TotalProcessorTime;
        var endTime = DateTime.UtcNow;

        var cpuMs = (endCpu - startCpu).TotalMilliseconds;
        var totalMs = (endTime - startTime).TotalMilliseconds;
        return (cpuMs / (Environment.ProcessorCount * totalMs)) * 100;
    }

    public long GetMemoryUsageMb() => _process.WorkingSet64 / 1024 / 1024;
    public double GetMemoryUsageGb() => Math.Round(_process.WorkingSet64 / (1024.0 * 1024.0 * 1024.0), 2);


    public void LogException(Exception ex) 
    {
        if (_recentExceptions.Count >= 5) _recentExceptions.Dequeue();
        _recentExceptions.Enqueue(ex);
    }

    public IEnumerable<Exception> GetExceptions() => _recentExceptions;
}