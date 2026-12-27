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

    [Fact]
    public void add_registers_once()
    {
        var registered = 0;

        _sut.Add(_ => { }, () => {
            registered++;
            return () => { };
        });

        Assert.Equal(1, registered);
    }

    [Fact]
    public void add_rejects_null_observer_before_registering()
    {
        var registered = 0;

        Assert.Throws<ArgumentNullException>(() => _sut.Add(null!, () => {
            registered++;
            return () => { };
        }));

        Assert.Equal(0, registered);
    }

    [Fact]
    public void failed_registration_is_not_recorded()
    {
        Action<IStorageTaskSnapshot> observer = _ => { };

        Assert.Throws<InvalidOperationException>(
            () => _sut.Add(observer, () => throw new InvalidOperationException()));
        _sut.Remove(observer);

        Assert.Empty(_detached);
    }

    [Fact]
    public async Task remove_waits_for_a_registration_in_progress()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        Action<IStorageTaskSnapshot> observer = _ => { };
        using var registering = new ManualResetEventSlim();
        using var finishRegistering = new ManualResetEventSlim();
        var add = Task.Run(() => _sut.Add(observer, () => {
            registering.Set();
            finishRegistering.Wait(cancellationToken);
            return () => _detached.Add("in progress");
        }), cancellationToken);
        registering.Wait(cancellationToken);

        var remove = Task.Run(() => _sut.Remove(observer), cancellationToken);
        var removedEarly =
            await Task.WhenAny(remove, Task.Delay(TimeSpan.FromMilliseconds(200), cancellationToken)) == remove;
        finishRegistering.Set();
        await Task.WhenAll(add, remove).WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);

        Assert.False(removedEarly);
        Assert.Equal(["in progress"], _detached);
    }

    [Fact]
    public async Task concurrent_add_and_remove_detach_every_registration()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        Action<IStorageTaskSnapshot> observer = _ => { };
        for(var i = 0; i < 1000; i++) {
            var sut = new TransferObserverRegistrations();
            var detached = 0;
            Func<Action> register = () => () => Interlocked.Increment(ref detached);
            sut.Add(observer, register);
            using var barrier = new Barrier(2);

            var add = Task.Run(() => {
                barrier.SignalAndWait(cancellationToken);
                sut.Add(observer, register);
            }, cancellationToken);
            var remove = Task.Run(() => {
                barrier.SignalAndWait(cancellationToken);
                sut.Remove(observer);
            }, cancellationToken);
            await Task.WhenAll(add, remove);
            sut.Remove(observer);

            Assert.Equal(2, detached);
        }
    }

    private void Add(Action<IStorageTaskSnapshot> observer, string registration)
    {
        _sut.Add(observer, () => () => _detached.Add(registration));
    }
}