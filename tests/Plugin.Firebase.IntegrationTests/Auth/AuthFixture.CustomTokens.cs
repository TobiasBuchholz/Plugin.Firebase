using System.Text.Json;
using Plugin.Firebase.Auth;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Functions;
using Plugin.Firebase.IntegrationTests.Functions;
#if IOS
using Foundation;
using Plugin.Firebase.Auth.Platforms.iOS.Extensions;
#endif

namespace Plugin.Firebase.IntegrationTests.Auth
{
    public sealed partial class AuthFixture
    {
        [EmulatorBackendFact]
        public async Task signs_in_user_via_custom_token()
        {
            var auth = CrossFirebaseAuth.Current;
            var uid = IntegrationTestData.UniqueId("custom-token");
            var claims = AuthTestPayloads.CreateNestedCustomClaims();
            var requestJson = JsonSerializer.Serialize(new {
                uid,
                claims,
            });
            var response = await CrossFirebaseFunctions.Current
                .GetHttpsCallable("createCustomToken")
                .CallAsync<CustomTokenResponseData>(requestJson);

            await auth.SignOutAsync();
            var user = (await auth.SignInWithCustomTokenAsync(response.Token)).User!;
            await using var testUser = AuthTestUserScope.TrackCurrentUser(auth);
            var idTokenResult = await user.GetIdTokenResultAsync(forceRefresh: true);

            Assert.Equal(uid, response.Uid);
            Assert.Equal(uid, user.Uid);
            Assert.Equal(uid, auth.CurrentUser!.Uid);
            AuthAssertions.NestedCustomClaims(idTokenResult);
        }


