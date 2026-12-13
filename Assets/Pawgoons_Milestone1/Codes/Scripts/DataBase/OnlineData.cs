using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

namespace Pawgoons.Online
{
    public static class OnlineData
    {
        public const string Users = "users";
        public const string Activity = "activity";
        public const string Config = "config";

        static DatabaseReference Root => FirebaseService.Instance.Root;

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

        public static Task TouchLastLogin(string uid)
        {
            return Root.Child(Users).Child(uid).Child("profile").Child("lastLogin")
                .SetValueAsync(ServerValue.Timestamp);
        }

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
