namespace Plugin.Firebase.Firestore;

/// <summary>
/// A <c>IDocumentReference</c> object refers to a document location in a Firestore database and can be used to write, read, or listen to
/// the location. The document at the referenced location may or may not exist. A <c>IDocumentReference</c> object can also be used to create
/// a FIRCollectionReference to a subcollection.
/// </summary>
public interface IDocumentReference
{
    /// <summary>
    /// Writes to the document referred to by this <c>IDocumentReference</c>. If the document does not yet exist, it will be created. If you
    /// pass <c>SetOptions</c>, the provided data can be merged into an existing document.
    /// </summary>
    /// <param name="data">The data to write to the document.</param>
    /// <param name="options">An object to configure the set behavior.</param>
    /// <exception cref="ArgumentException">A key of a map in the data isn't a string.</exception>
    Task SetDataAsync(object data, SetOptions? options = null);

    /// <summary>
    /// Writes to the document referred to by this <c>IDocumentReference</c>. If the document does not yet exist, it will be created. If you
    /// pass <c>SetOptions</c>, the provided data can be merged into an existing document.
    /// </summary>
    /// <param name="data">
    /// The data to write to the document. Keys are string field names and aren't split on dots. <see cref="FieldPath"/> keys are only
    /// supported by updates.
    /// </param>
    /// <param name="options">An object to configure the set behavior.</param>
    /// <exception cref="ArgumentException">A key, also of a nested map, isn't a string.</exception>
    Task SetDataAsync(Dictionary<object, object?> data, SetOptions? options = null);

    /// <summary>
    /// Writes to the document referred to by this <c>IDocumentReference</c>. If the document does not yet exist, it will be created. If you
    /// pass <c>SetOptions</c>, the provided data can be merged into an existing document.
    /// </summary>
    /// <param name="data">The data to write to the document.</param>
    /// <exception cref="ArgumentException">A key, also of a nested map, isn't a string.</exception>
    Task SetDataAsync(params (object, object?)[] data);

    /// <summary>
    /// Writes to the document referred to by this <c>IDocumentReference</c>. If the document does not yet exist, it will be created. If you
    /// pass <c>SetOptions</c>, the provided data can be merged into an existing document.
    /// </summary>
    /// <param name="options">An object to configure the set behavior.</param>
    /// <param name="data">The data to write to the document.</param>
    /// <exception cref="ArgumentException">A key, also of a nested map, isn't a string.</exception>
    Task SetDataAsync(SetOptions options, params (object, object?)[] data);

    /// <summary>
    /// Updates fields in the document referred to by this <c>IDocumentReference</c> object. If the document does not exist, the update fails.
    /// </summary>
    /// <param name="data">
    /// The fields to update. A string key is a path that is split on dots. A <see cref="FieldPath"/> key takes each field name literally,
    /// so it can address a field whose name contains a dot. Both kinds of keys can be mixed.
    /// Maps inside the values only take string keys.
    /// </param>
    /// <exception cref="ArgumentException">
    /// A top-level key is neither a string nor a <see cref="FieldPath"/>, or a key of a nested map isn't a string.
    /// </exception>
    Task UpdateDataAsync(Dictionary<object, object?> data);

    /// <summary>
    /// Updates fields in the document referred to by this <c>IDocumentReference</c> object. If the document does not exist, the update fails.
    /// </summary>
    /// <param name="data">The data to write to the document.</param>
    Task UpdateDataAsync(params (string, object?)[] data);

    /// <summary>
    /// Deletes the document referred to by this <c>IDocumentReference</c>.
    /// </summary>
    Task DeleteDocumentAsync();

    /// <summary>
    /// Reads the document referenced by this <c>IDocumentReference</c>. This method attempts to provide up-to-date data when possible by
    /// waiting for data from the server, but it may return cached data or fail if you are offline and the server cannot be reached.
    /// </summary>
    /// <param name="source">A value to configure the get behavior.</param>
    /// <typeparam name="T">The type of the document item.</typeparam>
    Task<IDocumentSnapshot<T>> GetDocumentSnapshotAsync<T>(Source source = Source.Default);

    /// <summary>
    /// Attaches a listener for <c>IDocumentSnapshot</c> events.
    /// </summary>
    /// <param name="onChanged">Gets invoked when the document changed.</param>
    /// <param name="onError">
    /// Gets invoked with a <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseFirestoreException"/> when the
    /// native listener reports an error.
    /// </param>
    /// <param name="includeMetaDataChanges">
    /// Whether metadata-only changes (i.e. only <c>IDocumentSnapshot.Metadata</c> changed) should trigger snapshot events.
    /// </param>
    /// <typeparam name="T">The type of the document item.</typeparam>
    IDisposable AddSnapshotListener<T>(Action<IDocumentSnapshot<T>> onChanged, Action<Exception>? onError = null, bool includeMetaDataChanges = false);

    /// <summary>
    /// Gets a <c>ICollectionReference</c> object referring to the collection at the specified path within this <c>IDocumentReference</c>.
    /// </summary>
    /// <param name="collectionPath">The slash-separated path of the collection for which to get a <c>ICollectionReference</c>.</param>
    /// <returns></returns>
    ICollectionReference GetCollection(string collectionPath);

    /// <summary>
    /// The ID of the document referred to.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// A string representing the path of the referenced document (relative to the root of the database).
    /// </summary>
    string Path { get; }

    /// <summary>
    /// A reference to the collection to which this <c>IDocumentReference</c> belongs.
    /// </summary>
    ICollectionReference? Parent { get; }
}