namespace Plugin.Firebase.Storage;

/// <summary>
/// FirebaseStorage is a service that supports uploading and downloading binary objects, such as images, videos, and other files to
/// Google Cloud Storage.
/// </summary>
public interface IFirebaseStorage : IDisposable
{
    /// <summary>
    /// Creates a new <c>IStorageReference</c> initialized at the root Firebase Storage location. 
    /// </summary>
    /// <returns></returns>
    IStorageReference GetRootReference();

    /// <summary>
    /// Creates a reference from a Storage URL for this bucket.
    /// </summary>
    /// <param name="url">
    /// A gs:// or http[s]:// URL used to initialize the reference. For example, you can pass in a download URL retrieved from
    /// <c>GetDownloadUrlAsync()</c>. Validate external URLs before calling. On iOS an invalid URL or a bucket
    /// mismatch terminates the process without a catchable managed exception. Android throws a
    /// <c>Java.Lang.IllegalArgumentException</c>.
    /// </param>
    IStorageReference GetReferenceFromUrl(string url);

    /// <summary>
    /// Creates a new <c>IStorageReference</c> initialized with a child Firebase Storage location.
    /// </summary>
    /// <param name="path">A relative path from the root to initialize the reference with, for instance "path/to/object"</param>
    /// <returns></returns>
    IStorageReference GetReferenceFromPath(string path);

    /// <summary>
    /// Modifies this FirebaseStorage instance to communicate with the Cloud Storage for Firebase emulator.
    /// Note: Call this method before using the instance to do any storage operations.
    /// </summary>
    /// <param name="host">The emulator host (for example, 10.0.2.2 on android and localhost on iOS)</param>
    /// <param name="port">The emulator port (for example, 9199)</param>
    void UseEmulator(string host, int port);
}
