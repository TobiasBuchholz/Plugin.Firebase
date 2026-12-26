using Firebase.CloudFirestore;
using Plugin.Firebase.Firestore.Platforms.iOS.Extensions;
using NativeFieldPath = Firebase.CloudFirestore.FieldPath;

namespace Plugin.Firebase.Firestore.Platforms.iOS;

/// <summary>
/// Wraps a native iOS Firestore write batch.
/// </summary>
public sealed class WriteBatchWrapper : IWriteBatch
{
    private readonly WriteBatch _wrapped;

    /// <summary>
    /// Initializes a new instance of the <see cref="WriteBatchWrapper"/> class.
    /// </summary>
    /// <param name="writeBatch">The native iOS write batch to wrap.</param>
    public WriteBatchWrapper(WriteBatch writeBatch)
    {
        _wrapped = writeBatch;
    }

    /// <inheritdoc/>
    public override string? ToString()
    {
        return _wrapped.ToString();
    }

    /// <inheritdoc/>
    public IWriteBatch SetData(IDocumentReference document, object data, SetOptions? options = null)
    {
        return SetData(document, data.ToDictionary(), options);
    }

    /// <inheritdoc/>
    public IWriteBatch SetData(
        IDocumentReference document,
        Dictionary<object, object?> data,
        SetOptions? options = null
    )
    {
        var nativeData = data.ToNSObjectDictionary();
        if(options == null) {
            return _wrapped.SetData(nativeData, document.ToNative()).ToAbstract();
        }

        switch(options.Type) {
            case SetOptions.TypeMerge:
                return _wrapped.SetData(nativeData, document.ToNative(), true).ToAbstract();
            case SetOptions.TypeMergeFieldPaths:
                return _wrapped
                    .SetData(
                        nativeData,
                        document.ToNative(),
                        options.FieldPaths?.Select(x => new NativeFieldPath(x.ToArray())).ToArray() ?? []
                    )
                    .ToAbstract();
            case SetOptions.TypeMergeFields:
                return _wrapped
                    .SetData(nativeData, document.ToNative(), options.Fields?.ToArray() ?? [])
                    .ToAbstract();
            default:
                throw new ArgumentException($"SetOptions type {options.Type} is not supported.");
        }
    }

    /// <inheritdoc/>
    public IWriteBatch SetData(IDocumentReference document, params (object, object?)[] data)
    {
        return SetData(document, data.ToDictionary(x => x.Item1, x => x.Item2));
    }

    /// <inheritdoc/>
    public IWriteBatch SetData(
        IDocumentReference document,
        SetOptions options,
        params (object, object?)[] data
    )
    {
        return SetData(document, data.ToDictionary(x => x.Item1, x => x.Item2), options);
    }

    /// <inheritdoc/>
    public IWriteBatch UpdateData(IDocumentReference document, Dictionary<object, object?> data)
    {
        return _wrapped.UpdateData(data.ToNSObjectUpdateDictionary(), document.ToNative()).ToAbstract();
    }

    /// <inheritdoc/>
    public IWriteBatch UpdateData(IDocumentReference document, params (string, object?)[] data)
    {
        return _wrapped.UpdateData(data.ToNSObjectDictionary(), document.ToNative()).ToAbstract();
    }

    /// <inheritdoc/>
    public IWriteBatch DeleteDocument(IDocumentReference document)
    {
        return _wrapped.DeleteDocument(document.ToNative()).ToAbstract();
    }

    /// <inheritdoc/>
    public Task CommitAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => _wrapped.CommitAsync());
    }

    /// <inheritdoc/>
    public void CommitLocal()
    {
        _wrapped.Commit();
    }
}
