// Squad screen, shown before the match: pick your region, opponent and ground, set your XI
// (tap a player, then another, to swap them), see each slot's value and the XI Rating, then Play.
// Built in code with uGUI on a 1920 x 1080 landscape reference, like the match HUD.
// Rules come from Crease.Cards (docs/GAME_DESIGN.md); this file only shows them.
using System.Collections.Generic;
using Crease.Cards;
using Crease.Data;
using Crease.Game;
using Crease.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Crease.SquadUI
{
    public sealed class SquadScreen : MonoBehaviour
    {
        const float Ref = 1080f;
        const float RowH = 64f;

        static readonly Color Back = Hex("#0b1224");
        static readonly Color PanelCol = new Color(0.055f, 0.086f, 0.153f, 0.96f);
        static readonly Color RowCol = new Color(0.09f, 0.13f, 0.22f, 1f);
        static readonly Color RowSel = new Color(1f, 0.76f, 0.2f, 0.35f);
        static readonly Color Ink = Hex("#f4f6fb");
        static readonly Color Dim = Hex("#a9b3c7");
        static readonly Color Accent = Hex("#ffc233");
        static readonly Color AccentInk = Hex("#1b1400");
        static readonly Color Good = Hex("#39c172");
        static readonly Color Bad = Hex("#ef4d43");
        static readonly Color ButtonFill = new Color(0.12f, 0.18f, 0.3f, 1f);

        // The match waits for this screen: it turns off the match's own start before the scene loads.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void HoldMatch() { MatchController.AutoStart = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<SquadScreen>() == null && FindFirstObjectByType<MatchController>() == null)
                new GameObject("Squad").AddComponent<SquadScreen>();
        }

        struct Row
        {
            public Image Bg, LikeDot, Tier;
            public Text Num, Tag, Name, Role, Pos, Cr, Value;
        }

        Font font;
        RectTransform safe, content;
        int region, opponent = 1, ground;
        Squad xi;
        readonly Row[] starterRows = new Row[11];
        readonly Row[] reserveRows = new Row[Squad.ReserveCount];
        Text regionText, opponentText, groundText, groundCaption, rating, partnerships, balance, bowlers, status;
        Image regionKit, opponentKit, playFill;
        Text playText;
        bool selStarter;
        int sel = -1;

        // For tests and other screens.
        public Squad Xi { get { return xi; } }
        public string Region { get { return StarterSet.Franchises[region]; } }

        void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UnityEngine.Rendering.DebugManager.instance.enableRuntimeUI = false;
            EnsureEventSystem();
            Build();
            PickRegion(0);
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        // ---------- actions ----------

        void PickRegion(int r)
        {
            int n = StarterSet.Franchises.Length;
            region = (r % n + n) % n;
            if (opponent == region) opponent = (region + 1) % n;
            xi = StarterSet.DefaultXi(StarterSet.Franchises[region]);
            sel = -1;
            Refresh();
        }

        void PickOpponent(int step)
        {
            int n = StarterSet.Franchises.Length;
            do opponent = ((opponent + step) % n + n) % n; while (opponent == region);
            Refresh();
        }

        void PickGround(int step)
        {
            int n = MatchData.Stadiums.Length;
            ground = ((ground + step) % n + n) % n;
            Refresh();
        }

        void Tap(bool starter, int i)
        {
            if (sel < 0) { selStarter = starter; sel = i; }
            else if (selStarter == starter && sel == i) sel = -1;
            else { xi.Swap(selStarter, sel, starter, i); sel = -1; }
            Refresh();
        }

        void BestXi() { PickRegion(region); }

        void Play()
        {
            if (!xi.IsValid) return;
            Stadium st = MatchData.Stadiums[ground];
            PitchType pitch = CardTeams.PitchOf(st);
            string opp = StarterSet.Franchises[opponent];
            MatchController.StartTeam = CardTeams.ToMatchTeam(xi, Region, pitch);
            MatchController.StartOpponent = CardTeams.ToMatchTeam(StarterSet.DefaultXi(opp), opp, pitch);
            MatchController.StartGround = st;
            new GameObject("Match").AddComponent<MatchController>();
            new GameObject("HUD").AddComponent<MatchHud>();
            Destroy(gameObject);
        }

        // ---------- showing ----------

        PitchType Pitch { get { return CardTeams.PitchOf(MatchData.Stadiums[ground]); } }

        void Refresh()
        {
            string reg = StarterSet.Franchises[region], opp = StarterSet.Franchises[opponent];
            regionText.text = reg;
            regionKit.color = Hex(CardTeams.KitFor(reg).Shirt);
            opponentText.text = opp;
            opponentKit.color = Hex(CardTeams.KitFor(opp).Shirt);
            Stadium st = MatchData.Stadiums[ground];
            groundText.text = st.Name;
            groundCaption.text = "GROUND  ·  " + PitchName(Pitch).ToUpperInvariant();

            for (int i = 0; i < 11; i++) Fill(starterRows[i], xi.Starters[i], i, true);
            for (int i = 0; i < Squad.ReserveCount; i++) Fill(reserveRows[i], xi.Reserves[i], i, false);

            bool valid = xi.IsValid;
            rating.text = valid ? xi.XiRating.ToString() : "--";
            int p = xi.Partnerships;
            int pb = p >= 4 ? 2 : p >= 2 ? 1 : 0;
            partnerships.text = "Partnerships: " + p + (pb > 0 ? "   (+" + pb + ")" : "");
            balance.text = "Balanced attack: " + (xi.BalancedAttack ? "yes   (+1)" : "no");
            balance.color = xi.BalancedAttack ? Good : Dim;
            int need = xi.Format.BowlersNeeded;
            bowlers.text = "Bowling options: " + xi.BowlingOptions + " of " + need + " needed";
            bowlers.color = xi.BowlingOptions >= need ? Ink : Bad;
            if (sel >= 0) status.text = "Now tap the player to swap with.";
            else if (!valid) status.text = xi.BowlingOptions < need
                ? "Crease 5s: each bowler bowls 1 over, so pick " + need + " who can bowl."
                : "Every slot needs a different player.";
            else status.text = "Tap a player, then another, to swap them.";
            status.color = valid || sel >= 0 ? Dim : Bad;
            playFill.color = valid ? Accent : ButtonFill;
            playText.color = valid ? AccentInk : Dim;
        }

        void Fill(Row r, OwnedCard c, int i, bool starter)
        {
            bool selected = sel == i && selStarter == starter;
            r.Bg.color = selected ? RowSel : RowCol;
            if (c == null)
            {
                r.Name.text = "(empty)"; r.Role.text = r.Pos.text = r.Cr.text = r.Value.text = "";
                return;
            }
            r.Name.text = c.Def.Name;
            r.Role.text = RoleName(c.Def);
            r.Pos.text = c.Def.Position == BatPosition.None ? "Tail" : c.Def.Position.ToString();
            r.Cr.text = c.Cr.ToString();
            r.Tier.color = TierColor(c.Def.Tier);
            bool likes = c.Def.Likes == Pitch;
            r.LikeDot.color = likes ? Good : new Color(1, 1, 1, 0.12f);
            if (starter)
            {
                int v = xi.SlotValue(i), loss = c.Cr - v;
                r.Value.text = loss > 0 ? v + "  (-" + loss + ")" : v.ToString();
                r.Value.color = loss > 0 ? Bad : Ink;
            }
            else r.Value.text = "";
        }

        static string SlotTag(int i)
        {
            switch (Squad.Slots[i])
            {
                case SlotType.Keeper: return "WK";
                case SlotType.AllRounder: return "AR";
                case SlotType.Bowling: return "BOWL";
                default: return i <= 1 ? "OPEN" : i <= 3 ? "MID" : "FIN";
            }
        }

        static string RoleName(CardDef d)
        {
            switch (d.Role)
            {
                case CardRole.Batter: return "Batter";
                case CardRole.Keeper: return "Keeper";
                case CardRole.PaceBowler: return "Pace";
                case CardRole.SpinBowler: return "Spin";
                default: return d.BowlsSpin ? "All-r (spin)" : "All-r (pace)";
            }
        }

        static string PitchName(PitchType p)
        {
            switch (p)
            {
                case PitchType.Green: return "Green pitch";
                case PitchType.Dusty: return "Dusty pitch";
                default: return "Flat pitch";
            }
        }

        static Color TierColor(Tier t)
        {
            switch (t)
            {
                case Tier.Club: return Hex("#b08d57");
                case Tier.County: return Hex("#c0c7d4");
                case Tier.Test: return Hex("#ffc233");
                case Tier.Star: return Hex("#7fe3d2");
                default: return Hex("#ff6ad5");
            }
        }

        // ---------- building ----------

        void Build()
        {
            var root = new GameObject("Squad Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, Ref);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var bg = Img(root.transform, "Background", null, Back, false);
            Stretch(bg.rectTransform);

            safe = Node(root.transform, "Safe area");
            Stretch(safe);
            Rect sa = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                safe.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
                safe.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            }

            // Everything sits in a 1920-wide area centred on the screen, so wide phones get even margins.
            content = Node(safe, "Content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = new Vector2(1920, Ref);

            // Header: title and three pickers
            Label(content, "Title", "Pick your XI", 44, Ink, TextAnchor.MiddleLeft, TL(40, -30, 420, 70), FontStyle.Bold);
            Picker("Team", "Your team", TL(470, -24, 470, 82), out regionText, out regionKit, () => PickRegion(region - 1), () => PickRegion(region + 1));
            Picker("Opponent", "Opponent", TL(960, -24, 430, 82), out opponentText, out opponentKit, () => PickOpponent(-1), () => PickOpponent(1));
            Image unused;
            groundCaption = Picker("Ground", "Ground", TL(1410, -24, 470, 82), out groundText, out unused, () => PickGround(-1), () => PickGround(1));
            unused.gameObject.SetActive(false);
            groundText.rectTransform.anchoredPosition = new Vector2(76, -30);

            // Starting XI
            var left = Panel("Starting XI", TL(40, -130, 1140, 60 + RowH * 11 + 20));
            Header(left, true);
            for (int i = 0; i < 11; i++)
            {
                int k = i;
                starterRows[i] = MakeRow(left, "Starter " + (i + 1), -60 - i * RowH, true, (i + 1).ToString(), SlotTag(i), () => Tap(true, k));
            }

            // Reserves
            var right = Panel("Reserves", TL(1210, -130, 670, 60 + RowH * Squad.ReserveCount + 20));
            Header(right, false);
            for (int i = 0; i < Squad.ReserveCount; i++)
            {
                int k = i;
                reserveRows[i] = MakeRow(right, "Reserve " + (i + 1), -60 - i * RowH, false, "R" + (i + 1), "", () => Tap(false, k));
            }

            // Summary and buttons
            float top = -130 - (60 + RowH * Squad.ReserveCount + 20) - 20;
            var sum = Panel("Summary", TL(1210, top, 670, 330));
            Label(sum, "Rating label", "XI RATING", 22, Dim, TextAnchor.UpperLeft, TL(24, -18, 300, 30), FontStyle.Bold);
            rating = Label(sum, "XI Rating", "--", 96, Accent, TextAnchor.UpperLeft, TL(20, -44, 220, 110), FontStyle.Bold);
            partnerships = Label(sum, "Partnerships", "", 26, Ink, TextAnchor.MiddleLeft, TL(260, -40, 400, 40));
            balance = Label(sum, "Balance", "", 26, Ink, TextAnchor.MiddleLeft, TL(260, -84, 400, 40));
            bowlers = Label(sum, "Bowlers", "", 26, Ink, TextAnchor.MiddleLeft, TL(260, -128, 400, 40));
            status = Label(sum, "Status", "", 24, Dim, TextAnchor.UpperLeft, TL(24, -176, 620, 64));

            var best = Btn(sum, "Squad Best XI button", "Best XI", TL(24, -250, 220, 64), ButtonFill, Ink, BestXi);
            best.GetComponent<Image>();
            var play = Btn(sum, "Squad Play button", "Play", TL(268, -250, 378, 64), Accent, AccentInk, Play);
            playFill = play.GetComponent<Image>();
            playText = play.GetComponentInChildren<Text>();
        }

        void Header(RectTransform panel, bool starters)
        {
            const float y = -14;
            Color c = Dim;
            if (starters)
            {
                Label(panel, "h#", "#", 20, c, TextAnchor.MiddleLeft, TL(24, y, 40, 36));
                Label(panel, "hSlot", "SLOT", 20, c, TextAnchor.MiddleLeft, TL(70, y, 90, 36));
                Label(panel, "hValue", "IN SLOT", 20, c, TextAnchor.MiddleLeft, TL(950, y, 160, 36));
            }
            if (starters)
            {
                Label(panel, "hName", "PLAYER", 20, c, TextAnchor.MiddleLeft, TL(170, y, 300, 36));
                Label(panel, "hRole", "ROLE", 20, c, TextAnchor.MiddleLeft, TL(510, y, 180, 36));
                Label(panel, "hPos", "BATS", 20, c, TextAnchor.MiddleLeft, TL(690, y, 120, 36));
                Label(panel, "hCr", "CR", 20, c, TextAnchor.MiddleLeft, TL(856, y, 60, 36));
            }
            else
            {
                Label(panel, "hName", "RESERVES", 20, c, TextAnchor.MiddleLeft, TL(72, y, 260, 36));
                Label(panel, "hRole", "ROLE", 20, c, TextAnchor.MiddleLeft, TL(362, y, 160, 36));
                Label(panel, "hCr", "CR", 20, c, TextAnchor.MiddleLeft, TL(578, y, 60, 36));
            }
        }

        Row MakeRow(RectTransform panel, string name, float y, bool starter, string num, string tag, System.Action onTap)
        {
            var r = new Row();
            var go = Img(panel, name, UiSprites.Rounded, RowCol, true);
            Place(go.rectTransform, TL(12, y, (starter ? 1140 : 670) - 24, RowH - 8));
            r.Bg = go;
            go.gameObject.AddComponent<PressButton>().OnPress = onTap;
            var t = go.rectTransform;
            // Starter columns: num, slot, name, role, bats, tier, CR, likes pitch, value in slot.
            // Reserve columns: num, name, role, tier, CR, likes pitch (bats is left out to fit).
            float xName = starter ? 158 : 60, xRole = starter ? 498 : 350, xTier = starter ? 798 : 520;
            r.Num = Label(t, "Num", num, 24, Dim, TextAnchor.MiddleLeft, TL(12, 0, 50, RowH - 8));
            if (starter) r.Tag = Label(t, "Tag", tag, 20, Accent, TextAnchor.MiddleLeft, TL(58, 0, 90, RowH - 8), FontStyle.Bold);
            r.Name = Label(t, "Name", "", 28, Ink, TextAnchor.MiddleLeft, TL(xName, 0, 290, RowH - 8), FontStyle.Bold);
            r.Role = Label(t, "Role", "", 24, Dim, TextAnchor.MiddleLeft, TL(xRole, 0, 175, RowH - 8));
            r.Pos = Label(t, "Pos", "", 24, Dim, TextAnchor.MiddleLeft, starter ? TL(678, 0, 120, RowH - 8) : TL(0, 0, 1, 1));
            if (!starter) r.Pos.gameObject.SetActive(false);
            r.Tier = Img(t, "Tier", UiSprites.Circle, Color.white, false);
            Place(r.Tier.rectTransform, TL(xTier, -9, 38, 38));
            r.Cr = Label(t, "Cr", "", 28, Ink, TextAnchor.MiddleLeft, TL(xTier + 46, 0, 60, RowH - 8), FontStyle.Bold);
            r.LikeDot = Img(t, "Likes pitch", UiSprites.Circle, Good, false);
            Place(r.LikeDot.rectTransform, TL(xTier + 106, -20, 16, 16));
            if (starter) r.Value = Label(t, "Value", "", 26, Ink, TextAnchor.MiddleLeft, TL(950, 0, 160, RowH - 8), FontStyle.Bold);
            else r.Value = Label(t, "Value", "", 1, Ink, TextAnchor.MiddleLeft, TL(0, 0, 1, 1));
            return r;
        }

        Text Picker(string name, string caption, Rect r, out Text value, out Image kit, System.Action prev, System.Action next)
        {
            var box = Panel(name + " picker", r);
            var cap = Label(box, "Caption", caption.ToUpperInvariant(), 18, Dim, TextAnchor.UpperLeft, TL(76, -8, 300, 26), FontStyle.Bold);
            kit = Img(box, "Kit", UiSprites.Circle, Color.white, false);
            Place(kit.rectTransform, TL(76, -42, 22, 22));
            value = Label(box, "Value", "", 28, Ink, TextAnchor.MiddleLeft, TL(106, -30, r.width - 190, 46), FontStyle.Bold);
            Btn(box, name + " prev", "<", TL(10, -11, 58, 60), ButtonFill, Ink, prev);
            Btn(box, name + " next", ">", TL(r.width - 68, -11, 58, 60), ButtonFill, Ink, next);
            return cap;
        }

        // ---------- small helpers ----------

        // A rect from the top-left corner: x right, y down (negative), width, height.
        static Rect TL(float x, float y, float w, float h) { return new Rect(x, y, w, h); }

        static void Place(RectTransform t, Rect r)
        {
            t.anchorMin = t.anchorMax = new Vector2(0, 1);
            t.pivot = new Vector2(0, 1);
            t.anchoredPosition = new Vector2(r.x, r.y);
            t.sizeDelta = new Vector2(r.width, r.height);
        }

        static void Stretch(RectTransform t)
        {
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
        }

        static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        RectTransform Panel(string name, Rect r)
        {
            var img = Img(content, name, UiSprites.Rounded, PanelCol, false);
            Place(img.rectTransform, r);
            return img.rectTransform;
        }

        static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align, Rect r, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Place(t.rectTransform, r);
            return t;
        }

        RectTransform Btn(Transform parent, string name, string text, Rect r, Color fill, Color ink, System.Action onPress)
        {
            var img = Img(parent, name, UiSprites.Rounded, fill, true);
            Place(img.rectTransform, r);
            img.gameObject.AddComponent<PressButton>().OnPress = onPress;
            Label(img.rectTransform, "Label", text, 30, ink, TextAnchor.MiddleCenter, TL(0, 0, r.width, r.height), FontStyle.Bold);
            return img.rectTransform;
        }

        static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
    }
}
