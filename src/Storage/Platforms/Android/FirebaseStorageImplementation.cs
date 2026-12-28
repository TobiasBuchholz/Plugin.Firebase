using Firebase.Storage;
using Plugin.Firebase.Core;
using Plugin.Firebase.Storage.Platforms.Android;

namespace Plugin.Firebase.Storage;

public sealed class FirebaseStorageImplementation : DisposableBase, IFirebaseStorage
{
    private readonly FirebaseStorage _instance;

    public FirebaseStorageImplementation()
    {
        _instance = FirebaseStorage.Instance;
    }

    public IStorageReference GetRootReference()
    {
        return StorageExceptionFactory.Wrap(() => _instance.Reference.ToAbstract());
    }

    public IStorageReference GetReferenceFromUrl(string url)
    {
        return StorageExceptionFactory.Wrap(() => _instance.GetReferenceFromUrl(url).ToAbstract());
    }

    public IStorageReference GetReferenceFromPath(string path)
    {
        return StorageExceptionFactory.Wrap(() => _instance.GetReference(path).ToAbstract());
    }

    public void UseEmulator(string host, int port)
    {
        StorageExceptionFactory.Wrap(() => _instance.UseEmulator(host, port));
    }
}
