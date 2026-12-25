using Plugin.Firebase.Auth.Platforms.iOS.PhoneNumber;
using UIKit;

namespace Plugin.Firebase.IntegrationTests.Auth;

[Collection("Sequential")]
[TestLogging]
[IntegrationTestFixture(IntegrationTestPackage.Auth)]
[Preserve(AllMembers = true)]
public sealed class PhoneNumberAuthIosFixture
{
    [IosFact]
    public Task presents_verification_page_on_the_topmost_modal()
    {
        return RunWithTwoModalsAsync(async (_, second) => {
            using var sut = new PhoneNumberAuth();
            using var page = new UIViewController();

            await PresentAsync(sut, page);
            Assert.Same(page, second.PresentedViewController);

            var dismissed = new TaskCompletionSource();
            sut.DismissViewController(false, dismissed.SetResult);
            await dismissed.Task.WaitForTestAsync(
                IntegrationTestTimeouts.Callback,
                "verification page dismissal");
            Assert.Null(second.PresentedViewController);
            Assert.NotNull(second.PresentingViewController);
        });
    }

    [IosFact]
    public Task presents_verification_page_below_a_modal_that_is_being_dismissed()
    {
        return RunWithTwoModalsAsync(async (first, second) => {
            using var sut = new PhoneNumberAuth();
            using var page = new UIViewController();

            second.DismissViewController(true, null);
            Assert.True(second.IsBeingDismissed);

            await PresentAsync(sut, page);
            Assert.Same(page, first.PresentedViewController);
        });
    }

    private static Task PresentAsync(PhoneNumberAuth sut, UIViewController page)
    {
        var presented = new TaskCompletionSource();
        sut.PresentViewController(page, false, presented.SetResult);
        return presented.Task.WaitForTestAsync(
            IntegrationTestTimeouts.Callback,
            "verification page presentation");
    }

    private static Task RunWithTwoModalsAsync(Func<UIViewController, UIViewController, Task> test)
    {
        return MainThread.InvokeOnMainThreadAsync(async () => {
            var root = UIApplication.SharedApplication.ConnectedScenes.ToArray()
                .OfType<UIWindowScene>()
                .SelectMany(x => x.Windows)
                .First(x => x.IsKeyWindow)
                .RootViewController!;
            using var first = new UIViewController();
            using var second = new UIViewController();

            try {
                await root.PresentViewControllerAsync(first, false);
                await first.PresentViewControllerAsync(second, false);
                await test(first, second);
            } finally {
                await root.DismissViewControllerAsync(false);
            }
        });
    }
}