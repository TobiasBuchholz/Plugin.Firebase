using Plugin.Firebase.PerformanceMonitoring.Platforms.iOS.Extensions;
using NativeTrace = Firebase.PerformanceMonitoring.Trace;

namespace Plugin.Firebase.PerformanceMonitoring;

/// <inheritdoc/>
public sealed class FirebasePerformanceTraceWrapper : IFirebasePerformanceTrace
{
    private readonly NativeTrace? _trace;
    private readonly string _name;

    /// <summary>
    /// Initializes a new instance of the <see cref="FirebasePerformanceTraceWrapper"/> class.
    /// </summary>
    /// <param name="trace">The native Firebase trace.</param>
    public FirebasePerformanceTraceWrapper(NativeTrace trace)
    {
        _trace = trace;
        _name = trace.Name;
    }

    // The native SDK returns no trace while Performance Monitoring is disabled or when the name is invalid. The wrapper
    // then does nothing and keeps the requested name, trimmed as both native SDKs do.
    internal FirebasePerformanceTraceWrapper(NativeTrace? trace, string name)
    {
        _trace = trace;
        _name = trace?.Name ?? name.Trim();
    }

    /// <inheritdoc/>
    public string Name => _name;

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, string> Attributes =>
        _trace?.Attributes.ToReadOnlyDictionary() ?? new Dictionary<string, string>();

    /// <inheritdoc/>
    public void Start()
    {
        _trace?.Start();
    }

    /// <inheritdoc/>
    public void Stop()
    {
        _trace?.Stop();
    }

    /// <inheritdoc/>
    public void IncrementMetric(string metricName, long incrementBy)
    {
        _trace?.IncrementMetric(metricName, incrementBy);
    }

    /// <inheritdoc/>
    public void PutMetric(string metricName, long value)
    {
        _trace?.SetIntValue(value, metricName);
    }

    /// <inheritdoc/>
    public long GetLongMetric(string metricName)
    {
        return _trace?.GetIntValue(metricName) ?? 0;
    }

    /// <inheritdoc/>
    public void PutAttribute(string attribute, string value)
    {
        _trace?.SetValue(value, attribute);
    }

    /// <inheritdoc/>
    public string? GetAttribute(string attribute)
    {
        return _trace?.GetValue(attribute);
    }

    /// <inheritdoc/>
    public void RemoveAttribute(string attribute)
    {
        _trace?.RemoveAttribute(attribute);
    }
}
