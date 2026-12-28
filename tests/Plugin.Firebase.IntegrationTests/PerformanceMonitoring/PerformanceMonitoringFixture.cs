using Plugin.Firebase.PerformanceMonitoring;

namespace Plugin.Firebase.IntegrationTests.PerformanceMonitoring;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.PerformanceMonitoring)]
[Preserve(AllMembers = true)]
public sealed class PerformanceMonitoringFixture
{
    public static TheoryData<HttpMethod> HttpMethods => [
        HttpMethod.Get,
        HttpMethod.Put,
        HttpMethod.Post,
        HttpMethod.Delete,
        HttpMethod.Head,
        HttpMethod.Patch,
        HttpMethod.Options,
        HttpMethod.Trace,
        HttpMethod.Connect
    ];

    [Fact]
    public void round_trips_collection_enabled_state()
    {
        var sut = CrossFirebasePerformanceMonitoring.Current;
        var originalValue = sut.IsDataCollectionEnabled;

        try {
            sut.IsDataCollectionEnabled = false;
            PerformanceAssertions.DataCollectionEnabled(sut, false);

            sut.IsDataCollectionEnabled = true;
            PerformanceAssertions.DataCollectionEnabled(sut, true);
        }
        finally {
            sut.IsDataCollectionEnabled = originalValue;
            PerformanceAssertions.DataCollectionEnabled(sut, originalValue);
        }
    }

    [IosFact]
    public void keeps_instrumentation_running_after_a_late_disable_on_ios()
    {
        var sut = CrossFirebasePerformanceMonitoring.Current;

        // The iOS test host enables instrumentation before Firebase configures, so this run is instrumented.
        Assert.True(sut.IsInstrumentationEnabled);
        PerformanceAssertions.PersistedInstrumentationEnabled(true);

        try {
            // A disable after Firebase configures is persisted for the next app start. The running app stays
            // instrumented, and the native getter keeps reporting that.
            sut.IsInstrumentationEnabled = false;
            PerformanceAssertions.PersistedInstrumentationEnabled(false);
            Assert.True(sut.IsInstrumentationEnabled);
        }
        finally {
            sut.IsInstrumentationEnabled = true;
        }

        PerformanceAssertions.PersistedInstrumentationEnabled(true);
    }

    [AndroidFact]
    public void rejects_instrumentation_toggling_on_android()
    {
        var sut = CrossFirebasePerformanceMonitoring.Current;

        Assert.Throws<NotSupportedException>(() => { _ = sut.IsInstrumentationEnabled; });
        Assert.Throws<NotSupportedException>(() => { sut.IsInstrumentationEnabled = false; });
    }

    [Fact]
    public void records_custom_trace_attributes_and_metrics()
    {
        var trace = CrossFirebasePerformanceMonitoring.Current.NewTrace("test_custom_trace_contract");
        Assert.NotNull(trace);
        var started = false;

        try {
            PerformanceAssertions.TraceName(trace, "test_custom_trace_contract");

            trace.PutAttribute(PerformanceAssertions.AttributeName, PerformanceAssertions.AttributeValue);
            PerformanceAssertions.TraceAttribute(trace, PerformanceAssertions.AttributeValue);

            trace.Start();
            started = true;

            trace.PutMetric(PerformanceAssertions.MetricName, 1);
            trace.IncrementMetric(PerformanceAssertions.MetricName, 1);
            PerformanceAssertions.TraceMetric(trace, 2);

            trace.RemoveAttribute(PerformanceAssertions.AttributeName);
            PerformanceAssertions.TraceAttributeRemoved(trace);
        }
        finally {
            if(started) {
                trace.Stop();
            }
        }
    }

    [Fact]
    public void records_started_custom_trace_metrics()
    {
        var trace = CrossFirebasePerformanceMonitoring.Current.StartTrace("test_started_trace_contract");
        Assert.NotNull(trace);

        try {
            PerformanceAssertions.TraceName(trace, "test_started_trace_contract");

            trace.PutMetric(PerformanceAssertions.MetricName, 3);
            trace.IncrementMetric(PerformanceAssertions.MetricName, 4);
            PerformanceAssertions.TraceMetric(trace, 7);
        }
        finally {
            trace.Stop();
        }
    }

    [Fact]
    public void ignores_custom_traces_while_collection_is_disabled()
    {
        var sut = CrossFirebasePerformanceMonitoring.Current;
        var originalValue = sut.IsDataCollectionEnabled;

        try {
            sut.IsDataCollectionEnabled = false;

            PerformanceAssertions.InactiveTraceContract(sut.NewTrace("test_disabled_trace"), "test_disabled_trace");
            PerformanceAssertions.InactiveTraceContract(
                sut.StartTrace("test_disabled_started_trace"),
                "test_disabled_started_trace"
            );
        }
        finally {
            sut.IsDataCollectionEnabled = originalValue;
        }
    }

