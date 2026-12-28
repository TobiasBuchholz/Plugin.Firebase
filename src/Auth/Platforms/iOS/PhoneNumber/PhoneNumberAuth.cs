using Firebase.Auth;
using NativePhoneAuthProvider = Firebase.Auth.PhoneAuthProvider;

namespace Plugin.Firebase.Auth.Platforms.iOS.PhoneNumber;

/// <summary>
/// Provides phone number authentication functionality for iOS using Firebase Auth.
/// Implements IAuthUIDelegate to handle the reCAPTCHA verification UI.
/// </summary>
public sealed class PhoneNumberAuth : NSObject, IAuthUIDelegate
{
    private UIViewController? _viewController;
    private string? _verificationId;

    /// <summary>
    /// Initiates phone number verification by sending an SMS code to the specified phone number.
    /// </summary>
    /// <param name="viewController">A view controller in the window that should present the reCAPTCHA UI.</param>
    /// <param name="phoneNumber">The phone number to verify in E.164 format.</param>
    /// <returns>A task that completes when the verification SMS has been sent.</returns>
    public Task VerifyPhoneNumberAsync(UIViewController viewController, string phoneNumber)
    {
        return VerifyPhoneNumberAsync(
            phoneNumber,
            new PhoneNumberAuth { _viewController = viewController }
        );
    }

    internal Task VerifyPhoneNumberAsync(string phoneNumber)
    {
        return VerifyPhoneNumberAsync(phoneNumber, new PhoneNumberAuth());
    }

    // Each verification gets its own UI delegate, which the native SDK releases when it is done, so
    // this long-lived instance never holds on to a view controller.
    private async Task VerifyPhoneNumberAsync(string phoneNumber, PhoneNumberAuth uiDelegate)
    {
        _verificationId = await NativePhoneAuthProvider.DefaultInstance.VerifyPhoneNumberAsync(
            phoneNumber,
            uiDelegate
        );
    }

    /// <summary>
    /// Gets a Firebase credential using the verification code received via SMS.
    /// </summary>
    /// <param name="verificationCode">The SMS verification code entered by the user.</param>
    /// <returns>A task containing the phone authentication credential.</returns>
    /// <exception cref="InvalidOperationException">Thrown when VerifyPhoneNumberAsync has not been called first.</exception>
    public Task<PhoneAuthCredential> GetCredentialAsync(string verificationCode)
    {
        if(_verificationId is null) {
            throw new InvalidOperationException(
                "VerifyPhoneNumberAsync must be called before GetCredentialAsync."
            );
        }
        return Task.FromResult(
            NativePhoneAuthProvider.DefaultInstance.GetCredential(_verificationId, verificationCode)
        );
    }

    /// <summary>
    /// Presents a view controller for the reCAPTCHA verification flow.
    /// </summary>
    /// <param name="viewControllerToPresent">The view controller to present.</param>
    /// <param name="animated">Whether to animate the presentation.</param>
    /// <param name="completion">Optional completion handler called after presentation.</param>
    public void PresentViewController(
        UIViewController viewControllerToPresent,
        bool animated,
        Action? completion
    )
    {
        // UIKit silently ignores a presentation from a controller that is already presenting or no
        // longer on screen, and the native SDK then waits forever. So find the presenter only now.
        var presenter = GetTopViewController();
        var transition = (presenter?.PresentedViewController ?? presenter)?.GetTransitionCoordinator();

        if(transition is not null) {
            transition.AnimateAlongsideTransition(
                _ => { },
                _ => BeginInvokeOnMainThread(
                    () => PresentViewController(viewControllerToPresent, animated, completion)
                )
            );
            return;
        }

        _viewController = presenter;
        presenter?.PresentViewController(viewControllerToPresent, animated, completion);
    }

    // The topmost controller that is staying on screen. It still has a PresentedViewController only
    // while that one is being dismissed.
    private UIViewController? GetTopViewController()
    {
        var window = _viewController?.ViewIfLoaded?.Window ?? GetKeyWindow();
        var top = window?.RootViewController;

        while(top?.PresentedViewController is { IsBeingDismissed: false } presented) {
            top = presented;
        }
        return top;
    }

    private static UIWindow? GetKeyWindow()
    {
        // prefer the active scene, but the app can be inactive when the native SDK asks to present
        return UIApplication.SharedApplication.ConnectedScenes.ToArray()
            .OfType<UIWindowScene>()
            .OrderByDescending(static x => x.ActivationState == UISceneActivationState.ForegroundActive)
            .ThenByDescending(static x => x.ActivationState == UISceneActivationState.ForegroundInactive)
            .SelectMany(static x => x.Windows)
            .FirstOrDefault(static x => x.IsKeyWindow);
    }

    /// <summary>
    /// Dismisses the currently presented view controller.
    /// </summary>
    /// <param name="animated">Whether to animate the dismissal.</param>
    /// <param name="completion">Optional completion handler called after dismissal.</param>
    public void DismissViewController(bool animated, Action? completion)
    {
        _viewController?.DismissViewController(animated, completion);
    }
}