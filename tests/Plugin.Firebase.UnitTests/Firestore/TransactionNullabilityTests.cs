using NSubstitute;
using Plugin.Firebase.Firestore;

namespace Plugin.Firebase.UnitTests.Firestore;

/// <summary>
/// Guards the nullable annotations at compile time: this project treats CS8600 and CS8602 as errors.
/// </summary>
public class TransactionNullabilityTests
{
    [Fact]
    public async Task transaction_result_follows_nullability_of_update_function()
    {
        var firestore = Substitute.For<IFirebaseFirestore>();
        firestore.RunTransactionAsync(Arg.Any<Func<ITransaction, string>>()).Returns("result");

        string result = await firestore.RunTransactionAsync(_ => "result");

        Assert.Equal(6, result.Length);
    }

    [Fact]
    public void transactional_read_returns_non_null_snapshot()
    {
        var document = Substitute.For<IDocumentReference>();
        var snapshot = Substitute.For<IDocumentSnapshot<object>>();
        var transaction = Substitute.For<ITransaction>();
        transaction.GetDocument<object>(document).Returns(snapshot);

        Assert.Same(snapshot.Metadata, transaction.GetDocument<object>(document).Metadata);
    }
}