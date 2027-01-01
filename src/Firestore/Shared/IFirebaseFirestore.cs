namespace Plugin.Firebase.Firestore;

/// <summary>
/// Represents a Firestore Database and is the entry point for all Firestore operations.
/// </summary>
public interface IFirebaseFirestore : IDisposable
{
    /// <summary>
    /// Creates and returns a new <c>IQuery</c> object that includes all documents in the database that are contained.
    /// </summary>
    /// <param name="collectionId">The collectionId of the collection or subcollection.</param>
    /// <returns></returns>
    IQuery GetCollectionGroup(string collectionId);

    /// <summary>
    /// Gets a <c>ICollectionReference</c> object referring to the collection at the specified path within the database.
    /// </summary>
    /// <param name="collectionPath">The slash-separated path of the collection for which to get a <c>ICollectionReference</c>.</param>
    /// <returns></returns>
    ICollectionReference GetCollection(string collectionPath);

    /// <summary>
    /// Gets a <c>IDocumentReference</c> object referring to the document at the specified path within the database.
    /// </summary>
    /// <param name="documentPath">The slash-separated path of the document for which to get a <c>IDocumentReference</c>.</param>
    /// <returns></returns>
    IDocumentReference GetDocument(string documentPath);

    /// <summary>
    /// Executes the given updateBlock and then attempts to commit the changes applied within an atomic transaction.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <paramref name="updateFunc"/> may run more than once when the transaction is retried, so it should not change state
    /// outside the transaction. Throwing from <paramref name="updateFunc"/> aborts the transaction without committing any of
    /// its writes and faults the returned task with a <see cref="Plugin.Firebase.Core.Exceptions.FirebaseException"/> whose
    /// <see cref="Exception.InnerException"/> is the exception thrown by <paramref name="updateFunc"/>, on both platforms.
    /// </para>
    /// <para>
    /// A <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseFirestoreException"/> that the plugin raised for a
    /// native Firestore error, for example from a failed <see cref="ITransaction.GetDocument{T}"/>, is instead handed back to
    /// the native SDK when <paramref name="updateFunc"/> lets it propagate. Its <see cref="Exception.InnerException"/> is
    /// the native <c>FirebaseFirestoreException</c> on Android, or the <c>NSErrorException</c> for a
    /// <c>FIRFirestoreErrorDomain</c> error on iOS. The native SDK applies its transaction retry rules to that error on both
    /// platforms. If the error is retryable, such as <c>ABORTED</c> because a document changed between two reads, the
    /// transaction is retried and <paramref name="updateFunc"/> runs again. Otherwise, or once no retries are left, the
    /// returned task faults with a <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseFirestoreException"/> for
    /// the same native error; it isn't wrapped again. On Android the same applies to a native
    /// <c>FirebaseFirestoreException</c> that <paramref name="updateFunc"/> throws directly.
    /// </para>
    /// <para>
    /// Only the exception thrown by <paramref name="updateFunc"/> is checked, not its
    /// <see cref="Exception.InnerException"/>: an exception of your own that wraps a failed read aborts the transaction
    /// without a retry, like any other exception. A
    /// <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseFirestoreException"/> that doesn't carry a native
    /// Firestore error, for example one you construct yourself or, on Android, one whose
    /// <see cref="Exception.InnerException"/> is a Java exception other than <c>FirebaseFirestoreException</c>, also aborts the transaction without a retry, and the
    /// returned task faults with it unchanged.
    /// </para>
    /// <para>
    /// When the native SDK fails the transaction itself, for example because the backend rejects the commit, the returned
    /// task also faults with a <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseFirestoreException"/>.
    /// </para>
    /// <para>
    /// <paramref name="updateFunc"/> must be synchronous. The native SDKs commit the transaction as soon as it returns, so an
    /// <c>async</c> update function would commit only the writes made before its first <c>await</c>. When
    /// <typeparamref name="TResult"/> is <see cref="Task"/>, <see cref="ValueTask"/> or <see cref="ValueTask{TResult}"/>,
    /// which the compiler infers for an <c>async</c> lambda, the returned task faults with an
    /// <see cref="ArgumentException"/> before the transaction starts, so <paramref name="updateFunc"/> never runs. When
    /// <paramref name="updateFunc"/> returns a task through another <typeparamref name="TResult"/>, such as
    /// <see cref="object"/>, the transaction is aborted without committing any of its writes and the returned task faults
    /// with that <see cref="ArgumentException"/>, on both platforms. The code after the first <c>await</c> of such an update
    /// function still runs, outside the transaction: its writes are silently discarded, and an exception it throws is
    /// never observed.
    /// </para>
    /// <para>
    /// Only <see cref="Task"/> (including <see cref="Task{TResult}"/>), <see cref="ValueTask"/> and
    /// <see cref="ValueTask{TResult}"/> are detected. A custom task-like type, which an <c>async</c> lambda returns only
    /// for an explicit <typeparamref name="TResult"/>, and an awaitable such as
    /// <see cref="System.Runtime.CompilerServices.ConfiguredTaskAwaitable"/> aren't, so don't return those from
    /// <paramref name="updateFunc"/> either.
    /// </para>
    /// <para>
    /// The result is kept in .NET and never needs to be a Firestore value. A lazily evaluated result, such as a LINQ query
    /// over transactional reads, is enumerated only after the transaction has finished, as with the native SDKs, so
    /// materialize it inside <paramref name="updateFunc"/>, for example with <c>ToList()</c>, if it depends on the
    /// transaction.
    /// </para>
    /// </remarks>
    /// <param name="updateFunc">The func to execute within the transaction context. It must be synchronous.</param>
    /// <typeparam name="TResult">The type of the result returned by updateFunc.</typeparam>
    /// <returns>
    /// A task whose result is the value returned by the final, committed call of <paramref name="updateFunc"/>, as-is: the
    /// same instance, not a converted copy.
    /// </returns>
    Task<TResult?> RunTransactionAsync<TResult>(Func<ITransaction, TResult> updateFunc);

