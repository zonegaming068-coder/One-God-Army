using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace OneGodArmy
{
    /// <summary>
    /// Player accounts with unique names, kept on the server set in <see cref="OnlineConfig"/>.
    /// A name is 3-16 letters, digits or _ and no two players can hold the same one (case is ignored).
    /// The server hands back a session token that stays on the device; the save is copied to the account so the same
    /// name and password bring the progress to another phone or browser.
    /// On CrazyGames the player's CrazyGames account is used instead (their rules forbid a separate login).
    /// </summary>
    public class Account : MonoBehaviour
    {
        const string TokenKey = "oga_token", NameKey = "oga_name";
        public const int MinName = 3, MaxName = 16, MinPassword = 6;

        public static string Token => PlayerPrefs.GetString(TokenKey, "");
        public static string Name => PlayerPrefs.GetString(NameKey, "");
        public static bool Online => !string.IsNullOrEmpty(OnlineConfig.Url) && !string.IsNullOrEmpty(OnlineConfig.Key) && !CrazyGames.Active;
        public static bool LoggedIn => !string.IsNullOrEmpty(Token);
        /// <summary>True when the game must ask for a name before the menu.</summary>
        public static bool NeedsLogin => Online && !LoggedIn;

        static Account inst;
        internal static Account Runner
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("[Account]");
                    DontDestroyOnLoad(go);
                    inst = go.AddComponent<Account>();
                }
                return inst;
            }
        }

        public static bool ValidName(string n)
        {
            if (string.IsNullOrEmpty(n) || n.Length < MinName || n.Length > MaxName) return false;
            foreach (var c in n) if (!IsNameChar(c)) return false;
            return true;
        }

        public static bool IsNameChar(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';

        // ------------------------------------------------------------ server calls

        [Serializable] class Session { public string token; public string name; public string save; }
        [Serializable] class ServerError { public string message; }

        /// <summary>Calls a database function on the server. done(ok, body or error message).</summary>
        internal static IEnumerator Rpc(string fn, string json, Action<bool, string> done)
        {
            var url = OnlineConfig.Url.TrimEnd('/') + "/rest/v1/rpc/" + fn;
            using (var req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("apikey", OnlineConfig.Key);
                if (OnlineConfig.Key.StartsWith("eyJ")) req.SetRequestHeader("Authorization", "Bearer " + OnlineConfig.Key);
                req.timeout = 15;
                yield return req.SendWebRequest();
                var body = req.downloadHandler.text;
                if (req.result == UnityWebRequest.Result.Success) { done(true, body); yield break; }
                string msg = "no_connection";
                if (req.responseCode > 0)
                {
                    msg = "server_error";
                    try { var e = JsonUtility.FromJson<ServerError>(body); if (!string.IsNullOrEmpty(e?.message)) msg = e.message; } catch { }
                }
                Debug.LogWarning($"[Account] {fn} failed: {req.responseCode} {msg}");
                done(false, msg);
            }
        }

        internal static string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        /// <summary>Plain words for the server's answers.</summary>
        public static string Explain(string code) => code switch
        {
            "name_taken" => "This name is already taken. Try another one.",
            "bad_name" => $"Use {MinName}-{MaxName} letters, numbers or _.",
            "bad_password" => $"The password needs at least {MinPassword} characters.",
            "wrong_login" => "Wrong name or password.",
            "no_connection" => "No internet connection. Check it and try again.",
            _ => "The server did not answer. Try again in a moment.",
        };

        /// <summary>done(true) when the name is free, false when taken, null when the server can't be reached.</summary>
        public static void CheckName(string name, Action<bool?> done)
        {
            Runner.StartCoroutine(Rpc("oga_name_free", "{\"p_name\":" + Q(name) + "}", (ok, body) =>
                done(ok ? body.Trim() == "true" : (bool?)null)));
        }

        /// <summary>Creates the account. It starts from zero: the progress on this device is cleared.</summary>
        public static void Register(string name, string password, Action<string> done)
        {
            Runner.StartCoroutine(Rpc("oga_register", "{\"p_name\":" + Q(name) + ",\"p_pass\":" + Q(password) + "}", (ok, body) =>
            {
                if (!ok) { done(body); return; }
                var s = Parse(body);
                if (s == null) { done("server_error"); return; }
                Remember(s);
                Profile.ResetAll();   // a new account always starts from zero, never with what was on this device
                Profile.Data.playerName = s.name;
                Profile.Save();
                UploadNow();
                done(null);
            }));
        }

        /// <summary>Logs in. The account's progress replaces what is on this device.</summary>
        public static void Login(string name, string password, Action<string> done)
        {
            Runner.StartCoroutine(Rpc("oga_login", "{\"p_name\":" + Q(name) + ",\"p_pass\":" + Q(password) + "}", (ok, body) =>
            {
                if (!ok) { done(body); return; }
                var s = Parse(body);
                if (s == null) { done("server_error"); return; }
                Remember(s);
                var cloud = ReadSave(s.save);
                if (cloud != null) Profile.Replace(cloud);
                Profile.Data.playerName = s.name;
                Profile.Save();
                if (cloud == null) UploadNow();
                done(null);
            }));
        }

        /// <summary>Saves to the account, forgets it on this device and clears the local progress for the next player.</summary>
        public static void Logout(Action done)
        {
            if (!LoggedIn) { done?.Invoke(); return; }
            var json = JsonUtility.ToJson(Profile.Data, false);
            Runner.StartCoroutine(Rpc("oga_store", "{\"p_token\":" + Q(Token) + ",\"p_save\":" + Q(json) + "}", (ok, _) =>
            {
                PlayerPrefs.DeleteKey(TokenKey);
                PlayerPrefs.DeleteKey(NameKey);
                PlayerPrefs.Save();
                Profile.ResetAll();
                done?.Invoke();
            }));
        }

        /// <summary>Deletes the account on the server for good, forgets it here and clears the local progress.
        /// done gets null when it worked, or an error code.</summary>
        public static void Delete(Action<string> done)
        {
            if (!LoggedIn) { done?.Invoke("wrong_login"); return; }
            Runner.StartCoroutine(Rpc("oga_delete", "{\"p_token\":" + Q(Token) + "}", (ok, body) =>
            {
                if (!ok) { done?.Invoke(body); return; }
                PlayerPrefs.DeleteKey(TokenKey);
                PlayerPrefs.DeleteKey(NameKey);
                PlayerPrefs.Save();
                Profile.ResetAll();
                done?.Invoke(null);
            }));
        }

        /// <summary>At start with a remembered session: checks it and takes the account's save if it is newer than the device's.</summary>
        public static void Resume(Action<bool> changed)
        {
            if (!Online || !LoggedIn) return;
            Runner.StartCoroutine(Rpc("oga_load", "{\"p_token\":" + Q(Token) + "}", (ok, body) =>
            {
                if (!ok) return;   // offline: keep playing on the device's save
                if (body.Trim() == "null")
                {
                    // the account is gone (or the token was replaced): ask for a name again
                    PlayerPrefs.DeleteKey(TokenKey);
                    PlayerPrefs.Save();
                    changed?.Invoke(true);
                    return;
                }
                var s = Parse(body);
                if (s == null) return;
                if (!string.IsNullOrEmpty(s.name) && s.name != Name) { PlayerPrefs.SetString(NameKey, s.name); PlayerPrefs.Save(); }
                var cloud = ReadSave(s.save);
                if (cloud != null && cloud.lastSaveTicks > Profile.Data.lastSaveTicks + TimeSpan.TicksPerSecond * 5)
                {
                    Profile.Replace(cloud);
                    Profile.Data.playerName = Name;
                    Profile.Save();
                    changed?.Invoke(false);
                }
                else
                {
                    if (Profile.Data.playerName != Name) { Profile.Data.playerName = Name; Profile.Save(); }
                    UploadNow();
                }
            }));
        }

        static Session Parse(string body)
        {
            try { var s = JsonUtility.FromJson<Session>(body); return s != null && !string.IsNullOrEmpty(s.token) ? s : null; }
            catch { return null; }
        }

        static SaveData ReadSave(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<SaveData>(json); } catch { return null; }
        }

        static void Remember(Session s)
        {
            PlayerPrefs.SetString(TokenKey, s.token);
            PlayerPrefs.SetString(NameKey, s.name);
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------ keeping the account's save up to date

        static string pending;
        static float nextUpload;
        static bool uploading;
        const float UploadEvery = 20f;

        /// <summary>Called by every local save; the copy on the server follows at most every 20 seconds.</summary>
        public static void Queue(string json)
        {
            if (!Online || !LoggedIn) return;
            pending = json;
            _ = Runner;
        }

        static void UploadNow() { if (Online && LoggedIn) { pending = JsonUtility.ToJson(Profile.Data, false); nextUpload = 0f; _ = Runner; } }

        void Update()
        {
            if (pending == null || uploading || Time.unscaledTime < nextUpload) return;
            var json = pending;
            pending = null;
            uploading = true;
            nextUpload = Time.unscaledTime + UploadEvery;
            StartCoroutine(Rpc("oga_store", "{\"p_token\":" + Q(Token) + ",\"p_save\":" + Q(json) + "}", (ok, _) =>
            {
                uploading = false;
                if (!ok && pending == null) pending = json;   // try again later
            }));
        }
    }
}