    [Fact]
    public void ignores_custom_traces_with_an_invalid_name()
    {
        var sut = CrossFirebasePerformanceMonitoring.Current;

        // Both native SDKs reserve the leading underscore.
        PerformanceAssertions.InactiveTraceContract(sut.NewTrace("_test_invalid_trace"), "_test_invalid_trace");
        PerformanceAssertions.InactiveTraceContract(
            sut.StartTrace("_test_invalid_started_trace"),
            "_test_invalid_started_trace"
        );
    }

    [Fact]
    public void ignores_http_metrics_while_collection_is_disabled()
    {
        var sut = CrossFirebasePerformanceMonitoring.Current;
        var originalValue = sut.IsDataCollectionEnabled;
        const string url = "https://example.com/performance-monitoring/disabled";

        try {
            sut.IsDataCollectionEnabled = false;

            PerformanceAssertions.InactiveHttpMetricContract(sut.NewHttpMetric(url, HttpMethod.Get));
            PerformanceAssertions.InactiveHttpMetricContract(sut.NewHttpMetric(new Uri(url), HttpMethod.Get));

#if IOS
            // With this runtime setting off, the binding constructor returns an object with a zero handle and does
            // not throw.
            var throwOnInitFailure = ObjCRuntime.Class.ThrowOnInitFailure;
            try {
                ObjCRuntime.Class.ThrowOnInitFailure = false;

                PerformanceAssertions.InactiveHttpMetricContract(sut.NewHttpMetric(url, HttpMethod.Get));
                PerformanceAssertions.InactiveHttpMetricContract(sut.NewHttpMetric(new Uri(url), HttpMethod.Get));
            }
            finally {
                ObjCRuntime.Class.ThrowOnInitFailure = throwOnInitFailure;
            }
#endif

            // Invalid arguments are still rejected.
            PerformanceAssertions.NullHttpMetricUriThrows(sut);
            PerformanceAssertions.UnsupportedStringHttpMetricMethodThrows(sut);
        }
        finally {
            sut.IsDataCollectionEnabled = originalValue;
        }
    }

    [Theory]
    [MemberData(nameof(HttpMethods))]
    public void records_string_http_metric_for_each_method(HttpMethod method)
    {
        var metric = CrossFirebasePerformanceMonitoring.Current.NewHttpMetric(
            GetHttpMetricUrl("string", method),
            method
        );

        PerformanceAssertions.HttpMetricContract(metric);
    }

    [Theory]
    [MemberData(nameof(HttpMethods))]
    public void records_uri_http_metric_for_each_method(HttpMethod method)
    {
        var metric = CrossFirebasePerformanceMonitoring.Current.NewHttpMetric(
            new Uri(GetHttpMetricUrl("uri", method)),
            method
        );

        PerformanceAssertions.HttpMetricContract(metric);
    }

    [Fact]
    public void throws_for_null_http_metric_uri()
    {
        PerformanceAssertions.NullHttpMetricUriThrows(CrossFirebasePerformanceMonitoring.Current);
    }

    [Fact]
    public void throws_for_unsupported_string_http_metric_method()
    {
        PerformanceAssertions.UnsupportedStringHttpMetricMethodThrows(CrossFirebasePerformanceMonitoring.Current);
    }

    [Fact]
    public void throws_for_unsupported_uri_http_metric_method()
    {
        PerformanceAssertions.UnsupportedUriHttpMetricMethodThrows(CrossFirebasePerformanceMonitoring.Current);
    }

    [Fact]
    public void records_http_metric_for_lowercase_method()
    {
        PerformanceAssertions.LowercaseHttpMetricMethodContract(CrossFirebasePerformanceMonitoring.Current);
    }

    [RealFirebaseFact]
    public void real_backend_accepts_custom_trace()
    {
        var trace = CrossFirebasePerformanceMonitoring.Current.NewTrace("test_real_backend_trace");
        Assert.NotNull(trace);
        var started = false;

        try {
            trace.PutAttribute(PerformanceAssertions.AttributeName, "real_backend");
            trace.Start();
            started = true;
            trace.PutMetric(PerformanceAssertions.MetricName, 1);
            trace.IncrementMetric(PerformanceAssertions.MetricName, 1);
            PerformanceAssertions.TraceMetric(trace, 2);
        }
        finally {
            if(started) {
                trace.Stop();
            }
        }
    }

    [RealFirebaseFact]
    public void real_backend_accepts_custom_http_metric()
    {
        var metric = CrossFirebasePerformanceMonitoring.Current.NewHttpMetric(
            "https://example.com/performance-monitoring/real-backend",
            HttpMethod.Get
        );

        PerformanceAssertions.HttpMetricContract(metric);
    }

    private static string GetHttpMetricUrl(string overloadName, HttpMethod method)
    {
        return $"https://example.com/performance-monitoring/{overloadName}/{method.Method.ToLowerInvariant()}";
    }
}