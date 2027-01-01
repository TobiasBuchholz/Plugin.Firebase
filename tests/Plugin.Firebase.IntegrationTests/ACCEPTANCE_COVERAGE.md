# Integration Acceptance Coverage

`Plugin.Firebase.IntegrationTests` is the acceptance suite for active packages. Dynamic Links is intentionally excluded.

Use this file as the checklist when adding or changing public mobile APIs: every active public surface should be covered automatically, explicitly gated behind a real-backend or opt-in attribute, or documented as not locally assertable.

Run `scripts/check-integration-coverage.rb` after adding or renaming fixtures. The script verifies that every fixture is annotated with `IntegrationTestFixture` metadata and maps to a package listed in the table below. Harness-only fixtures must opt out with `IntegrationTestCoverageIgnore` and a reason.

| Package | Default emulator gate | Real backend | Opt-in/manual | Notes |
|---|---:|---:|---:|---|
| Analytics | No | Yes | No | Verifies SDK acceptance and observable local state; Firebase Console ingestion is not asserted. |
| App Check | Partial | Optional | `PLUGIN_FIREBASE_RUN_APPCHECK_TOKEN_TESTS` | Disabled/debug/provider behavior is automatic. On Android, provider changes after initialization and the `Disabled`-after-install rejection are checked against the installed native factory. On iOS, the default app's native App Check instance is checked against the launch provider, configuring a different provider after initialization throws and names the provider the plugin recorded, that recorded provider is accepted as a no-op, and `PlayIntegrity` is rejected; the recording rules, including the case where the plugin set no provider, are unit tested. Token enforcement requires a real project. |
| Auth | Yes | Partial | `PLUGIN_FIREBASE_RUN_PHONE_AUTH_TESTS` | Email/password, anonymous, custom tokens, email links, metadata, claims, and Android wrapping of non-Firebase Java exceptions from asynchronous and synchronous members are covered. Sign-in, linking and reauthentication with email credentials, including a wrong password and a credential of a different user, and wrapping of native credentials are covered. Sign-in results are covered for new and returning email and anonymous users; `Profile`, `Username` and `Credential` values require an identity provider. Android phone number verification results, repeat calls, resends, timeouts, calls for several numbers and phone number updates are covered with the Auth emulator. Other phone auth requires external credentials. |
| Core initialization | Yes | Yes | No | Verifies that every package resolves after `CrossFirebase.Initialize`, plus singleton dispose/reacquire behavior, without reconfiguring initialized native SDKs. |
| Cloud Messaging | Partial | Optional | `PLUGIN_FIREBASE_RUN_FCM_TOKEN_TESTS`, `PLUGIN_FIREBASE_RUN_FCM_REGISTRATION_TESTS`, `PLUGIN_FIREBASE_RUN_FCM_DELIVERY_TESTS` | Native Android channel mapping, foreground forwarding, notification bundle round-trips, Android tap intents raising one tap when handled again, iOS foreground-presentation and tap-response completion handlers, iOS tap action identifiers on immediate and kept taps, iOS conversion of payloads without an alert (including a local notification's displayed title and body), iOS `GetTokenAsync` before the APNs token is set in the default configuration (the native error is surfaced, and a cached token is returned), iOS token refresh with and without a cached token, and synthetic events are automatic. Token retrieval, token events, and topic operations run in the default configuration. FID registration, repeat callback delivery, and suppression of token refresh run in the opt-in FID configuration. Both modes can test direct push delivery. These registration and delivery tests require a real project and a physical iOS device with APNs on iOS. |
| Crashlytics | Partial | Partial | `PLUGIN_FIREBASE_FORCE_CRASHLYTICS_CRASH`, `PLUGIN_FIREBASE_EXPECT_PREVIOUS_CRASH` | Non-crash APIs are automatic. Previous-crash detection needs a destructive two-run flow. |
| Firestore | Yes | Yes | No | Emulator-backed PR gate covers document, query, transaction, conversion, nullability, listener, lifecycle, and offline behavior, plus `CrossPlatformFirebaseFirestoreException` metadata for rejected writes, rejected transaction commits, failed transactional reads, rejected document and query snapshot listeners, and non-Firebase Java exceptions from asynchronous and synchronous members and inside transactions on Android, and the native retry rules for Firestore errors thrown inside a transaction's update function. Transaction results are checked to come back as-is (`DateTime`, arrays, `IFirestoreObject`, tuples, records), and async update functions to be rejected before anything commits. Writes and query values are checked for rejection of map keys that aren't strings. Null and missing fields are read into model properties with initial values, including pending server timestamps. |
| Functions | Yes | Yes | No | Real backend requires deploying `tests/cloud-functions/functions`. |
| Installations | Partial | Yes | `PLUGIN_FIREBASE_RUN_INSTALLATIONS_DELETE_TESTS` | Delete is opt-in because it resets the shared installation identity. |
| Performance Monitoring | Partial | Yes | No | Verifies SDK acceptance and local state; Firebase Console ingestion is not asserted. |
| Remote Config | No | Yes | No | Requires published real-project parameters. |
| Storage | Yes | Yes | No | Covers root/parent references, pagination tokens, metadata and timestamps, transfers (including read-only file uploads, per-platform content types, and missing-file failures), and success/failure snapshot nullability, plus `CrossPlatformFirebaseStorageException` metadata for missing objects, size-limited downloads, failed transfers, and non-Firebase Java exceptions from asynchronous and synchronous members on Android, and Android `ListAsync` overflow protection. Real backend requires bucket seed files and permissive test rules. |

## Expected Fixture Metadata

| Metadata package | Acceptance coverage row |
|---|---|
| `IntegrationTestPackage.Analytics` | Analytics |
| `IntegrationTestPackage.AppCheck` | App Check |
| `IntegrationTestPackage.Auth` | Auth |
| `IntegrationTestPackage.Core` | Core initialization |
| `IntegrationTestPackage.CloudMessaging` | Cloud Messaging |
| `IntegrationTestPackage.Crashlytics` | Crashlytics |
| `IntegrationTestPackage.Firestore` | Firestore |
| `IntegrationTestPackage.Functions` | Functions |
| `IntegrationTestPackage.Installations` | Installations |
| `IntegrationTestPackage.PerformanceMonitoring` | Performance Monitoring |
| `IntegrationTestPackage.RemoteConfig` | Remote Config |
| `IntegrationTestPackage.Storage` | Storage |

## Harness Rules

- Prefer `Fact`, `EmulatorBackendFact`, `RealFirebaseFact`, `OptInFact`, or `RealFirebaseOptInFact` over runtime skips. Runtime skips can be reported as failures by device runners.
- Put `IntegrationTestFixture(IntegrationTestPackage.X)` on each package fixture root. Use the backend/platform/opt-in fact attributes for method-level metadata, and add `IntegrationTestCase` only when a plain xUnit attribute needs explicit metadata.
- Use `IntegrationTestData` for unique resource names and opt-in configuration values.
- Use `WaitForTestAsync` or `EventuallyAsync` for asynchronous device callbacks so timeout failures include the operation being awaited.
- Keep destructive, paid, external-delivery, or console-ingestion checks behind opt-in attributes.
