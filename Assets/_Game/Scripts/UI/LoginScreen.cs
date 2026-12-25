using System;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OneGodArmy
{
    /// <summary>
    /// First screen when accounts are on (<see cref="Account.NeedsLogin"/>): a new player picks a name nobody else has,
    /// a returning player logs in with name and password. The name is checked against the server while typing.
    /// </summary>
    public class LoginScreen : MonoBehaviour
    {
        Action done;
        bool creating = true;
        TMP_InputField nameField, passField;
        TextMeshProUGUI status, nameHint, title;
        Button main, tabNew, tabLogin;
        bool busy;
        float checkAt = -1f;
        string lastChecked;

        public static LoginScreen Show(Action whenDone)
        {
            UI.EnsureEventSystem();
            var c = UI.CreateCanvas("Login", 50);
            var s = c.gameObject.AddComponent<LoginScreen>();
            s.done = whenDone;
            s.Build((RectTransform)c.transform);
            return s;
        }

        void Build(RectTransform root)
        {
            var zeus = GameDatabase.Instance.God(GodId.Zeus);
            var grad = UI.Img(root, SpriteFactory.Gradient(zeus.backgroundTop, zeus.backgroundBottom), Color.white, "bg", true);
            grad.rectTransform.Stretch(-20, -20, -20, -20);
            var rays = UI.Img(root, SpriteFactory.Shaded(SpriteFactory.Shape.Star, 0f), new Color(1f, 0.9f, 0.5f, 0.07f), "rays");
            rays.rectTransform.Place(new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(2600, 2600));
            UIAnimator.On(rays).spin = 4f;
            var glow = UI.Img(root, SpriteFactory.Glow, new Color(0.45f, 0.65f, 1f, 0.5f), "glow");
            glow.rectTransform.Place(new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1500, 1500));

            var safe = UI.Rect(root, "safe");
            safe.Stretch();
            safe.gameObject.AddComponent<SafeArea>();

            var logo = UI.Text(safe, "ONE GOD\nARMY", 190, Color.white, true);
            logo.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -330), new Vector2(1000, 420));
            logo.lineSpacing = -18;
            logo.Gradient(new Color(1f, 0.97f, 0.8f), Palette.Gold);
            logo.outlineWidth = 0.18f; logo.outlineColor = new Color32(40, 16, 8, 255);
            UI.TweenScale(logo.transform, Vector3.one * 0.7f, Vector3.one, 0.5f, Ease.OutBack);

            var panel = UI.Panel(safe, Palette.PanelMid, "panel");
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(940, 1080));
            Polish.Corners(panel.rectTransform);
            var p = panel.rectTransform;

            // tabs
            tabNew = UI.Button(p, "NEW PLAYER", Palette.ButtonBlue, () => SetMode(true), 400, 100, 40);
            tabNew.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(-210, -80), new Vector2(400, 100));
            tabLogin = UI.Button(p, "I HAVE AN ACCOUNT", Palette.ButtonGray, () => SetMode(false), 400, 100, 34);
            tabLogin.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(210, -80), new Vector2(400, 100));

            title = UI.Text(p, "", 40, Palette.TextLight, false);
            title.rectTransform.HBand(1, -190, 80, 60, 60, 1f);

            UI.Text(p, "NAME", 36, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.HBand(1, -290, 50, 70, 70, 1f);
            nameField = Field(p, -340, "Your god name", false);
            nameField.characterLimit = Account.MaxName;
            nameField.onValidateInput = (text, index, c) =>
            {
                if (Account.IsNameChar(c)) return c;
                var t = Translit(c);
                if (t != '\0') { badCharAt = Time.unscaledTime; return t; }   // Cyrillic keyboard: write the Latin letter
                if (!char.IsControl(c)) badCharAt = Time.unscaledTime;
                return '\0';
            };
            nameField.onValueChanged.AddListener(_ => { lastChecked = null; checkAt = Time.unscaledTime + 0.6f; SetHint("", Palette.TextDim); });
            nameHint = UI.Text(p, "", 30, Palette.TextDim, false, TextAlignmentOptions.Left);
            nameHint.rectTransform.HBand(1, -470, 44, 74, 70, 1f);

            UI.Text(p, "PASSWORD", 36, Palette.Gold, true, TextAlignmentOptions.Left).rectTransform.HBand(1, -530, 50, 70, 70, 1f);
            passField = Field(p, -580, "At least 6 characters", true);
            passField.characterLimit = 64;

            status = UI.Text(p, "", 32, new Color(1f, 0.55f, 0.55f), false);
            status.rectTransform.HBand(1, -730, 90, 60, 60, 1f);

            main = UI.Button(p, "PLAY", Palette.ButtonGreen, Submit, 620, 140, 62);
            main.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(0, 130), new Vector2(620, 140));
            Polish.Shine(main);

            SetMode(true);
        }

        TMP_InputField Field(RectTransform parent, float y, string placeholder, bool password)
        {
            var box = UI.Img(parent, SpriteFactory.UIRound(26, 0), new Color(0.04f, 0.05f, 0.12f, 0.95f), password ? "password" : "name", true);
            box.rectTransform.HBand(1, y, 110, 60, 60, 1f);
            var area = UI.Rect(box.transform, "area");
            area.Stretch(30, 8, 30, 8);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = UI.Text(area, placeholder, 40, new Color(1f, 1f, 1f, 0.3f), false, TextAlignmentOptions.Left, "placeholder");
            ph.rectTransform.Stretch();
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            var txt = UI.Text(area, "", 46, Color.white, false, TextAlignmentOptions.Left, "text");
            txt.rectTransform.Stretch();
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            var f = box.gameObject.AddComponent<TMP_InputField>();
            f.targetGraphic = box;
            f.textViewport = area;
            f.textComponent = txt;
            f.placeholder = ph;
            f.fontAsset = txt.font;
            f.pointSize = 46;
            f.caretColor = Palette.Gold;
            f.customCaretColor = true;
            f.caretWidth = 4;
            f.selectionColor = new Color(1f, 0.85f, 0.3f, 0.35f);
            f.lineType = TMP_InputField.LineType.SingleLine;
            if (password) { f.contentType = TMP_InputField.ContentType.Password; f.asteriskChar = '•'; f.inputType = TMP_InputField.InputType.Password; }
            else f.contentType = TMP_InputField.ContentType.Alphanumeric;
            f.onSubmit.AddListener(_ => { if (f == passField) Submit(); else passField.Select(); });
            if (PhoneWeb)
            {
                // phones in the browser: type into a real HTML box (opens the keyboard); this field only shows the text
                f.readOnly = true;
                f.onSelect.AddListener(_ => BeginPhoneInput(f, password, placeholder));
            }
            // the field was added before its text parts were set, so it never built its caret and could not be clicked:
            // switch it off and on so it sets itself up with them
            box.gameObject.SetActive(false);
            box.gameObject.SetActive(true);
            return f;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int OGA_Input_IsMobile();
        [DllImport("__Internal")] static extern void OGA_Input_Begin(string value, int password, int maxLen, string hint);
        [DllImport("__Internal")] static extern string OGA_Input_Value();
        [DllImport("__Internal")] static extern int OGA_Input_State();
        static bool PhoneWeb { get { try { return OGA_Input_IsMobile() == 1; } catch { return false; } } }
#else
        static bool PhoneWeb => false;
        static void OGA_Input_Begin(string value, int password, int maxLen, string hint) { }
        static string OGA_Input_Value() => "";
        static int OGA_Input_State() => 1;
#endif
        TMP_InputField phoneField;

        void BeginPhoneInput(TMP_InputField f, bool password, string hint)
        {
            phoneField = f;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;   // let the HTML box receive the keys
#endif
            OGA_Input_Begin(f.text, password ? 1 : 0, f.characterLimit > 0 ? f.characterLimit : 64, hint);
        }

        void PhoneInputUpdate()
        {
            if (phoneField == null) return;
            var v = OGA_Input_Value() ?? "";
            if (phoneField == nameField)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var c in v) if (Account.IsNameChar(c) && sb.Length < Account.MaxName) sb.Append(c);
                v = sb.ToString();
            }
            if (phoneField.text != v) phoneField.text = v;
            int st = OGA_Input_State();
            if (st == 0) return;
            var was = phoneField;
            phoneField = null;
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = true;
#endif
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            if (st == 2 && was == passField) Submit();
        }

        void SetMode(bool create)
        {
            creating = create;
            tabNew.GetComponent<Image>().color = create ? Palette.ButtonBlue : Palette.ButtonGray;
            tabLogin.GetComponent<Image>().color = create ? Palette.ButtonGray : Palette.ButtonBlue;
            title.text = create ? "Pick a name. Nobody else can have it." : "Log in to bring your progress to this device.";
            main.SetLabel(create ? "CREATE AND PLAY" : "LOG IN");
            status.text = "";
            lastChecked = null;
            SetHint(create ? $"{Account.MinName}-{Account.MaxName} letters, numbers or _" : "", Palette.TextDim);
            if (create && nameField.text.Length > 0) checkAt = Time.unscaledTime;
        }

        float badCharAt = -10f;

        /// <summary>Bulgarian / Russian letters to the Latin letter that sounds alike, so a Cyrillic keyboard still types a name.</summary>
        static char Translit(char c)
        {
            const string cyr = "абвгдежзийклмнопрстуфхцчшщъьюяыэё";
            const string lat = "abvgdejziyklmnoprstufhccssayuqyee";
            bool upper = char.IsUpper(c);
            int i = cyr.IndexOf(char.ToLowerInvariant(c));
            if (i < 0) return '\0';
            char r = lat[i];
            return upper ? char.ToUpperInvariant(r) : r;
        }

        void SetHint(string s, Color c) { nameHint.text = s; nameHint.color = c; }

        void Update()
        {
            PhoneInputUpdate();
            if (badCharAt > 0f && Time.unscaledTime - badCharAt < 0.1f)
                SetHint("Names use English letters (A-Z), numbers or _", new Color(1f, 0.75f, 0.4f));
            if (!creating || checkAt < 0f || Time.unscaledTime < checkAt) return;
            checkAt = -1f;
            var n = nameField.text;
            if (n.Length == 0) { SetHint($"{Account.MinName}-{Account.MaxName} letters, numbers or _", Palette.TextDim); return; }
            if (!Account.ValidName(n)) { SetHint(Account.Explain("bad_name"), new Color(1f, 0.6f, 0.4f)); return; }
            SetHint("Checking…", Palette.TextDim);
            Account.CheckName(n, free =>
            {
                if (this == null || nameField.text != n || !creating) return;
                lastChecked = n;
                if (free == true) SetHint("This name is free", new Color(0.5f, 1f, 0.55f));
                else if (free == false) SetHint("This name is already taken", new Color(1f, 0.45f, 0.45f));
                else SetHint(Account.Explain("no_connection"), new Color(1f, 0.6f, 0.4f));
            });
        }

        void Submit()
        {
            if (busy) return;
            var n = nameField.text.Trim();
            var pw = passField.text;
            if (!Account.ValidName(n)) { Fail("bad_name"); return; }
            if (pw.Length < Account.MinPassword) { Fail("bad_password"); return; }
            busy = true;
            status.color = Palette.TextLight;
            status.text = creating ? "Creating your account…" : "Logging in…";
            main.interactable = false;
            Action<string> after = err =>
            {
                if (this == null) return;
                busy = false;
                main.interactable = true;
                if (err != null) { Fail(err); return; }
                Haptics.Light();
                Profile.Notify(creating ? $"Welcome, {Account.Name}!" : $"Welcome back, {Account.Name}!");
                var cg = this.Group();
                UI.TweenAlpha(cg, 1, 0, 0.25f, 0, () => { if (this) Destroy(gameObject); });
                done?.Invoke();
            };
            if (creating) Account.Register(n, pw, after); else Account.Login(n, pw, after);
        }

        void Fail(string code)
        {
            status.color = new Color(1f, 0.55f, 0.55f);
            status.text = Account.Explain(code);
            if (code == "name_taken") SetHint("This name is already taken", new Color(1f, 0.45f, 0.45f));
            UI.TweenScale(status.transform, Vector3.one * 1.12f, Vector3.one, 0.25f, Ease.OutBack);
        }
    }
}
