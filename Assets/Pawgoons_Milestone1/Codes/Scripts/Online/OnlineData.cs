using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

namespace Pawgoons.Online
{
    /// <summary>
    /// All database paths in one place, plus small write helpers.
    ///
    /// Structure (see database.rules.json and sample_database.json):
    ///   users/{uid}/profile   {email, displayName, createdAt, lastLogin}
    ///   users/{uid}/pet       {name, fullness, happiness, energy, cleanliness, friendshipXp, lastSaved}
    ///   users/{uid}/sessions/{pushId} {startedAt, completedAt, durationSec, xpEarned, xpTotal, fullness, happiness, energy}
    ///                                 (indexed on completedAt, so sessions can be read newest first)
    ///   users/{uid}/gifts/{pushId}    {type, amount, from, sentAt}   (sent from the web dashboard)
    ///   activity/{pushId}     {uid, displayName, type, detail, at}   (live feed for the dashboard)
    ///   config                {announcement, updatedAt}               (edited on the dashboard)
    ///   admins/{uid}          true                                    (set by hand in the console)
    /// </summary>
    public static class OnlineData
    {
        public const string Users = "users";
        public const string Activity = "activity";
        public const string Config = "config";

        static DatabaseReference Root => FirebaseService.Instance.Root;

        /// <summary>Called once, right after a new account is created.</summary>
        public static Task CreateProfile(string uid, string email, string displayName, string petName)
        {
            var updates = new Dictionary<string, object>
            {
                [$"{Users}/{uid}/profile/email"] = email,
                [$"{Users}/{uid}/profile/displayName"] = displayName,
                [$"{Users}/{uid}/profile/createdAt"] = ServerValue.Timestamp,
                [$"{Users}/{uid}/profile/lastLogin"] = ServerValue.Timestamp,
                [$"{Users}/{uid}/pet/name"] = petName,
            };
            return Root.UpdateChildrenAsync(updates);
        }

        /// <summary>Called on every successful login.</summary>
        public static Task TouchLastLogin(string uid)
        {
            return Root.Child(Users).Child(uid).Child("profile").Child("lastLogin")
                .SetValueAsync(ServerValue.Timestamp);
        }

        /// <summary>Adds a line to the dashboard's live activity feed. Never throws.</summary>
        public static async void LogActivity(string type, string detail)
        {
            if (AuthSession.IsGuest || !AuthSession.HasUser) return;
            if (!FirebaseService.Instance.IsReady) return;
            try
            {
                var entry = new Dictionary<string, object>
                {
                    ["uid"] = AuthSession.UserId,
                    ["displayName"] = AuthSession.DisplayName,
                    ["type"] = type,
                    ["detail"] = detail ?? "",
                    ["at"] = ServerValue.Timestamp,
                };
                await Root.Child(Activity).Push().SetValueAsync(entry);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("OnlineData: activity not logged: " + e.Message);
            }
        }
    }
}
