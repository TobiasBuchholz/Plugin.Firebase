using System.Runtime.ExceptionServices;
using Firebase.CloudFirestore;
using Plugin.Firebase.Core;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Firestore.Platforms.iOS;
using Plugin.Firebase.Firestore.Platforms.iOS.Extensions;
using FBFirestore = Firebase.CloudFirestore.Firestore;

namespace Plugin.Firebase.Firestore;

/// <summary>
/// iOS implementation of <see cref="IFirebaseFirestore"/> that wraps the native Firebase Firestore SDK.
/// </summary>
public sealed class FirebaseFirestoreImplementation : DisposableBase, IFirebaseFirestore
{
    private static readonly NSString TransactionUpdateErrorDomain = new NSString("Plugin.Firebase.Firestore");

    private FBFirestore _firestore;

    /// <summary>
    /// Initializes a new instance of the <see cref="FirebaseFirestoreImplementation"/> class.
    /// </summary>
    public FirebaseFirestoreImplementation()
    {
        _firestore = FBFirestore.SharedInstance;
    }

    /// <inheritdoc/>
    public IQuery GetCollectionGroup(string collectionId)
    {
        return new QueryWrapper(_firestore.GetCollectionGroup(collectionId));
    }

    /// <inheritdoc/>
    public ICollectionReference GetCollection(string collectionPath)
    {
        return new CollectionReferenceWrapper(_firestore.GetCollection(collectionPath));
    }

    /// <inheritdoc/>
    public IDocumentReference GetDocument(string documentPath)
    {
        return new DocumentReferenceWrapper(_firestore.GetDocument(documentPath));
    }

    /// <inheritdoc/>
    public async Task<TResult> RunTransactionAsync<TResult>(Func<ITransaction, TResult> updateFunc)
    {
        TransactionResultGuard.ThrowIfAsyncResultType(typeof(TResult));
        Exception? exception = null;
        TResult? result = default;
        try {
            await _firestore.RunTransactionAsync(
                (Transaction transaction, ref NSError? error) => {
                    // Captured state is per attempt: when a retry fails after its update function completed,
                    // for example at commit, the failure of an earlier attempt must not be surfaced instead, and
                    // only the attempt that commits provides the result.
                    exception = null;
                    result = default;
                    TResult attemptResult;
                    try {
                        attemptResult = updateFunc(transaction.ToAbstract());
                    } catch(Exception e) {
                        // A failure already wrapped by this plugin, such as a failed transactional read,
                        // surfaces as-is instead of being wrapped twice.
                        exception = e as CrossPlatformFirebaseFirestoreException ?? new FirebaseException(e.Message, e);
                        // Only an error assigned to the ref parameter aborts the native transaction. Native
                        // Firestore applies its retry rules only to an error in the Firestore domain, so when
                        // updateFunc lets a failed transactional read propagate, the SDK's own NSError is handed
                        // back and the transaction is retried if its code is retryable, as on Android. Any other
                        // failure, including one that wraps a failed read, is reported in the plugin's domain,
                        // which marks the transaction permanently failed, so the writes queued before the
                        // failure can neither be retried nor committed.
                        error = FirestoreExceptionFactory.GetFirestoreError(e) ?? CreateUpdateError(e.Message);
                        return null;
                    }
                    // A task TResult is rejected up front; a task returned through an object result means the update
                    // function is asynchronous too, so abort the attempt in the plugin's domain before any of its
                    // writes commit, and surface the ArgumentException as-is.
                    if(TransactionResultGuard.GetAsyncResultException(attemptResult) is { } asyncResultException) {
                        exception = asyncResultException;
                        error = CreateUpdateError(asyncResultException.Message);
                        return null;
                    }
                    // The result never needs to be a Firestore value: keep it in .NET so any
                    // TResult works and nothing can fail after the commit.
                    result = attemptResult;
                    return null;
                }
            );
        } catch(Exception e) {
            // When this project is built in Debug for .NET 11 iOS, the CoreCLR interpreter can skip
            // a filter on this generic async state machine (https://github.com/dotnet/runtime/issues/137632).
            // Optimized NuGet builds are unaffected. Restore filters once the .NET 11 servicing release
            // with https://github.com/dotnet/runtime/pull/138007 is the minimum supported runtime.
            if(exception != null) {
                // the task faulted with the error assigned in the last attempt; surface its managed failure instead
                if(exception is CrossPlatformFirebaseFirestoreException) {
                    // rethrow without resetting the stack trace of the call that failed inside the update function
                    ExceptionDispatchInfo.Throw(exception);
                }
                throw exception;
            }
            if(FirestoreExceptionFactory.IsNativeFirestoreException(e)) {
                throw FirestoreExceptionFactory.Create(e);
            }
            throw;
        }
        // set by the attempt that committed, so only null when updateFunc returned null
        return result!;
    }

    private static NSError CreateUpdateError(string message)
    {
        return NSError.FromDomain(
            TransactionUpdateErrorDomain,
            -1,
            new NSDictionary<NSString, NSObject>(NSError.LocalizedDescriptionKey, new NSString(message)));
    }

    /// <inheritdoc/>
    public IWriteBatch CreateBatch()
    {
        return _firestore.CreateBatch().ToAbstract();
    }

    /// <inheritdoc/>
    public Task WaitForPendingWritesAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => _firestore.WaitForPendingWritesAsync());
    }

    /// <inheritdoc/>
    public Task DisableNetworkAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => _firestore.DisableNetworkAsync());
    }

    /// <inheritdoc/>
    public Task EnableNetworkAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => _firestore.EnableNetworkAsync());
    }

    /// <inheritdoc/>
    public Task ClearPersistenceAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => _firestore.ClearPersistenceAsync());
    }

    /// <inheritdoc/>
    public Task TerminateAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => _firestore.TerminateAsync());
    }

    /// <inheritdoc/>
    public void Restart()
    {
        _firestore = FBFirestore.SharedInstance;
    }

    /// <inheritdoc/>
    public void UseEmulator(string host, int port)
    {
        _firestore.UseEmulatorWithHost(host, port);
        Settings = new FirestoreSettings(Settings.Host);
    }

    /// <inheritdoc/>
    public FirestoreSettings Settings {
        get => _firestore.Settings.ToAbstract();
        set => _firestore.Settings = value.ToNative();
    }
}