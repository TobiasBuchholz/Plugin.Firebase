using Android.Gms.Extensions;
using Android.Runtime;
using Firebase.Firestore;
using Plugin.Firebase.Core;
using Plugin.Firebase.Firestore.Platforms.Android.Extensions;
using Exception = System.Exception;

namespace Plugin.Firebase.Firestore.Platforms.Android;

public class QueryWrapper : IQuery
{
    private readonly Query _wrapped;

    public QueryWrapper(Query query)
    {
        _wrapped = query;
    }

    public IQuery WhereEqualsTo(string field, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereEqualTo(field, value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereEqualsTo(FieldPath path, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereEqualTo(path.ToNative(), value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereGreaterThan(string field, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereGreaterThan(field, value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereGreaterThan(FieldPath path, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereGreaterThan(path.ToNative(), value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereLessThan(string field, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereLessThan(field, value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereLessThan(FieldPath path, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereLessThan(path.ToNative(), value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereGreaterThanOrEqualsTo(string field, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereGreaterThanOrEqualTo(field, value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereGreaterThanOrEqualsTo(FieldPath path, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereGreaterThanOrEqualTo(path.ToNative(), value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereLessThanOrEqualsTo(string field, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereLessThanOrEqualTo(field, value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereLessThanOrEqualsTo(FieldPath path, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereLessThanOrEqualTo(path.ToNative(), value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereArrayContains(string field, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereArrayContains(field, value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereArrayContains(FieldPath path, object? value)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereArrayContains(path.ToNative(), value.ToJavaObject()).ToAbstract());
    }

    public IQuery WhereArrayContainsAny(string field, object?[] values)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereArrayContainsAny(field, values.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery WhereArrayContainsAny(FieldPath path, object?[] values)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereArrayContainsAny(path.ToNative(), values.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery WhereFieldIn(string field, object?[] values)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereIn(field, values.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery WhereFieldIn(FieldPath path, object?[] values)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.WhereIn(path.ToNative(), values.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery OrderBy(string field, bool descending = false)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.OrderBy(field, descending ? Query.Direction.Descending : Query.Direction.Ascending).ToAbstract());
    }

    public IQuery OrderBy(FieldPath path, bool @descending = false)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.OrderBy(path.ToNative(), descending ? Query.Direction.Descending : Query.Direction.Ascending).ToAbstract());
    }

    public IQuery StartingAt(object?[] fieldValues)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.StartAt(fieldValues.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery StartingAt(IDocumentSnapshot snapshot)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.StartAt(snapshot.ToNative()).ToAbstract());
    }

    public IQuery StartingAfter(params object?[] fieldValues)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.StartAfter(fieldValues.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery StartingAfter(IDocumentSnapshot snapshot)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.StartAfter(snapshot.ToNative()).ToAbstract());
    }

    public IQuery EndingAt(object?[] fieldValues)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.EndAt(fieldValues.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery EndingAt(IDocumentSnapshot snapshot)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.EndAt(snapshot.ToNative()).ToAbstract());
    }

    public IQuery EndingBefore(params object?[] fieldValues)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.EndBefore(fieldValues.Select(x => x.ToJavaObject()).ToArray()).ToAbstract());
    }

    public IQuery EndingBefore(IDocumentSnapshot snapshot)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.EndBefore(snapshot.ToNative()).ToAbstract());
    }

    public IQuery LimitedTo(int limit)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.Limit(limit).ToAbstract());
    }

    public IQuery LimitedToLast(int limit)
    {
        return FirestoreExceptionFactory.WrapCall(() => _wrapped.LimitToLast(limit).ToAbstract());
    }

    public async Task<IQuerySnapshot<T>> GetDocumentsAsync<T>(Source source = Source.Default)
    {
        var querySnapshot = await FirestoreExceptionFactory.Wrap(() => _wrapped.Get(source.ToNative()).AsAsync<QuerySnapshot>());
        return new QuerySnapshotWrapper<T>(querySnapshot);
    }

    public IDisposable AddSnapshotListener<T>(Action<IQuerySnapshot<T>> onChanged, Action<Exception>? onError = null, bool includeMetaDataChanges = false)
    {
        if(onChanged is null) {
            throw new ArgumentNullException(nameof(onChanged));
        }

        var registration = FirestoreExceptionFactory.WrapCall(() => _wrapped
            .AddSnapshotListener(includeMetaDataChanges ? MetadataChanges.Include : MetadataChanges.Exclude, new EventListener(
                x => onChanged(new QuerySnapshotWrapper<T>(x.JavaCast<QuerySnapshot>())),
                e => onError?.Invoke(FirestoreExceptionFactory.Create(e)))));
        return new DisposableWithAction(registration.Remove);
    }
}