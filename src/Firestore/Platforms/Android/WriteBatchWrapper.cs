using Android.Gms.Extensions;
using Firebase.Firestore;
using Plugin.Firebase.Firestore.Platforms.Android.Extensions;

namespace Plugin.Firebase.Firestore.Platforms.Android;

public sealed class WriteBatchWrapper : IWriteBatch
{
    private readonly WriteBatch _wrapped;

    public WriteBatchWrapper(WriteBatch writeBatch)
    {
        _wrapped = writeBatch;
    }

    public override string ToString()
    {
        return _wrapped.ToString();
    }

    public IWriteBatch SetData(IDocumentReference document, object data, SetOptions? options = null)
    {
        return FirestoreExceptionFactory.WrapCall(() => options == null
            ? _wrapped.Set(document.ToNative(), data.ToHashMap()).ToAbstract()
            : _wrapped.Set(document.ToNative(), data.ToHashMap(), options.ToNative()).ToAbstract());
    }

    public IWriteBatch SetData(IDocumentReference document, Dictionary<object, object?> data, SetOptions? options = null)
    {
        return FirestoreExceptionFactory.WrapCall(() => options == null
            ? _wrapped.Set(document.ToNative(), data.ToHashMap()).ToAbstract()
            : _wrapped.Set(document.ToNative(), data.ToHashMap(), options.ToNative()).ToAbstract());
    }

    public IWriteBatch SetData(IDocumentReference document, params (object, object?)[] data)
    {
        return SetData(document, data.ToDictionary(x => x.Item1, x => x.Item2));
    }

    public IWriteBatch SetData(IDocumentReference document, SetOptions options, params (object, object?)[] data)
    {
        return SetData(document, data.ToDictionary(x => x.Item1, x => x.Item2), options);
    }

    public IWriteBatch UpdateData(IDocumentReference document, Dictionary<object, object?> data)
    {
        return FirestoreExceptionFactory.WrapCall(() => data.ToFieldPathUpdate() is var (fieldPath, value, moreFieldsAndValues)
            ? _wrapped.Update(document.ToNative(), fieldPath, value, moreFieldsAndValues).ToAbstract()
            : _wrapped.Update(document.ToNative(), data.ToJavaObjectDictionary()).ToAbstract());
    }

    public IWriteBatch UpdateData(IDocumentReference document, params (string, object?)[] data)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.Update(document.ToNative(), data.ToJavaObjectDictionary()).ToAbstract());
    }

    public IWriteBatch DeleteDocument(IDocumentReference document)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.Delete(document.ToNative()).ToAbstract());
    }

    public Task CommitAsync()
    {
        return FirestoreExceptionFactory.Wrap(() => _wrapped.Commit().AsAsync());
    }

    public void CommitLocal()
    {
        FirestoreExceptionFactory.WrapCall(() => { _wrapped.Commit(); });
    }
}