        [EmulatorBackendFact]
        public async Task reads_numeric_claims_into_requested_types()
        {
            var auth = CrossFirebaseAuth.Current;
            var uid = IntegrationTestData.UniqueId("numeric-claims");
            var claims = AuthTestPayloads.CreateNumericCustomClaims();
            var requestJson = JsonSerializer.Serialize(new {
                uid,
                claims,
            });
            var response = await CrossFirebaseFunctions.Current
                .GetHttpsCallable("createCustomToken")
                .CallAsync<CustomTokenResponseData>(requestJson);

            await auth.SignOutAsync();
            var user = (await auth.SignInWithCustomTokenAsync(response.Token)).User!;
            await using var testUser = AuthTestUserScope.TrackCurrentUser(auth);
            var result = await user.GetIdTokenResultAsync(forceRefresh: true);

            // the same claim reads as whichever numeric type is requested
            Assert.Equal((byte) 7, result.GetClaim<byte>("score"));
            Assert.Equal((short) 7, result.GetClaim<short>("score"));
            Assert.Equal(7, result.GetClaim<int>("score"));
            Assert.Equal(7L, result.GetClaim<long>("score"));
            Assert.Equal(7UL, result.GetClaim<ulong>("score"));
            Assert.Equal(7f, result.GetClaim<float>("score"));
            Assert.Equal(7.0, result.GetClaim<double>("score"));
            Assert.Equal(7m, result.GetClaim<decimal>("score"));
            Assert.Equal(7, result.GetClaim<int?>("score"));

            // values at the edge of the requested type
            Assert.Equal(byte.MaxValue, result.GetClaim<byte>("byte_max"));
            Assert.Equal(ByteBackedClaimLevel.Max, result.GetClaim<ByteBackedClaimLevel>("byte_max"));
            Assert.Equal(short.MaxValue, result.GetClaim<short>("short_max"));
            Assert.Equal(int.MaxValue, result.GetClaim<int>("int_max"));
            Assert.Equal(5_000_000_000L, result.GetClaim<long>("above_int"));

            // fractional values truncate toward zero, and decimal keeps the fraction
            Assert.Equal(2, result.GetClaim<int>("positive_fraction"));
            Assert.Equal(-2, result.GetClaim<int>("negative_fraction"));
            Assert.Equal(1.5m, result.GetClaim<decimal>("ratio"));
            Assert.Equal(1.5m, result.GetClaim<decimal?>("ratio"));

            // out-of-range values throw instead of wrapping
            Assert.Throws<OverflowException>(() => result.GetClaim<byte>("above_byte"));
            Assert.Throws<OverflowException>(() => result.GetClaim<ByteBackedClaimLevel>("above_byte"));
            Assert.Throws<OverflowException>(() => result.GetClaim<short>("above_short"));
            Assert.Throws<OverflowException>(() => result.GetClaim<int>("above_int"));
            Assert.Throws<OverflowException>(() => result.GetClaim<uint>("negative"));

            // claims are not coerced between JSON types
            Assert.True(result.GetClaim<bool>("flag"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<int>("flag"));
            Assert.Equal("123", result.GetClaim<string>("numeric_text"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<long>("numeric_text"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<string>("score"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<bool>("score"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<string>("flag"));

            // list elements and dictionary values follow the same rules
            Assert.Equal([7L, 300L], result.GetClaim<List<long>>("levels"));
            Assert.Throws<OverflowException>(() => result.GetClaim<List<byte>>("levels"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<List<string>>("levels"));
            var limits = result.GetClaim<Dictionary<string, long>>("limits");
            Assert.Equal(7L, limits["daily"]);
            Assert.Equal(2L, limits["ratio"]);
            Assert.Throws<InvalidCastException>(() => result.GetClaim<Dictionary<string, bool>>("limits"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<Dictionary<string, string>>("limits"));
            var listedLimits = Assert.Single(result.GetClaim<List<Dictionary<string, long>>>("limit_list"));
            Assert.Equal(7L, listedLimits["daily"]);
            Assert.Equal(2L, listedLimits["ratio"]);
            Assert.Throws<InvalidCastException>(
                () => result.GetClaim<List<Dictionary<string, bool>>>("limit_list")
            );
            // an object read as a plain value doesn't fit either
            Assert.Throws<InvalidCastException>(() => result.GetClaim<List<string>>("limit_list"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<string>("limits"));
            // nor does an array, whether or not its elements would fit the type argument of byte?
            Assert.Throws<InvalidCastException>(() => result.GetClaim<byte?>("single_level"));
            Assert.Throws<InvalidCastException>(() => result.GetClaim<byte?>("levels"));
        }

        [EmulatorBackendFact]
        public async Task reads_null_elements_of_list_and_object_claims()
        {
            var auth = CrossFirebaseAuth.Current;
            var uid = IntegrationTestData.UniqueId("null-element-claims");
            var claims = AuthTestPayloads.CreateNullElementCustomClaims();
            var requestJson = JsonSerializer.Serialize(new {
                uid,
                claims,
            });
            var response = await CrossFirebaseFunctions.Current
                .GetHttpsCallable("createCustomToken")
                .CallAsync<CustomTokenResponseData>(requestJson);

            await auth.SignOutAsync();
            var user = (await auth.SignInWithCustomTokenAsync(response.Token)).User!;
            await using var testUser = AuthTestUserScope.TrackCurrentUser(auth);
            var result = await user.GetIdTokenResultAsync(forceRefresh: true);

            // a JSON null is kept when the element or value type can hold null
            Assert.Equal([7L, null], result.GetClaim<List<long?>>("levels"));
            Assert.Equal(["first", null], result.GetClaim<List<string?>>("names"));
            // an untyped number keeps the type the native parser gave it, which differs by platform
            var untypedLevelList = result.GetClaim<List<object?>>("levels");
            Assert.Equal(2, untypedLevelList.Count);
            Assert.Equal(7L, Convert.ToInt64(untypedLevelList[0]));
            Assert.Null(untypedLevelList[1]);
            var limits = result.GetClaim<Dictionary<string, long?>>("limits");
            Assert.Equal(7L, limits["daily"]);
            Assert.True(limits.ContainsKey("weekly"));
            Assert.Null(limits["weekly"]);
            var untypedLimits = result.GetClaim<Dictionary<string, object?>>("limits");
            Assert.True(untypedLimits.ContainsKey("weekly"));
            Assert.Null(untypedLimits["weekly"]);
            // the untyped payload keeps it too
            var untypedLevels = Assert.IsAssignableFrom<IList<object>>(result.Claims["levels"]);
            Assert.Equal(2, untypedLevels.Count);
            Assert.Null(untypedLevels[1]);

            // and throws when it can't
            Assert.Throws<ArgumentNullException>(() => result.GetClaim<List<long>>("levels"));
            Assert.Throws<ArgumentNullException>(() => result.GetClaim<Dictionary<string, long>>("limits"));
            Assert.Throws<ArgumentNullException>(() => result.GetClaim<Dictionary<string, bool>>("flags"));
        }


#if IOS
        [IosFact]
        public void reads_ios_decimal_numbers_from_their_exact_value()
        {
            // NSJSONSerialization, which parses iOS ID token claims, keeps integers outside the 64-bit range and numbers
            // with more digits than a double holds as NSDecimalNumber; the emulator can't mint such a claim
            var json = NSData.FromString("[-9223372036854775809, 9223372036854775806.9, -0.000000000000000000000000000001, 79228162514264337593543950335.1, 0.12345678901234567890123]");
            var values = (NSArray) NSJsonSerialization.Deserialize(json, default, out var error);
            Assert.Null(error);
            var belowLong = values.GetItem<NSObject>(0)!;
            var nearLongMax = values.GetItem<NSObject>(1)!;
            var tinyNegative = values.GetItem<NSObject>(2)!;
            var aboveDecimal = values.GetItem<NSObject>(3)!;
            var manyDigits = values.GetItem<NSObject>(4)!;

            Assert.IsType<NSDecimalNumber>(belowLong);
            Assert.Throws<OverflowException>(() => NSObjectExtensions.ToObject(belowLong, typeof(long)));
            Assert.Equal(9223372036854775806L, NSObjectExtensions.ToObject(nearLongMax, typeof(long)));
            Assert.Throws<OverflowException>(() => NSObjectExtensions.ToObject(tinyNegative, typeof(uint)));
            Assert.Equal(-1e-30, NSObjectExtensions.ToObject(tinyNegative, typeof(double)));
            Assert.Throws<OverflowException>(() => NSObjectExtensions.ToObject(aboveDecimal, typeof(decimal)));
            // typed and untyped reads give the same correctly rounded double, which DoubleValue doesn't here
            Assert.IsType<NSDecimalNumber>(manyDigits);
            Assert.Equal(0.12345678901234568, NSObjectExtensions.ToObject(manyDigits, typeof(double)));
            Assert.Equal(0.12345678901234568, NSObjectExtensions.ToObject(manyDigits, typeof(object)));
            Assert.Equal(0.12345678901234568, NSObjectExtensions.ToObject(manyDigits));
            // a type that isn't numeric gets the same double as an untyped read
            Assert.Equal(-9223372036854775808.0, NSObjectExtensions.ToObject(belowLong, typeof(IComparable)));
        }
#endif

        [Fact]
        public async Task retrieves_custom_claims()
        {
            var sut = CrossFirebaseAuth.Current;
            await using var user = await AuthTestUserScope.SignInOrCreateWithEmailAndPasswordAsync(
                sut,
                IntegrationTestUsers.CustomClaimsEmail,
                deleteOnDispose: false);
            var idTokenResult = await user.User.GetIdTokenResultAsync();

            AuthAssertions.NestedCustomClaims(idTokenResult);
        }


        [Fact]
        public async Task exposes_id_token_metadata()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("token-metadata");
            await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);

            var idTokenResult = await user.User.GetIdTokenResultAsync();
            var refreshedIdTokenResult = await user.User.GetIdTokenResultAsync(forceRefresh: true);

            Assert.False(string.IsNullOrWhiteSpace(idTokenResult.Token));
            Assert.NotNull(idTokenResult.Claims);
            Assert.NotEmpty(idTokenResult.Claims);
            Assert.NotEqual(default, idTokenResult.AuthDate);
            Assert.NotEqual(default, idTokenResult.IssuedAtDate);
            Assert.NotEqual(default, idTokenResult.ExpirationDate);
            Assert.False(string.IsNullOrWhiteSpace(refreshedIdTokenResult.Token));
            Assert.False(string.IsNullOrWhiteSpace(idTokenResult.SignInProvider));
        }


        [Fact]
        public async Task throws_key_not_found_for_missing_claim()
        {
            var sut = CrossFirebaseAuth.Current;
            var email = IntegrationTestData.UniqueEmail("missing-claim");
            await using var user = await AuthTestUserScope.CreateWithEmailAndPasswordAsync(sut, email);

            var idTokenResult = await user.User.GetIdTokenResultAsync();

            Assert.False(idTokenResult.Claims.ContainsKey("absent_claim"));
            Assert.Throws<KeyNotFoundException>(() => idTokenResult.GetClaim<string>("absent_claim"));
            Assert.Throws<KeyNotFoundException>(() => idTokenResult.GetClaim<int>("absent_claim"));
            Assert.Throws<KeyNotFoundException>(() => idTokenResult.GetClaim<int?>("absent_claim"));
        }

    }
}