    /// <summary>
    /// Creates a write batch, used for performing multiple writes as a single atomic operation.
    /// </summary>
    /// <returns></returns>
    IWriteBatch CreateBatch();

    /// <summary>
    /// Waits until all currently pending writes for the active user have been acknowledged by the backend.
    ///
    /// The returned Task completes immediately if there are no outstanding writes. Otherwise, the Task waits for all previously issued
    /// writes (including those written in a previous app session), but it does not wait for writes that were added after the method is called.
    /// If you wish to wait for additional writes, you have to call <c>WaitForPendingWritesAsync()</c> again.
    ///
    /// Any outstanding <c>WaitForPendingWritesAsync()</c> Tasks are cancelled during user changes.
    /// </summary>
    /// <returns></returns>
    Task WaitForPendingWritesAsync();

    /// <summary>
    /// Disables network access for this instance. While the network is disabled, any snapshot listeners or get() calls will
    /// return results from cache, and any write operations will be queued until network usage is re-enabled via a call to enableNetwork
    /// </summary>
    /// <returns></returns>
    Task DisableNetworkAsync();

    /// <summary>
    /// Re-enables network usage for this instance after a prior call to <c>DisableNetworkAsync</c>.
    /// </summary>
    /// <returns></returns>
    Task EnableNetworkAsync();

    /// <summary>
    /// Clears the persistent storage, including pending writes and cached documents.
    ///
    /// Must be called while the <c>IFirebaseFirestore</c> instance is not started (after the app is shutdown or when the app is first initialized).
    /// On startup, this method must be called before other methods (other than setting <c>FirestoreSettings</c>). If the <c>IFirebaseFirestore</c>
    /// instance is still running, the Task will fail with an error code of FAILED_PRECONDITION.
    ///
    /// Note: <c>ClearPersistenceAsync()</c> is primarily intended to help write reliable tests that use Cloud Firestore. It uses an efficient
    /// mechanism for dropping existing data but does not attempt to securely overwrite or otherwise make cached data unrecoverable. For
    /// applications that are sensitive to the disclosure of cached data in between user sessions, we strongly recommend not enabling
    /// persistence at all.
    /// </summary>
    /// <returns></returns>
    Task ClearPersistenceAsync();

    /// <summary>
    /// Terminates this <c>IFirebaseFirestore</c> instance.
    /// 
    /// Only <see cref="ClearPersistenceAsync"/> is supported on the terminated native instance.
    /// On Android, calls such as <c>GetDocumentSnapshotAsync</c> on existing references can fail with
    /// <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseFirestoreException"/> whose
    /// <c>InnerException</c> is the native <c>Java.Lang.IllegalStateException</c>.
    /// On iOS, other operations can raise an Objective-C exception.
    /// See <see cref="Restart"/> to obtain and configure a fresh native instance.
    ///
    /// <c>TerminateAsync()</c> does not cancel any pending writes and any tasks that are awaiting a response from the server will not be resolved.
    /// The next time you start this instance, it will resume attempting to send these writes to the server.
    /// 
    /// Note: Under normal circumstances, calling <c>TerminateAsync()</c> is not required. This method is useful only when you want to force this instance
    /// to release all of its resources or in combination with <c>ClearPersistenceAsync()</c> to ensure that all local state is destroyed between test runs.
    /// </summary>
    /// <returns></returns>
    Task TerminateAsync();

    /// <summary>
    /// After <see cref="TerminateAsync"/>, switches this wrapper to a new native instance.
    /// Reapply any custom <see cref="Settings"/> and call <see cref="UseEmulator"/> again if applicable
    /// before using it. Obtain new document, collection and query references.
    /// </summary>
    void Restart();

    /// <summary>
    /// Modifies this FirebaseDatabase instance to communicate with the Cloud Firestore emulator.
    /// Note: Call this method before using the instance to do any database operations.
    /// </summary>
    /// <param name="host">The emulator host (for example, 10.0.2.2 on android and localhost on iOS)</param>
    /// <param name="port">The emulator port (for example, 8080)</param>
    void UseEmulator(string host, int port);

    /// <summary>
    /// Custom settings used to configure this <c>IFirebaseFirestore</c> object.
    /// </summary>
    FirestoreSettings Settings { get; set; }
}