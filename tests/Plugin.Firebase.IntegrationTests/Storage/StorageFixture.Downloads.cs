using System.Net;
using System.Text;
using Plugin.Firebase.Core.Exceptions;
using Plugin.Firebase.Storage;

namespace Plugin.Firebase.IntegrationTests.Storage;

public sealed partial class StorageFixture
{
    [Fact]
    public async Task gets_data_as_stream()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");

        using var stream = await reference.GetStreamAsync(1 * 1024 * 1024);
        using var contents = new MemoryStream();
        await stream.CopyToAsync(contents);

        Assert.Equal(34, contents.Length);
        Assert.Equal(await reference.GetBytesAsync(1 * 1024 * 1024), contents.ToArray());
    }

    [Fact]
    public async Task gets_empty_object_as_empty_stream()
    {
        await using var scope = StorageTestPathScope.FromPath("files_to_delete");
        var reference = scope.Child(IntegrationTestData.UniqueFileName("empty", ".txt"));
        await reference
            .PutBytes([])
            .AwaitAsync()
            .WaitForTestAsync(IntegrationTestTimeouts.LongCallback, "empty storage object upload");

        using var stream = await reference
            .GetStreamAsync(1024)
            .WaitForTestAsync(IntegrationTestTimeouts.LongCallback, "empty storage object stream download");
        using var contents = new MemoryStream();
        await stream.CopyToAsync(contents);

        Assert.True(stream.CanRead);
        Assert.Equal(0, stream.Length);
        Assert.Equal(0, contents.Length);
    }


    [Fact]
    public async Task gets_data_as_bytes()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");

        var bytes = await reference.GetBytesAsync(1 * 1024 * 1024);
        Assert.NotNull(bytes);
        Assert.Equal(34, bytes.Length);
    }


    [Fact]
    public async Task fails_when_download_exceeds_max_byte_size()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");

        var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseStorageException>(
            () => reference.GetBytesAsync(1)
        );
        StorageErrorAssertions.DownloadSizeExceeded(exception);
    }

    [Fact]
    public async Task fails_when_stream_download_exceeds_max_size()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");

        // The object is exactly 34 bytes, so the only difference between these calls is the size limit.
        using var atLimit = await reference.GetStreamAsync(34);
        Assert.Equal(34, atLimit.Length);

        var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseStorageException>(
            () => reference.GetStreamAsync(33)
        );
        StorageErrorAssertions.DownloadSizeExceeded(exception);
    }


    [Fact]
    public async Task downloads_file()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");

        await reference.DownloadFile($"{FileSystem.CacheDirectory}/test.txt").AwaitAsync();
    }


    [Theory]
    [InlineData("invoice #12")]
    [InlineData("what?now")]
    [InlineData("a%20b")]
    [InlineData("100% done")]
    [InlineData("log 12:30")]
    public async Task downloads_file_to_exact_path_with_uri_characters(string fileNamePrefix)
    {
        var destinationFilePath = Path.Combine(
            FileSystem.CacheDirectory,
            IntegrationTestData.UniqueFileName(fileNamePrefix, ".txt"));

        await AssertDownloadsToAsync(destinationFilePath, destinationFilePath);
    }


    [AndroidTheory]
    [InlineData("file:///")]
    [InlineData("file:/")]
    public async Task downloads_file_to_file_uri_string(string uriPrefix)
    {
        var expectedFilePath = Path.Combine(
            FileSystem.CacheDirectory,
            IntegrationTestData.UniqueFileName("file uri #1", ".txt"));
        var escapedPath = string.Join('/', expectedFilePath.TrimStart('/').Split('/').Select(Uri.EscapeDataString));

        await AssertDownloadsToAsync($"{uriPrefix}{escapedPath}", expectedFilePath);
    }


    [Fact]
    public async Task observes_download_success_snapshot()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");
        var destinationFilePath = Path.Combine(
            FileSystem.CacheDirectory,
            IntegrationTestData.UniqueFileName("downloaded", ".txt"));
        var transferTask = reference.DownloadFile(destinationFilePath);
        var completion = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> observer = snapshot => completion.TrySetResult(snapshot);
        var registration = transferTask.AddObserver(StorageTaskStatus.Success, observer);

        try {
            await transferTask.AwaitAsync();
            var snapshot = await completion.WaitAsync(
                IntegrationTestTimeouts.Callback,
                "storage download success snapshot");

            Assert.NotNull(snapshot);
            Assert.Null(snapshot.Error);
            Assert.True(File.Exists(destinationFilePath));
        }
        finally {
            registration.Dispose();
            File.Delete(destinationFilePath);
        }
    }


    [Fact]
    public async Task observes_missing_download_failure_snapshot()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath($"missing/{IntegrationTestData.UniqueFileName("missing", ".txt")}");
        var destinationFilePath = Path.Combine(
            FileSystem.CacheDirectory,
            IntegrationTestData.UniqueFileName("missing", ".txt"));
        var transferTask = reference.DownloadFile(destinationFilePath);
        var failure = new CallbackProbe<IStorageTaskSnapshot>();
        Action<IStorageTaskSnapshot> observer = snapshot => failure.TrySetResult(snapshot);
        var registration = transferTask.AddObserver(StorageTaskStatus.Failure, observer);

        try {
            var exception = await Assert.ThrowsAsync<CrossPlatformFirebaseStorageException>(
                () => transferTask.AwaitAsync().WaitForTestAsync(
                    IntegrationTestTimeouts.LongCallback,
                    "missing storage download failure"));
            StorageErrorAssertions.ObjectNotFound(exception);
            var snapshot = await failure.WaitAsync(
                IntegrationTestTimeouts.Callback,
                "storage download failure snapshot");

            Assert.NotNull(snapshot);
            StorageErrorAssertions.ObjectNotFound(snapshot.Error);
            Assert.Null(snapshot.Metadata);
        }
        finally {
            registration.Dispose();
        }
    }


    [Fact]
    public void can_manage_files_download()
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");

        var transferTask = reference.DownloadFile($"{FileSystem.CacheDirectory}/managed.txt");
        transferTask.Pause();
        transferTask.Resume();
        transferTask.Cancel();
    }

    private static async Task AssertDownloadsToAsync(string destinationPath, string expectedFilePath)
    {
        var reference = CrossFirebaseStorage
            .Current
            .GetReferenceFromPath("files_to_keep/text_1.txt");

        try {
            await reference.DownloadFile(destinationPath).AwaitAsync();

            Assert.True(File.Exists(expectedFilePath), $"No file was downloaded to '{expectedFilePath}'.");
            Assert.Equal(await reference.GetBytesAsync(1 * 1024 * 1024), await File.ReadAllBytesAsync(expectedFilePath));
        }
        finally {
            File.Delete(expectedFilePath);
        }
    }
}