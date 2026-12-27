using Plugin.Firebase.PerformanceMonitoring;

namespace Plugin.Firebase.IntegrationTests.PerformanceMonitoring;

internal static class PerformanceAssertions
{
    public const string AttributeName = "source";
    public const string AttributeValue = "integration_test";
    public const string MetricName = "items";

    public static void DataCollectionEnabled(IFirebasePerformanceMonitoring monitoring, bool expectedValue)
    {
        Assert.Equal(expectedValue, monitoring.IsDataCollectionEnabled);
    }

    public static void PersistedInstrumentationEnabled(bool expectedValue)
    {
#if IOS
        // FPRConfigurations persists the flag in the standard user defaults under this key, misspelled upstream. The
        // key is internal to the SDK, so a rename fails here instead of leaving the setter unchecked.
        const string key = "com.firebase.performanceInsrumentationEnabled";
        var value = Foundation.NSUserDefaults.StandardUserDefaults[key] as Foundation.NSNumber;
        Assert.True(value != null, $"The native SDK no longer persists instrumentation under '{key}'.");
        Assert.Equal(expectedValue, value!.BoolValue);
#else
        throw new PlatformNotSupportedException();
#endif
    }

    public static void TraceName(IFirebasePerformanceTrace trace, string expectedName)
    {
        Assert.Equal(expectedName, trace.Name);
    }

    public static void TraceAttribute(IFirebasePerformanceTrace trace, string attributeValue)
    {
        Assert.Equal(attributeValue, trace.GetAttribute(AttributeName));
        Assert.True(trace.Attributes.ContainsKey(AttributeName));
        Assert.Equal(attributeValue, trace.Attributes[AttributeName]);
    }

    public static void TraceMetric(IFirebasePerformanceTrace trace, long expectedValue)
    {
        Assert.Equal(expectedValue, trace.GetLongMetric(MetricName));
    }

    public static void TraceAttributeRemoved(IFirebasePerformanceTrace trace)
    {
        Assert.Null(trace.GetAttribute(AttributeName));
        Assert.False(trace.Attributes.ContainsKey(AttributeName));
    }

    public static void HttpMetricContract(IFirebasePerformanceHttpMetric metric)
    {
        var started = false;

        try {
            metric.PutAttribute(AttributeName, AttributeValue);
            HttpMetricAttribute(metric);

            metric.Start();
            started = true;

            metric.SetHttpResponseCode(200);
            metric.SetRequestPayloadSize(10);
            metric.SetResponsePayloadSize(20);
            metric.SetResponseContentType("text/plain");
            metric.SetResponseContentType(null);

            metric.RemoveAttribute(AttributeName);
            HttpMetricAttributeRemoved(metric);
        }
        finally {
            if(started) {
                metric.Stop();
            }
        }
    }

    public static void InactiveTraceContract(IFirebasePerformanceTrace trace, string expectedName)
    {
        TraceName(trace, expectedName);
        Assert.Empty(trace.Attributes);

        trace.Start();
        trace.PutMetric(MetricName, 1);
        trace.IncrementMetric(MetricName, 1);
        TraceMetric(trace, 0);

        // Android keeps attributes of an inactive trace locally and iOS has no native trace to keep them, so only the
        // state after the removal is the same.
        trace.PutAttribute(AttributeName, AttributeValue);
        trace.RemoveAttribute(AttributeName);
        TraceAttributeRemoved(trace);

        trace.Stop();
    }

    public static void InactiveHttpMetricContract(IFirebasePerformanceHttpMetric metric)
    {
        Assert.Empty(metric.Attributes);

        metric.Start();
        metric.SetHttpResponseCode(200);
        metric.SetRequestPayloadSize(10);
        metric.SetResponsePayloadSize(20);
        metric.SetResponseContentType("text/plain");

        // See InactiveTraceContract for why the attribute isn't read back before the removal.
        metric.PutAttribute(AttributeName, AttributeValue);
        metric.RemoveAttribute(AttributeName);
        HttpMetricAttributeRemoved(metric);

        metric.Stop();
    }

    public static void NullHttpMetricUriThrows(IFirebasePerformanceMonitoring monitoring)
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => monitoring.NewHttpMetric(
                ((Uri) null!)!,
                HttpMethod.Get
            )
        );
        Assert.Equal("url", exception.ParamName);
    }

    public static void UnsupportedStringHttpMetricMethodThrows(IFirebasePerformanceMonitoring monitoring)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => monitoring.NewHttpMetric(
                "https://example.com/performance-monitoring/unsupported-string-method",
                new HttpMethod("BREW")
            )
        );
        Assert.Equal("httpMethod", exception.ParamName);
    }

    public static void UnsupportedUriHttpMetricMethodThrows(IFirebasePerformanceMonitoring monitoring)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => monitoring.NewHttpMetric(
                new Uri("https://example.com/performance-monitoring/unsupported-uri-method"),
                new HttpMethod("BREW")
            )
        );
        Assert.Equal("httpMethod", exception.ParamName);
    }

    public static void LowercaseHttpMetricMethodContract(IFirebasePerformanceMonitoring monitoring)
    {
        var method = new HttpMethod("get");
        Assert.Equal(HttpMethod.Get, method);

        var stringMetric = monitoring.NewHttpMetric(
            "https://example.com/performance-monitoring/lowercase-string-method",
            method
        );
        HttpMetricContract(stringMetric);

        var uriMetric = monitoring.NewHttpMetric(
            new Uri("https://example.com/performance-monitoring/lowercase-uri-method"),
            method
        );
        HttpMetricContract(uriMetric);
    }

    private static void HttpMetricAttribute(IFirebasePerformanceHttpMetric metric)
    {
        Assert.Equal(AttributeValue, metric.GetAttribute(AttributeName));
        Assert.True(metric.Attributes.ContainsKey(AttributeName));
        Assert.Equal(AttributeValue, metric.Attributes[AttributeName]);
    }

    private static void HttpMetricAttributeRemoved(IFirebasePerformanceHttpMetric metric)
    {
        Assert.Null(metric.GetAttribute(AttributeName));
        Assert.False(metric.Attributes.ContainsKey(AttributeName));
    }
}