using System;
using Firebase;
using Firebase.Auth;

namespace Pawgoons.Online
{
    /// <summary>
    /// Turns Firebase exceptions into short messages a player understands.
    /// </summary>
    public static class FriendlyErrors
    {
        /// <summary>Finds the FirebaseException inside whatever was thrown (tasks often wrap it).</summary>
        public static FirebaseException FindFirebaseException(Exception e)
        {
            while (e != null)
            {
                if (e is FirebaseException fe) return fe;
                if (e is AggregateException agg && agg.InnerExceptions.Count > 0)
                {
                    foreach (var inner in agg.Flatten().InnerExceptions)
                    {
                        var found = FindFirebaseException(inner);
                        if (found != null) return found;
                    }
                    return null;
                }
                e = e.InnerException;
            }
            return null;
        }

        /// <summary>Message for a sign-in / sign-up / password reset failure.</summary>
        public static string ForAuth(Exception e)
        {
            if (e is TimeoutException)
                return "The server is taking too long. Check your internet, or tap Play offline.";
            var fe = FindFirebaseException(e);
            if (fe == null) return "Something went wrong. Please try again.";

            switch ((AuthError)fe.ErrorCode)
            {
                case AuthError.MissingEmail:
                    return "Please enter your email.";
                case AuthError.MissingPassword:
                    return "Please enter your password.";
                case AuthError.InvalidEmail:
                    return "That email doesn't look right. Check for typos, like name@example.com.";
                case AuthError.WrongPassword:
                case AuthError.UserNotFound:
                case AuthError.InvalidCredential:
                    return "Email or password is incorrect. Try again, or tap Forgot password.";
                case AuthError.EmailAlreadyInUse:
                    return "An account with this email already exists. Try logging in instead.";
                case AuthError.WeakPassword:
                    return "Password is too weak. Use at least 6 characters.";
                case AuthError.UserDisabled:
                    return "This account has been disabled. Please contact support.";
                case AuthError.TooManyRequests:
                    return "Too many attempts. Please wait a minute and try again.";
                case AuthError.NetworkRequestFailed:
                    return "No internet connection. Check your Wi-Fi or data, or tap Play offline.";
                default:
                    return "Sign-in failed (" + (AuthError)fe.ErrorCode + "). Please try again.";
            }
        }

        /// <summary>Message for anything else (database, start-up).</summary>
        public static string From(Exception e)
        {
            var fe = FindFirebaseException(e);
            string raw = (fe != null ? fe.Message : e?.Message) ?? "";
            string lower = raw.ToLowerInvariant();

            if (lower.Contains("permission"))
                return "You don't have permission to do that. Try logging in again.";
            if (lower.Contains("network") || lower.Contains("offline") || lower.Contains("disconnect"))
                return "Can't reach the server. Your progress is saved on this phone and will sync later.";
            return "Something went wrong talking to the server. Your progress is kept on this phone.";
        }
    }
}
