using Android.Gms.Extensions;
using Firebase.Firestore;
using Plugin.Firebase.Firestore.Platforms.Android.Extensions;

namespace Plugin.Firebase.Firestore.Platforms.Android;

public sealed class CollectionReferenceWrapper : QueryWrapper, ICollectionReference
{
    private readonly CollectionReference _wrapped;

    public CollectionReferenceWrapper(CollectionReference reference)
        : base(reference)
    {
        _wrapped = reference;
    }

    public IDocumentReference GetDocument(string documentPath)
    {
        return FirestoreExceptionFactory.WrapCall(() => new DocumentReferenceWrapper(_wrapped.Document(documentPath)));
    }

    public IDocumentReference CreateDocument()
    {
        return FirestoreExceptionFactory.WrapCall(() => new DocumentReferenceWrapper(_wrapped.Document()));
    }

    public async Task<IDocumentReference> AddDocumentAsync(object data)
    {
        var documentReference = await FirestoreExceptionFactory.Wrap(() => _wrapped.Add(data.ToHashMap()).AsAsync<DocumentReference>());
        return new DocumentReferenceWrapper(documentReference);
    }

    public IDocumentReference? Parent => _wrapped.Parent?.ToAbstract();
}
