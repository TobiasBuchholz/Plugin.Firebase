using Firebase.Firestore;
using Plugin.Firebase.Firestore.Platforms.Android.Extensions;

namespace Plugin.Firebase.Firestore.Platforms.Android;

public sealed class TransactionWrapper : ITransaction
{
    private readonly Transaction _wrapped;

    public TransactionWrapper(Transaction wrapped)
    {
        _wrapped = wrapped;
    }

    public override string ToString()
    {
        return _wrapped?.ToString() ?? "null";
    }

    public IDocumentSnapshot<T>? GetDocument<T>(IDocumentReference document)
    {
        // TransactionFunction unwraps a FirebaseFirestoreException again so the transaction runner's retry rules still apply.
        var snapshot = FirestoreExceptionFactory.WrapCall(() => _wrapped.Get(document.ToNative()));
        return snapshot?.ToAbstract<T>();
    }

    public ITransaction SetData(IDocumentReference document, object data, SetOptions? options = null)
    {
        return FirestoreExceptionFactory.WrapCall(() => options == null
            ? _wrapped.Set(document.ToNative(), data.ToHashMap()).ToAbstract()
            : _wrapped.Set(document.ToNative(), data.ToHashMap(), options.ToNative()).ToAbstract());
    }

    public ITransaction SetData(IDocumentReference document, Dictionary<object, object?> data, SetOptions? options = null)
    {
        return FirestoreExceptionFactory.WrapCall(() => options == null
            ? _wrapped.Set(document.ToNative(), data.ToHashMap()).ToAbstract()
            : _wrapped.Set(document.ToNative(), data.ToHashMap(), options.ToNative()).ToAbstract());
    }

    public ITransaction SetData(IDocumentReference document, params (object, object?)[] data)
    {
        return SetData(document, data.ToDictionary(x => x.Item1, x => x.Item2));
    }

    public ITransaction SetData(IDocumentReference document, SetOptions options, params (object, object?)[] data)
    {
        return SetData(document, data.ToDictionary(x => x.Item1, x => x.Item2), options);
    }

    public ITransaction UpdateData(IDocumentReference document, Dictionary<object, object?> data)
    {
        return FirestoreExceptionFactory.WrapCall(() => data.ToFieldPathUpdate() is var (fieldPath, value, moreFieldsAndValues)
            ? _wrapped.Update(document.ToNative(), fieldPath, value, moreFieldsAndValues).ToAbstract()
            : _wrapped.Update(document.ToNative(), data.ToJavaObjectDictionary()).ToAbstract());
    }

    public ITransaction UpdateData(IDocumentReference document, params (string, object?)[] data)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.Update(document.ToNative(), data.ToJavaObjectDictionary()).ToAbstract());
    }

    public ITransaction DeleteDocument(IDocumentReference document)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.Delete(document.ToNative()).ToAbstract());
    }
}