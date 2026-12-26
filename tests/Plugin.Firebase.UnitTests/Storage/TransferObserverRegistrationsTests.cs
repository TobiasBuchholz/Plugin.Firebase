using Plugin.Firebase.Storage;
using Plugin.Firebase.Storage.Internal;

namespace Plugin.Firebase.UnitTests;

public class TransferObserverRegistrationsTests
{
    private readonly List<string> _detached = new();
    private readonly TransferObserverRegistrations _sut = new();

    [Fact]
    public void remove_detaches_registrations_for_different_statuses()
    {
        Action<IStorageTaskSnapshot> observer = _ => { };
        Add(observer, "progress");
        Add(observer, "success");

        _sut.Remove(observer);

        Assert.Equal(["progress", "success"], _detached);
    }

    [Fact]
    public void remove_detaches_registrations_for_the_same_status()
    {
        Action<IStorageTaskSnapshot> observer = _ => { };
        Add(observer, "success");
        Add(observer, "success");

        _sut.Remove(observer);

        Assert.Equal(["success", "success"], _detached);
    }

    [Fact]
    public void second_remove_does_nothing()
    {
        Action<IStorageTaskSnapshot> observer = _ => { };
        Add(observer, "success");

        _sut.Remove(observer);
        _sut.Remove(observer);

        Assert.Equal(["success"], _detached);
    }

    [Fact]
    public void remove_after_adding_again_detaches_only_the_new_registration()
    {
        Action<IStorageTaskSnapshot> observer = _ => { };
        Add(observer, "first");
        _sut.Remove(observer);
        Add(observer, "second");

        _sut.Remove(observer);

        Assert.Equal(["first", "second"], _detached);
    }

    [Fact]
    public void remove_ignores_unknown_observer()
    {
        _sut.Remove(_ => { });

        Assert.Empty(_detached);
    }

    [Fact]
    public void remove_keeps_registrations_of_other_observers()
    {
        var calls = 0;
        Action<IStorageTaskSnapshot> observer = _ => calls++;
        Action<IStorageTaskSnapshot> otherObserver = _ => calls--;
        Add(observer, "observer");
        Add(otherObserver, "other");

        _sut.Remove(observer);
        Assert.Equal(["observer"], _detached);

        _sut.Remove(otherObserver);
        Assert.Equal(["observer", "other"], _detached);
    }

    private void Add(Action<IStorageTaskSnapshot> observer, string registration)
    {
        _sut.Add(observer, () => _detached.Add(registration));
    }
}