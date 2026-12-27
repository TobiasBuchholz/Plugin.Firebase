#if ANDROID
using Plugin.Firebase.Analytics.Platforms.Android.Extensions;
#elif IOS
using Plugin.Firebase.Analytics.Platforms.iOS.Extensions;
#endif

namespace Plugin.Firebase.IntegrationTests.Analytics
{
    [IntegrationTestFixture(IntegrationTestPackage.Analytics)]
    [Preserve(AllMembers = true)]
    public sealed class AnalyticsParameterMappingFixture
    {
        [Fact]
        public void rejects_enum_parameters()
        {
            AssertRejected(DayOfWeek.Monday);
        }

        [Fact]
        public void rejects_char_parameters()
        {
            AssertRejected('A');
        }

        [Fact]
        public void rejects_unsupported_values_in_nested_parameters()
        {
            AssertRejected(new Dictionary<string, object> { { "day", DayOfWeek.Monday } });
            AssertRejected(new Dictionary<string, object> { { "grade", 'A' } });
        }

        private static void AssertRejected(object value)
        {
            var parameters = new Dictionary<string, object> { { "value", value } };
#if ANDROID
            Assert.Throws<ArgumentException>(() => parameters.ToBundle());
#elif IOS
            Assert.Throws<ArgumentException>(() => parameters.ToNSDictionary());
#endif
        }

        [Fact]
        public void preserves_explicitly_converted_parameters_and_null()
        {
            var parameters = new Dictionary<string, object> {
                { "day", (long) DayOfWeek.Monday },
                { "grade", 'A'.ToString() },
                { "clear", null! }
            };
#if ANDROID
            using var bundle = parameters.ToBundle();
            Assert.Equal(1L, bundle.GetLong("day"));
            Assert.Equal("A", bundle.GetString("grade"));
            Assert.True(bundle.ContainsKey("clear"));
            Assert.Null(bundle.GetString("clear"));
#elif IOS
            using var dictionary = parameters.ToNSDictionary();
            Assert.Equal(1L, Assert.IsType<Foundation.NSNumber>(dictionary[(Foundation.NSString) "day"]).Int64Value);
            Assert.Equal("A", Assert.IsType<Foundation.NSString>(dictionary[(Foundation.NSString) "grade"]).ToString());
            Assert.IsType<Foundation.NSNull>(dictionary[(Foundation.NSString) "clear"]);
#endif
        }
    }
}