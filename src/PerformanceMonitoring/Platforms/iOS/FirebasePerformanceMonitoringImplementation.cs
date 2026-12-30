using ObjCRuntime;
using Plugin.Firebase.Core;
using Plugin.Firebase.PerformanceMonitoring.Platforms.iOS.Extensions;
using System.Net.Http;
using NativeHttpMetric = Firebase.PerformanceMonitoring.HttpMetric;
using NativePerformance = Firebase.PerformanceMonitoring.Performance;

namespace Plugin.Firebase.PerformanceMonitoring;

/// <inheritdoc/>
public sealed class FirebasePerformanceMonitoringImplementation : DisposableBase, IFirebasePerformanceMonitoring
{
    private readonly NativePerformance _instance;

    /// <summary>
    /// Initializes a new instance of the <see cref="FirebasePerformanceMonitoringImplementation"/> class.
    /// </summary>
    public FirebasePerformanceMonitoringImplementation()
    {
        _instance = NativePerformance.SharedInstance;
    }

    /// <inheritdoc/>
    public bool IsDataCollectionEnabled {
        get => _instance.DataCollectionEnabled;
        set => _instance.DataCollectionEnabled = value;
    }

    /// <inheritdoc/>
    public bool IsInstrumentationEnabled {
        get => _instance.InstrumentationEnabled;
        set => _instance.InstrumentationEnabled = value;
    }

    /// <inheritdoc/>
    public IFirebasePerformanceTrace? NewTrace(string traceName)
    {
        var trace = _instance.GetTrace(traceName);
        return trace is null ? null : new FirebasePerformanceTraceWrapper(trace);
    }

    /// <inheritdoc/>
    public IFirebasePerformanceTrace? StartTrace(string traceName)
    {
        var trace = NativePerformance.StartTrace(traceName);
        return trace is null ? null : new FirebasePerformanceTraceWrapper(trace);
    }

    /// <inheritdoc/>
    public IFirebasePerformanceHttpMetric? NewHttpMetric(
        string url,
        HttpMethod httpMethod
    )
    {
        // Convert the arguments first, so that invalid ones still throw.
        var nativeHttpMethod = httpMethod.ToNative();
        var nativeUrl = new NSUrl(url);

        // The native initializer returns nil while Performance Monitoring is disabled, locally or remotely. The binding
        // constructor reports that as a plain System.Exception, or as an object with a zero handle when
        // ObjCRuntime.Class.ThrowOnInitFailure is false.
        NativeHttpMetric metric;
        try {
            metric = new NativeHttpMetric(nativeUrl, nativeHttpMethod);
        } catch(Exception e) when(e.GetType() == typeof(Exception)) {
            return null;
        }

        return metric.Handle == NativeHandle.Zero ? null : new FirebasePerformanceHttpMetricWrapper(metric);
    }

    /// <inheritdoc/>
    public IFirebasePerformanceHttpMetric? NewHttpMetric(
        Uri url,
        HttpMethod httpMethod
    )
    {
        ArgumentNullException.ThrowIfNull(url);
        return NewHttpMetric(url.AbsoluteUri, httpMethod);
    }
}
