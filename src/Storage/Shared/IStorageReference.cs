namespace Plugin.Firebase.Storage;

/// <summary>
/// <c>IStorageReference</c> represents a reference to a Google Cloud Storage object. Developers can upload and download objects, as well
/// as get/set object metadata, and delete an object at the path.
/// </summary>
/// <remarks>
/// Every failure that the native Storage SDK reports as a Firebase exception (Android) or an <c>NSError</c> (iOS) surfaces
/// as a <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException"/> that keeps the native exception
/// as <see cref="Exception.InnerException"/> and passes the native error code through. That covers the tasks returned by
/// this interface, <see cref="IStorageTransferTask.AwaitAsync"/>, and <see cref="IStorageTaskSnapshot.Error"/>. Managed
/// exceptions propagate unchanged. Validation failures reported as an iOS <c>NSError</c> are wrapped,
/// including an invalid page size for <see cref="ListAsync"/>. On Android the SDK throws an unwrapped
/// <c>Java.Lang.IllegalArgumentException</c> for an invalid page size.
/// </remarks>
public interface IStorageReference
{
    /// <summary>
    /// Creates a new <c>IStorageReference</c> pointing to a child object of the current reference. path = foo child = bar newPath = foo/bar path
    /// = foo/bar child = baz newPath = foo/bar/baz. All leading and trailing slashes will be removed, and consecutive slashes will be compressed
    /// to single slashes. For example: child = /foo/bar newPath = foo/bar child = foo/bar/ newPath = foo/bar child = foo///bar newPath = foo/bar
    /// </summary>
    /// <param name="path">Path to append to the current path.</param>
    IStorageReference GetChild(string path);

    /// <summary>
    /// Uploads a byte array to firebase storage bucket.<br></br>
    /// CAUTION: Although this method returns an IStorageUploadTask, which has an AwaitAsync() method, the upload will start immediately on iOS
    /// </summary>
    IStorageTransferTask PutBytes(byte[] bytes, IStorageMetadata? metaData = null);

    /// <summary>
    /// Uploads a local file via its file path to firebase storage bucket.<br></br>
    /// CAUTION: Although this method returns an IStorageUploadTask, which has an AwaitAsync() method, the upload will start immediately on iOS
    /// </summary>
    /// <remarks>
    /// Both platforms hand the path to the native file upload API, which reads the file from disk instead of buffering it in memory.
    /// The platforms differ as follows:
    /// <list type="bullet">
    /// <item><description>
    /// File lifetime: iOS reads the file after this method returns and uses the original file as the upload body. Keep the file in place
    /// and unchanged, and keep any security-scoped access to it open, until <c>AwaitAsync()</c> completes. Android opens the file when
    /// this method is called.
    /// </description></item>
    /// <item><description>
    /// Content type: when <paramref name="metaData"/> has no <c>ContentType</c>, iOS infers it from the file extension (<c>photo.jpg</c>
    /// is stored as <c>image/jpeg</c>), while Android stores <c>application/octet-stream</c>. Set <c>ContentType</c> to get the same
    /// result on both platforms.
    /// </description></item>
    /// <item><description>
    /// Errors: a missing file or a directory is not thrown from this method; <c>AwaitAsync()</c> fails with a
    /// <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException"/> that keeps the native error as its
    /// inner exception.
    /// iOS only uploads regular files, so a symbolic link fails the same way; pass the link's target path instead.
    /// </description></item>
    /// <item><description>
    /// Background session: on physical iOS devices, the native SDK uses a background URL session and the system may
    /// defer uploads started while the app is in the background. The iOS simulator uses a foreground session.
    /// </description></item>
    /// </list>
    /// </remarks>
    /// <param name="filePath">The path of the regular file to upload.</param>
    /// <param name="metaData">Optional metadata to store with the uploaded object.</param>
    /// <exception cref="ArgumentException"><paramref name="filePath"/> is null or empty.</exception>
    IStorageTransferTask PutFile(string filePath, IStorageMetadata? metaData = null);

    /// <summary>
    /// Uploads a file via it's data stream to firebase storage bucket.<br></br>
    /// CAUTION: Although this method returns an IStorageUploadTask, which has an AwaitAsync() method, the upload will start immediately on iOS
    /// </summary>
    IStorageTransferTask PutStream(Stream stream, IStorageMetadata? metaData = null);

    /// <summary>
    /// Retrieves metadata associated with an object at the current path.
    /// </summary>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the request, for example because the object doesn't exist (error code <c>-13010</c>).
    /// </exception>
    Task<IStorageMetadata> GetMetadataAsync();

    /// <summary>
    /// Updates the metadata associated with an object at the current path.
    /// </summary>
    /// <remarks>
    /// Only fields that have a value are sent. A standard field (<c>CacheControl</c>, <c>ContentDisposition</c>, <c>ContentEncoding</c>,
    /// <c>ContentLanguage</c> or <c>ContentType</c>) that is <see langword="null"/> is omitted and keeps its stored value, so passing
    /// <see langword="null"/> cannot delete it.
    /// </remarks>
    /// <param name="metadata">An <c>IStorageMetaData</c> object with the metadata to update.</param>
    /// <returns></returns>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the request, for example because the object doesn't exist (error code <c>-13010</c>).
    /// </exception>
    Task<IStorageMetadata> UpdateMetadataAsync(IStorageMetadata metadata);

    /// <summary>
    /// Asynchronously retrieves a long lived download URL with a revocable token. This can be used to share the file with others, but can
    /// be revoked by a developer in the Firebase Console if desired.
    /// </summary>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the request, for example because the object doesn't exist (error code <c>-13010</c>).
    /// </exception>
    Task<string> GetDownloadUrlAsync();

