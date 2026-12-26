using Firebase.Storage;
using Java.Lang;
using NativeStorageMetadata = Firebase.Storage.StorageMetadata;

namespace Plugin.Firebase.Storage.Platforms.Android;

public static class StorageExtensions
{
    public static IStorageReference ToAbstract(this StorageReference @this)
    {
        return new StorageReferenceWrapper(@this);
    }

    public static IStorageTransferTask ToAbstract(this StorageTask @this)
    {
        return new StorageTransferTaskWrapper(@this);
    }

    public static IStorageTaskSnapshot ToAbstract(this StorageTask.SnapshotBase @this)
    {
        return StorageTaskTaskSnapshotWrapper.FromSnapshot(@this);
    }

    public static IStorageListResult ToAbstract(this ListResult @this)
    {
        return new StorageListResultWrapper(@this);
    }

    public static IStorageMetadata ToAbstract(this NativeStorageMetadata @this)
    {
        return new StorageMetadata(
            bucket: @this.Bucket,
            generation: ParseLongOrNull(@this.Generation),
            metaGeneration: ParseLongOrNull(@this.MetadataGeneration),
            name: @this.Name,
            path: @this.Path,
            size: @this.SizeBytes,
            cacheControl: @this.CacheControl,
            contentDisposition: @this.ContentDisposition,
            contentEncoding: @this.ContentEncoding,
            contentLanguage: @this.ContentLanguage,
            contentType: @this.ContentType,
            customMetadata: @this.CustomMetadataKeys?
                .Select(x => (Key: x, Value: @this.GetCustomMetadata(x)))
                .Where(x => x.Value != null)
                .ToDictionary(x => x.Key, x => x.Value!),
            md5Hash: @this.Md5Hash,
            storageReference: @this.Reference?.ToAbstract(),
            creationTime: DateTimeOffset.FromUnixTimeMilliseconds(@this.CreationTimeMillis),
            updatedTime: DateTimeOffset.FromUnixTimeMilliseconds(@this.UpdatedTimeMillis));
    }

    public static NativeStorageMetadata ToNative(this IStorageMetadata @this)
    {
        // The native builder sends every field that was set, and an explicit null deletes the stored value.
        var builder = new NativeStorageMetadata.Builder();
        if(@this.CacheControl != null) {
            builder.SetCacheControl(@this.CacheControl);
        }
        if(@this.ContentDisposition != null) {
            builder.SetContentDisposition(@this.ContentDisposition);
        }
        if(@this.ContentEncoding != null) {
            builder.SetContentEncoding(@this.ContentEncoding);
        }
        if(@this.ContentLanguage != null) {
            builder.SetContentLanguage(@this.ContentLanguage);
        }
        if(@this.ContentType != null) {
            builder.SetContentType(@this.ContentType);
        }

        @this
            .CustomMetadata?
            .ToList()
            .ForEach(x => builder.SetCustomMetadata(x.Key, x.Value));

        return builder.Build();
    }

    private static long? ParseLongOrNull(string? value)
    {
        return string.IsNullOrEmpty(value)
            ? null
            : Long.ParseLong(value);
    }
}