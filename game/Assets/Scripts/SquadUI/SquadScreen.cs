// Squad screen, shown before the match: pick your region, opponent and ground, set your XI
// (tap a player, then another, to swap them), see each slot's value and the XI Rating, then Play.
// Cards come from the saved profile, so form, caps and nets carry over between matches.
// Rules come from Crease.Cards (docs/GAME_DESIGN.md); this file only shows them.
using Crease.Cards;
using Crease.Data;
using Crease.Game;
using Crease.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Crease.SquadUI
{
    public sealed class SquadScreen : MonoBehaviour
    {
        const float RowH = 64f;

        static readonly Color Back = Ui.Hex("#0b1224");
        static readonly Color PanelCol = new Color(0.055f, 0.086f, 0.153f, 0.96f);
        static readonly Color RowCol = new Color(0.09f, 0.13f, 0.22f, 1f);
        static readonly Color RowSel = new Color(1f, 0.76f, 0.2f, 0.35f);
        static readonly Color Ink = Ui.Hex("#f4f6fb");
        static readonly Color Dim = Ui.Hex("#a9b3c7");
        static readonly Color Accent = Ui.Hex("#ffc233");
        static readonly Color AccentInk = Ui.Hex("#1b1400");
        static readonly Color Good = Ui.Hex("#39c172");
        static readonly Color Bad = Ui.Hex("#ef4d43");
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

        /// <summary>Back from a match: reload the scene (clears the match world) and open the squad screen.</summary>
        public static void Reopen()
        {
            int index = SceneManager.GetActiveScene().buildIndex;
            if (index < 0) { ReopenWithoutReload(); return; }
            SceneManager.sceneLoaded += OpenAfterLoad;
            SceneManager.LoadScene(index);
        }

        /// <summary>Clears the match objects and opens the squad screen in the same scene. Used by play-mode
        /// tests (reloading the scene there would disturb the test runner) and when the scene is not in the build list.</summary>
        public static void ReopenWithoutReload()
        {
            foreach (var m in FindObjectsByType<MatchController>(FindObjectsSortMode.None)) Destroy(m.gameObject);
            foreach (var h in FindObjectsByType<MatchHud>(FindObjectsSortMode.None)) Destroy(h.gameObject);
            foreach (var w in FindObjectsByType<MatchWatcher>(FindObjectsSortMode.None)) Destroy(w.gameObject);
            new GameObject("Squad").AddComponent<SquadScreen>();
        }

        static void OpenAfterLoad(Scene s, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OpenAfterLoad;
            new GameObject("Squad").AddComponent<SquadScreen>();
        }

        struct Row
        {
            public Image Bg, LikeDot, Tier;
            public Text Num, Tag, Name, Role, Pos, Cr, Value;
        }

        Ui ui;
        int region, opponent = 1, ground;
        Squad xi;
        readonly Row[] starterRows = new Row[11];
        readonly Row[] reserveRows = new Row[Squad.ReserveCount];
        Text regionText, opponentText, groundText, groundCaption, wallet, rating, partnerships, balance, bowlers, status;
        Image regionKit, opponentKit, playFill;
        Text playText;
        bool selStarter;
        int sel = -1;

        // For tests and other screens.
        public Squad Xi { get { return xi; } }
        public string Region { get { return StarterSet.Franchises[region]; } }

        void Start()
        {
            UnityEngine.Rendering.DebugManager.instance.enableRuntimeUI = false;
            Build();
            int saved = System.Array.IndexOf(StarterSet.Franchises, ProfileStore.Current.Region);
            PickRegion(saved < 0 ? 0 : saved);
        }

        // ---------- actions ----------

        void PickRegion(int r)
        {
            int n = StarterSet.Franchises.Length;
            region = (r % n + n) % n;
            if (opponent == region) opponent = (region + 1) % n;
            ProfileStore.Current.Region = Region;
            xi = StarterSet.DefaultXi(ProfileStore.Current.Team(Region));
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
            ProfileStore.Save();
            Stadium st = MatchData.Stadiums[ground];
            PitchType pitch = CardTeams.PitchOf(st);
            string opp = StarterSet.Franchises[opponent];
            MatchController.StartTeam = CardTeams.ToMatchTeam(xi, Region, pitch);
            MatchController.StartOpponent = CardTeams.ToMatchTeam(StarterSet.DefaultXi(opp), opp, pitch);
            MatchController.StartGround = st;
            new GameObject("Match").AddComponent<MatchController>();
            new GameObject("HUD").AddComponent<MatchHud>();
            MatchWatcher.Begin(xi, Region);
            Destroy(gameObject);
        }

        // ---------- showing ----------

        PitchType Pitch { get { return CardTeams.PitchOf(MatchData.Stadiums[ground]); } }

        void Refresh()
        {
            string reg = StarterSet.Franchises[region], opp = StarterSet.Franchises[opponent];
            regionText.text = reg;
            regionKit.color = Ui.Hex(CardTeams.KitFor(reg).Shirt);
            opponentText.text = opp;
            opponentKit.color = Ui.Hex(CardTeams.KitFor(opp).Shirt);
            Stadium st = MatchData.Stadiums[ground];
            groundText.text = st.Name;
            groundCaption.text = "GROUND  ·  " + st.PitchName.ToUpperInvariant();   // Hard counts as Flat for pitch liking
            var w = ProfileStore.Current.Wallet;
            wallet.text = w.Get(Currency.Willow) + " Willow   ·   " + w.Get(Currency.NetHours) + " Net Hours   ·   "
                + w.Get(Currency.TourMiles) + " Tour Miles";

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
            // Form shows after the name: green +n when in form, red -n when out of form.
            string formTag = c.Form > 0 ? "  <color=#39c172>+" + c.Form + "</color>" : c.Form < 0 ? "  <color=#ef4d43>" + c.Form + "</color>" : "";
            r.Name.text = c.Def.Name + formTag;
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

        static Color TierColor(Tier t)
        {
            switch (t)
            {
                case Tier.Club: return Ui.Hex("#b08d57");
                case Tier.County: return Ui.Hex("#c0c7d4");
                case Tier.Test: return Ui.Hex("#ffc233");
                case Tier.Star: return Ui.Hex("#7fe3d2");
                default: return Ui.Hex("#ff6ad5");
            }
        }

        // ---------- building ----------

        void Build()
        {
            ui = new Ui(transform, "Squad Canvas", 20);
            var bg = Ui.Img(ui.Canvas.transform, "Background", null, Back, false);
            Ui.Stretch(bg.rectTransform);
            bg.transform.SetAsFirstSibling();
            var c = ui.Content;

            // Header: title, wallet and three pickers
            ui.Label(c, "Title", "Pick your XI", 44, Ink, TextAnchor.MiddleLeft, Ui.TL(40, -18, 420, 60), FontStyle.Bold);
            wallet = ui.Label(c, "Wallet", "", 20, Accent, TextAnchor.MiddleLeft, Ui.TL(42, -78, 420, 30), FontStyle.Bold);
            Picker("Team", "Your team", Ui.TL(470, -24, 470, 82), out regionText, out regionKit, () => PickRegion(region - 1), () => PickRegion(region + 1));
            Picker("Opponent", "Opponent", Ui.TL(960, -24, 430, 82), out opponentText, out opponentKit, () => PickOpponent(-1), () => PickOpponent(1));
            Image unused;
            groundCaption = Picker("Ground", "Ground", Ui.TL(1410, -24, 470, 82), out groundText, out unused, () => PickGround(-1), () => PickGround(1));
            unused.gameObject.SetActive(false);
            groundText.rectTransform.anchoredPosition = new Vector2(76, -30);

            // Starting XI
            var left = ui.Panel(c, "Starting XI", Ui.TL(40, -130, 1140, 60 + RowH * 11 + 20), PanelCol);
            Header(left, true);
            for (int i = 0; i < 11; i++)
            {
                int k = i;
                starterRows[i] = MakeRow(left, "Starter " + (i + 1), -60 - i * RowH, true, (i + 1).ToString(), SlotTag(i), () => Tap(true, k));
            }

            // Reserves
            var right = ui.Panel(c, "Reserves", Ui.TL(1210, -130, 670, 60 + RowH * Squad.ReserveCount + 20), PanelCol);
            Header(right, false);
            for (int i = 0; i < Squad.ReserveCount; i++)
            {
                int k = i;
                reserveRows[i] = MakeRow(right, "Reserve " + (i + 1), -60 - i * RowH, false, "R" + (i + 1), "", () => Tap(false, k));
            }

            // Summary and buttons
            float top = -130 - (60 + RowH * Squad.ReserveCount + 20) - 20;
            var sum = ui.Panel(c, "Summary", Ui.TL(1210, top, 670, 330), PanelCol);
            ui.Label(sum, "Rating label", "XI RATING", 22, Dim, TextAnchor.UpperLeft, Ui.TL(24, -18, 300, 30), FontStyle.Bold);
            rating = ui.Label(sum, "XI Rating", "--", 96, Accent, TextAnchor.UpperLeft, Ui.TL(20, -44, 220, 110), FontStyle.Bold);
            partnerships = ui.Label(sum, "Partnerships", "", 26, Ink, TextAnchor.MiddleLeft, Ui.TL(260, -40, 400, 40));
            balance = ui.Label(sum, "Balance", "", 26, Ink, TextAnchor.MiddleLeft, Ui.TL(260, -84, 400, 40));
            bowlers = ui.Label(sum, "Bowlers", "", 26, Ink, TextAnchor.MiddleLeft, Ui.TL(260, -128, 400, 40));
            status = ui.Label(sum, "Status", "", 24, Dim, TextAnchor.UpperLeft, Ui.TL(24, -176, 620, 64));

            ui.Button(sum, "Squad Best XI button", "Best XI", Ui.TL(24, -250, 220, 64), ButtonFill, Ink, BestXi);
            var play = ui.Button(sum, "Squad Play button", "Play", Ui.TL(268, -250, 378, 64), Accent, AccentInk, Play);
            playFill = play.GetComponent<Image>();
            playText = play.GetComponentInChildren<Text>();
        }

        void Header(RectTransform panel, bool starters)
        {
            const float y = -14;
            Color c = Dim;
            if (starters)
            {
                ui.Label(panel, "h#", "#", 20, c, TextAnchor.MiddleLeft, Ui.TL(24, y, 40, 36));
                ui.Label(panel, "hSlot", "SLOT", 20, c, TextAnchor.MiddleLeft, Ui.TL(70, y, 90, 36));
                ui.Label(panel, "hName", "PLAYER", 20, c, TextAnchor.MiddleLeft, Ui.TL(170, y, 300, 36));
                ui.Label(panel, "hRole", "ROLE", 20, c, TextAnchor.MiddleLeft, Ui.TL(510, y, 180, 36));
                ui.Label(panel, "hPos", "BATS", 20, c, TextAnchor.MiddleLeft, Ui.TL(690, y, 120, 36));
                ui.Label(panel, "hCr", "CR", 20, c, TextAnchor.MiddleLeft, Ui.TL(856, y, 60, 36));
                ui.Label(panel, "hValue", "IN SLOT", 20, c, TextAnchor.MiddleLeft, Ui.TL(950, y, 160, 36));
            }
            else
            {
                ui.Label(panel, "hName", "RESERVES", 20, c, TextAnchor.MiddleLeft, Ui.TL(72, y, 260, 36));
                ui.Label(panel, "hRole", "ROLE", 20, c, TextAnchor.MiddleLeft, Ui.TL(362, y, 160, 36));
                ui.Label(panel, "hCr", "CR", 20, c, TextAnchor.MiddleLeft, Ui.TL(578, y, 60, 36));
            }
        }

        Row MakeRow(RectTransform panel, string name, float y, bool starter, string num, string tag, System.Action onTap)
        {
            var r = new Row();
            var go = Ui.Img(panel, name, UiSprites.Rounded, RowCol, true);
            Ui.Place(go.rectTransform, Ui.TL(12, y, (starter ? 1140 : 670) - 24, RowH - 8));
            r.Bg = go;
            go.gameObject.AddComponent<PressButton>().OnPress = onTap;
            var t = go.rectTransform;
            // Starter columns: num, slot, name (+form), role, bats, tier, CR, likes pitch, value in slot.
            // Reserve columns: num, name (+form), role, tier, CR, likes pitch (bats is left out to fit).
            float xName = starter ? 158 : 60, xRole = starter ? 498 : 350, xTier = starter ? 798 : 520;
            r.Num = ui.Label(t, "Num", num, 24, Dim, TextAnchor.MiddleLeft, Ui.TL(12, 0, 50, RowH - 8));
            if (starter) r.Tag = ui.Label(t, "Tag", tag, 20, Accent, TextAnchor.MiddleLeft, Ui.TL(58, 0, 90, RowH - 8), FontStyle.Bold);
            r.Name = ui.Label(t, "Name", "", 28, Ink, TextAnchor.MiddleLeft, Ui.TL(xName, 0, 330, RowH - 8), FontStyle.Bold);
            r.Name.supportRichText = true;
            r.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
            r.Role = ui.Label(t, "Role", "", 24, Dim, TextAnchor.MiddleLeft, Ui.TL(xRole, 0, 175, RowH - 8));
            r.Pos = ui.Label(t, "Pos", "", 24, Dim, TextAnchor.MiddleLeft, starter ? Ui.TL(678, 0, 120, RowH - 8) : Ui.TL(0, 0, 1, 1));
            if (!starter) r.Pos.gameObject.SetActive(false);
            r.Tier = Ui.Img(t, "Tier", UiSprites.Circle, Color.white, false);
            Ui.Place(r.Tier.rectTransform, Ui.TL(xTier, -9, 38, 38));
            r.Cr = ui.Label(t, "Cr", "", 28, Ink, TextAnchor.MiddleLeft, Ui.TL(xTier + 46, 0, 60, RowH - 8), FontStyle.Bold);
            r.LikeDot = Ui.Img(t, "Likes pitch", UiSprites.Circle, Good, false);
            Ui.Place(r.LikeDot.rectTransform, Ui.TL(xTier + 106, -20, 16, 16));
            if (starter) r.Value = ui.Label(t, "Value", "", 26, Ink, TextAnchor.MiddleLeft, Ui.TL(950, 0, 160, RowH - 8), FontStyle.Bold);
            else r.Value = ui.Label(t, "Value", "", 1, Ink, TextAnchor.MiddleLeft, Ui.TL(0, 0, 1, 1));
            return r;
        }

        Text Picker(string name, string caption, Rect r, out Text value, out Image kit, System.Action prev, System.Action next)
        {
            var box = ui.Panel(ui.Content, name + " picker", r, PanelCol);
            var cap = ui.Label(box, "Caption", caption.ToUpperInvariant(), 18, Dim, TextAnchor.UpperLeft, Ui.TL(76, -8, 300, 26), FontStyle.Bold);
            kit = Ui.Img(box, "Kit", UiSprites.Circle, Color.white, false);
            Ui.Place(kit.rectTransform, Ui.TL(76, -42, 22, 22));
            value = ui.Label(box, "Value", "", 28, Ink, TextAnchor.MiddleLeft, Ui.TL(106, -30, r.width - 190, 46), FontStyle.Bold);
            ui.Button(box, name + " prev", "<", Ui.TL(10, -11, 58, 60), ButtonFill, Ink, prev);
            ui.Button(box, name + " next", ">", Ui.TL(r.width - 68, -11, 58, 60), ButtonFill, Ink, next);
            return cap;
        }
    }
}