    /// <summary>
    /// List up to maxResults items (files) and prefixes (folders) under this <c>IStorageReference</c>. “/” is treated as a path delimiter.
    /// Firebase Storage does not support unsupported object paths that end with “/” or contain two consecutive “/"s. All invalid objects
    /// in GCS will be filtered. <c>ListAsync(maxResults)</c> is only available for projects using Firebase Rules Version 2.
    /// </summary>
    /// <param name="maxResults">The maximum number of results to return in a single page. See the native page-size requirements for
    /// <see href="https://firebase.google.com/docs/reference/android/com/google/firebase/storage/StorageReference#list(int)">Android</see>
    /// and <see href="https://github.com/firebase/firebase-ios-sdk/blob/12.19.0/FirebaseStorage/Sources/StorageReference.swift#L387-L391">iOS</see>.</param>
    /// <remarks>
    /// A page size rejected by the SDK faults the task with an unwrapped <c>Java.Lang.IllegalArgumentException</c>
    /// on Android and a <c>CrossPlatformFirebaseStorageException</c> with code <c>-13050</c> on iOS.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// On Android, <paramref name="maxResults"/> cannot be represented as a 32-bit integer. The exception is thrown
    /// synchronously, before the native SDK is called.
    /// </exception>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the request.
    /// </exception>
    Task<IStorageListResult> ListAsync(long maxResults);

    /// <summary>
    /// List all items (files) and prefixes (folders) under this <c>IStorageReference</c>. This is a helper method for calling
    /// <c>ListAsync()</c> repeatedly until there are no more results. Consistency of the result is not guaranteed if objects
    /// are inserted or removed while this operation is executing. All results are buffered in memory. <c>ListAllAsync()</c> is
    /// only available for projects using Firebase Rules Version 2.
    /// </summary>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the request.
    /// </exception>
    Task<IStorageListResult> ListAllAsync();

    /// <summary>
    /// Asynchronously downloads the object at the <c>IStorageReference</c> to memory and returns it as a read-only stream.
    /// On both platforms the entire object is buffered in memory before the task completes, so memory usage grows with the
    /// object size. For downloading large files, <c>DownloadFile(destinationPath)</c> may be a better option.
    /// </summary>
    /// <param name="maxSize">
    /// The maximum size in bytes to download. If the object exceeds this size the task fails with a
    /// <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException"/> on both platforms. The native error
    /// code differs: Android reports <c>-13000</c> (<c>StorageException.ERROR_UNKNOWN</c>, with the native size failure as the
    /// cause), iOS reports <c>-13032</c> (<c>StorageErrorCode.downloadSizeExceeded</c>).
    /// If iOS returns oversized data successfully, the wrapper creates an <c>NSError</c> with the same domain and code.
    /// </param>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the download, for example because the object doesn't exist (error code <c>-13010</c>).
    /// </exception>
    Task<Stream> GetStreamAsync(long maxSize);

    /// <summary>
    /// Asynchronously downloads the object from this <c>IStorageReference</c>. A byte array will be allocated large enough to hold the entire file in memory.
    /// Therefore, using this method will impact memory usage of your process. For downloading large files, <c>DownloadFile(destinationPath)</c>
    /// may be a better option.
    /// </summary>
    /// <param name="maxDownloadSizeBytes">
    /// The maximum size in bytes to download. Set this parameter to prevent out of memory conditions from occurring. If the object exceeds
    /// this size the task fails with a <see cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException"/> on both
    /// platforms. The native error code differs: Android reports <c>-13000</c> (<c>StorageException.ERROR_UNKNOWN</c>, with the native
    /// size failure as the cause), iOS reports <c>-13032</c> (<c>StorageErrorCode.downloadSizeExceeded</c>).
    /// If iOS returns oversized data successfully, the wrapper creates an <c>NSError</c> with the same domain and code.
    /// </param>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the download, for example because the object doesn't exist (error code <c>-13010</c>).
    /// </exception>
    Task<byte[]> GetBytesAsync(long maxDownloadSizeBytes);

    /// <summary>
    /// Asynchronously downloads the object at the current path to a specified system filepath.
    /// </summary>
    /// <param name="destinationPath">The file system path the object should be downloaded to.</param>
    IStorageTransferTask DownloadFile(string destinationPath);

    /// <summary>
    /// Deletes the object at the current path.
    /// </summary>
    /// <exception cref="Plugin.Firebase.Core.Exceptions.CrossPlatformFirebaseStorageException">
    /// The native SDK failed the request, for example because the object doesn't exist (error code <c>-13010</c>).
    /// </exception>
    Task DeleteAsync();

    /// <summary>
    /// Creates a new <c>IStorageReference</c> pointing to the parent of the current reference or null if this instance references the root location.
    /// For example: path = foo/bar/baz parent = foo/bar path = foo parent = (root) path = (root) parent = null.
    /// </summary>
    IStorageReference? Parent { get; }

    /// <summary>
    /// Creates a new <c>IStorageReference</c> pointing to the root object.
    /// </summary>
    IStorageReference Root { get; }

    /// <summary>
    /// The name of the Google Cloud Storage bucket associated with this reference, in gs://bucket/path/to/object.txt, the bucket would be: ‘bucket’.
    /// </summary>
    string Bucket { get; }

    /// <summary>
    /// The short name of the object associated with this reference, in gs://bucket/path/to/object.txt, the name of the object would be: ‘object.txt’
    /// </summary>
    string Name { get; }

    /// <summary>
    /// The full path to this object, not including the Google Cloud Storage bucket. In gs://bucket/path/to/object.txt, the full path would be: ‘path/to/object.txt’
    /// </summary>
    string FullPath { get; }
}