using Firebase.CloudFirestore;
using Plugin.Firebase.Core;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Firestore.Platforms.iOS.Extensions;
using NativeFieldPath = Firebase.CloudFirestore.FieldPath;

namespace Plugin.Firebase.Firestore.Platforms.iOS;

/// <summary>
/// Wraps a native iOS Firestore document reference.
/// </summary>
public sealed class DocumentReferenceWrapper : IDocumentReference
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentReferenceWrapper"/> class.
    /// </summary>
    /// <param name="reference">The native iOS document reference to wrap.</param>
    public DocumentReferenceWrapper(DocumentReference reference)
    {
        Wrapped = reference;
    }

    /// <inheritdoc/>
    public Task SetDataAsync(object data, SetOptions? options = null)
    {
        return SetDataAsync(data.ToDictionary(), options);
    }

    /// <inheritdoc/>
    public Task SetDataAsync(Dictionary<object, object?> data, SetOptions? options = null)
    {
        var nsData = data.ToNSObjectDictionary();
        if(options == null) {
            return FirestoreExceptionFactory.Wrap(() => Wrapped.SetDataAsync(nsData));
        }
        switch(options.Type) {
            case SetOptions.TypeMerge:
                return FirestoreExceptionFactory.Wrap(() => Wrapped.SetDataAsync(nsData, true));
            case SetOptions.TypeMergeFieldPaths:
                var fieldPaths = options.FieldPaths?.Select(x => new NativeFieldPath(x.ToArray())).ToArray() ?? [];
                return FirestoreExceptionFactory.Wrap(() => Wrapped.SetDataAsync(nsData, fieldPaths));
            case SetOptions.TypeMergeFields:
                var fields = options.Fields?.ToArray() ?? [];
                return FirestoreExceptionFactory.Wrap(() => Wrapped.SetDataAsync(nsData, fields));
            default:
                throw new ArgumentException($"SetOptions type {options.Type} is not supported.");
        }
    }

    /// <inheritdoc/>
    public Task SetDataAsync(params (object, object?)[] data)
    {
        return SetDataAsync(data.ToDictionary(x => x.Item1, x => x.Item2), null);
    }

    /// <inheritdoc/>
    public Task SetDataAsync(SetOptions options, params (object, object?)[] data)
    {
        return SetDataAsync(data.ToDictionary(x => x.Item1, x => x.Item2), options);
    }

    /// <inheritdoc/>
    public Task UpdateDataAsync(Dictionary<object, object?> data)
    {
        var nsData = data.ToNSObjectUpdateDictionary();
        return FirestoreExceptionFactory.Wrap(() => Wrapped.UpdateDataAsync(nsData));
    }

    /// <inheritdoc/>
    public Task UpdateDataAsync(params (string, object?)[] data)
    {
        var nsData = data.ToNSObjectDictionary();
        return FirestoreExceptionFactory.Wrap(() => Wrapped.UpdateDataAsync(nsData));
    }

    /// <inheritdoc/>
    public Task DeleteDocumentAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => Wrapped.DeleteDocumentAsync());
    }

    /// <inheritdoc/>
    public Task<IDocumentSnapshot<T>> GetDocumentSnapshotAsync<T>(Source source = Source.Default)
    {
        var tcs = new TaskCompletionSource<IDocumentSnapshot<T>>();
        Wrapped.GetDocument(
            source.ToNative(),
            (snapshot, error) => {
                if(snapshot is not null) {
                    tcs.SetResult(snapshot.ToAbstract<T>());
                } else if(error is not null) {
                    tcs.SetException(FirestoreExceptionFactory.Create(error));
                } else {
                    tcs.SetException(new FirebaseException("Unknown error"));
                }
            }
        );
        return tcs.Task;
    }

    /// <inheritdoc/>
    public IDisposable AddSnapshotListener<T>(
        Action<IDocumentSnapshot<T>> onChanged,
        Action<Exception>? onError = null,
        bool includeMetaDataChanges = false
    )
    {
        if(onChanged is null) {
            throw new ArgumentNullException(nameof(onChanged));
        }

        var registration = Wrapped.AddSnapshotListener(
            includeMetaDataChanges,
            (snapshot, error) => {
                if(snapshot is not null) {
                    onChanged(snapshot.ToAbstract<T>());
                }
                if(error is not null) {
                    onError?.Invoke(FirestoreExceptionFactory.Create(error));
                }
            }
        );
        return new DisposableWithAction(registration.Remove);
    }

    /// <inheritdoc/>
    public ICollectionReference GetCollection(string collectionPath)
    {
        return Wrapped.GetCollection(collectionPath).ToAbstract();
    }

    /// <inheritdoc/>
    public string Id => Wrapped.Id;

    /// <inheritdoc/>
    public string Path => Wrapped.Path;

    /// <inheritdoc/>
    public ICollectionReference? Parent =>
        Wrapped.Parent == null ? null : new CollectionReferenceWrapper(Wrapped.Parent);

    /// <summary>
    /// Gets the underlying native iOS document reference.
    /// </summary>
    public DocumentReference Wrapped { get; }
}
