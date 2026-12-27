namespace Plugin.Firebase.Firestore;

/// <summary>
/// A <c>IDocumentSnapshot</c> object contains data read from a document in your Firestore database. The data can be extracted with the data
/// property. For a <c>IDocumentSnapshot</c> object that points to a non-existing document, the data property returns the default value of
/// <typeparamref name="T"/>: null for a reference type or a nullable value type, and otherwise the type's default, such as <c>0</c> for
/// <see cref="int"/> or a struct with default fields. With a reference type, null therefore means that the document doesn't exist. With a
/// value type that isn't nullable, a non-existing document can't be told from one that holds default values.
/// </summary>
/// <typeparam name="T">The type of the document item.</typeparam>
public interface IDocumentSnapshot<out T> : IDocumentSnapshot
{
    /// <summary>
    /// Retrieves all fields in the document as the given generic type. Returns the default value of <typeparamref name="T"/> if the
    /// document doesn't exist: null for a reference type or a nullable value type, and otherwise the type's default, such as
    /// <c>0</c> for <see cref="int"/> or a struct with default fields.
    /// </summary>
    /// <remarks>
    /// The document is converted to <typeparamref name="T"/> the first time this property is read. When
    /// <typeparamref name="T"/> is a reference type, later reads of the same snapshot return that instance, so changes made
    /// to it stay visible through this snapshot. They are not written to Firestore. When <typeparamref name="T"/> is a value
    /// type, each read returns a copy of the converted value. A failed conversion isn't kept, so the next read converts
    /// again.
    /// </remarks>
    /// <exception cref="InvalidCastException">
    /// The document exists and <typeparamref name="T"/> isn't <see cref="object"/>, a dictionary or a model, or a
    /// stored value doesn't match the type it is read into. A struct, or a class that can be enumerated, is a model
    /// when it implements <see cref="IFirestoreObject"/> or has properties with the Firestore attributes. The same
    /// holds for a map read into a property. A stored null read into a property of a non-nullable value type also
    /// throws, except for <see cref="DateTime"/> and <see cref="DateTimeOffset"/>, which get their default value.
    /// </exception>
    T? Data { get; }

    /// <summary>
    /// Metadata about this snapshot concerning its source and if it has local modifications.
    /// </summary>
    ISnapshotMetadata Metadata { get; }

    /// <summary>
    /// A <c>IDocumentReference</c> object to the document location.
    /// </summary>
    IDocumentReference Reference { get; }
}

/// <summary>
/// Base interface for document snapshots.
/// </summary>
public interface IDocumentSnapshot { }