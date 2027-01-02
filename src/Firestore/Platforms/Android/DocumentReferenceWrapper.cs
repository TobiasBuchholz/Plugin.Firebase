using Android.Gms.Extensions;
using Android.Runtime;
using Firebase.Firestore;
using Java.Lang;
using Plugin.Firebase.Core;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Core.Platforms.Android;
using Plugin.Firebase.Firestore.Platforms.Android.Extensions;
using Exception = System.Exception;
using Task = System.Threading.Tasks.Task;

namespace Plugin.Firebase.Firestore.Platforms.Android;

public sealed class DocumentReferenceWrapper : IDocumentReference
{
    public DocumentReferenceWrapper(DocumentReference reference)
    {
        Wrapped = reference;
    }

    public async Task SetDataAsync(object data, SetOptions? options = null)
    {
        if(options == null) {
            await FirestoreExceptionFactory.Wrap(() => Wrapped.Set(data.ToHashMap()).AsAsync());
        } else {
            await FirestoreExceptionFactory.Wrap(() => Wrapped.Set(data.ToHashMap(), options.ToNative()).AsAsync());
        }
    }

    public async Task SetDataAsync(Dictionary<object, object?> data, SetOptions? options = null)
    {
        if(options == null) {
            await FirestoreExceptionFactory.Wrap(() => Wrapped.Set(data.ToHashMap()).AsAsync());
        } else {
            await FirestoreExceptionFactory.Wrap(() => Wrapped.Set(data.ToHashMap(), options.ToNative()).AsAsync());
        }
    }

    public async Task SetDataAsync(params (object, object?)[] data)
    {
        await SetDataAsync(data.ToDictionary(x => x.Item1, x => x.Item2));
    }

    public async Task SetDataAsync(SetOptions options, params (object, object?)[] data)
    {
        await SetDataAsync(data.ToDictionary(x => x.Item1, x => x.Item2), options);
    }

    public async Task UpdateDataAsync(Dictionary<object, object?> data)
    {
        await FirestoreExceptionFactory.Wrap(() => data.ToFieldPathUpdate() is var (fieldPath, value, moreFieldsAndValues)
            ? Wrapped.Update(fieldPath, value, moreFieldsAndValues).AsAsync()
            : Wrapped.Update(data.ToJavaObjectDictionary()).AsAsync());
    }

    public async Task UpdateDataAsync(params (string, object?)[] data)
    {
        await FirestoreExceptionFactory.Wrap(() => Wrapped.Update(data.ToJavaObjectDictionary()).AsAsync());
    }

    public async Task DeleteDocumentAsync()
    {
        await FirestoreExceptionFactory.Wrap(() => Wrapped.Delete().AsAsync());
    }

    public Task<IDocumentSnapshot<T>> GetDocumentSnapshotAsync<T>(Source source = Source.Default)
    {
        return FirestoreExceptionFactory.Wrap(() => GetSnapshotAsync<T>(source));
    }

    private Task<IDocumentSnapshot<T>> GetSnapshotAsync<T>(Source source)
    {
        var tcs = new TaskCompletionSource<IDocumentSnapshot<T>>();
        Wrapped
            .Get(source.ToNative())
            .AddOnCompleteListener(new OnCompleteListener(task => {
                if(task.IsSuccessful) {
                    var snapshot = task.GetResult(Class.FromType(typeof(DocumentSnapshot)))?.JavaCast<DocumentSnapshot>();
                    if(snapshot is not null) {
                        tcs.SetResult(snapshot.ToAbstract<T>());
                    } else {
                        tcs.SetException(new FirebaseException("Unknown error"));
                    }
                } else if(task.Exception is not null) {
                    tcs.SetException(task.Exception);
                } else {
                    tcs.SetException(new FirebaseException("Unknown error"));
                }
            }));
        return tcs.Task;
    }

    public IDisposable AddSnapshotListener<T>(
        Action<IDocumentSnapshot<T>> onChanged,
        Action<Exception>? onError = null,
        bool includeMetaDataChanges = false)
    {
        if(onChanged is null) {
            throw new ArgumentNullException(nameof(onChanged));
        }

        var registration = FirestoreExceptionFactory.WrapCall(() => Wrapped
            .AddSnapshotListener(includeMetaDataChanges ? MetadataChanges.Include : MetadataChanges.Exclude, new EventListener(
                x => onChanged(x.JavaCast<DocumentSnapshot>().ToAbstract<T>()),
                e => onError?.Invoke(FirestoreExceptionFactory.Create(e)))));
        return new DisposableWithAction(registration.Remove);
    }

    public ICollectionReference GetCollection(string collectionPath)
    {
        return FirestoreExceptionFactory.WrapCall(() => Wrapped.Collection(collectionPath).ToAbstract());
    }

    public string Id => Wrapped.Id;
    public string Path => Wrapped.Path;
    public ICollectionReference? Parent => Wrapped.Parent == null ? null : new CollectionReferenceWrapper(Wrapped.Parent);
    public DocumentReference Wrapped { get; }
}