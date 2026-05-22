// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想
namespace WinFormsHMI.Communication;

public class CommunicationStats
{
    private long _totalRequests;
    private long _successfulRequests;
    private long _totalResponseTimeMs;
    private readonly object _lock = new();

    public long TotalRequests => Interlocked.Read(ref _totalRequests);
    public long SuccessfulRequests => Interlocked.Read(ref _successfulRequests);
    public double SuccessRate => _totalRequests > 0 ? (double)_successfulRequests / _totalRequests * 100 : 100;
    public double AverageResponseTimeMs => _totalRequests > 0 ? (double)_totalResponseTimeMs / _totalRequests : 0;

    public void RecordSuccess(long responseTimeMs)
    {
        Interlocked.Increment(ref _totalRequests);
        Interlocked.Increment(ref _successfulRequests);
        Interlocked.Add(ref _totalResponseTimeMs, responseTimeMs);
    }

    public void RecordFailure()
    {
        Interlocked.Increment(ref _totalRequests);
    }

    public void Reset()
    {
        Interlocked.Exchange(ref _totalRequests, 0);
        Interlocked.Exchange(ref _successfulRequests, 0);
        Interlocked.Exchange(ref _totalResponseTimeMs, 0);
    }
}
