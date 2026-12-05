// First playable slice in Unity: one innings of batting against the AI side's bowlers.
// Everything on screen is built from primitives at start-up, so the slice needs no art assets.
// It never decides an outcome itself; it asks CricketSim, exactly as it would ask a server.
// Placeholder parts, to be replaced: the block figures (by rigged models and animation clips)
// and the immediate-mode HUD (by a proper UI).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Crease.Sim;
using Crease.Data;
using Crease.Game.Presentation;

namespace Crease.Game
{
    public sealed class MatchController : MonoBehaviour
    {
        const float RunUp = 1.7f;
        const int Overs = 5, MaxWkts = 10;

        enum Phase { Bowling, Hit, Through, Result, Over }

        // Builds the match in whatever scene is open, so pressing Play is all it takes.
        // A screen that comes first (the squad screen) sets AutoStart to false and creates the match itself.
        public static bool AutoStart = true;
        // Teams and ground for the next match; null means the built-in demo teams.
        public static Team StartTeam, StartOpponent;
        public static Stadium StartGround;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!AutoStart) return;
            if (FindFirstObjectByType<MatchController>() == null) new GameObject("Match").AddComponent<MatchController>();
        }

        // The match model uses z from bowler (0) to batter (18.9). Unity is left-handed, so z is
        // flipped to keep the off side on the right of the screen when viewed from behind the batter.
        static Vector3 ToWorld(Vec3 p) { return new Vector3((float)p.X, (float)p.Y, -(float)p.Z); }
        static Vector3 W(double x, double y, double z) { return new Vector3((float)x, (float)y, -(float)z); }

        Team user, opp;
        Stadium stadium;
        Difficulty diff;
        uint seed;

        int runs, wkts, balls, striker, fours, sixes, perfect;
        readonly List<string> over = new List<string>();

        Delivery d;
        Bowler bowler;
        Player bowlerInfo, batterInfo;
        ShotInput input;
        ShotResult res;
        Phase phase;
        double t;            // game time since release, seconds
        float hitT, wait, stopped, broken;
        bool loft;

        Material baseMat;
        Camera cam;
        Transform ball, bounceMark;
        PlayerRig batterRig, bowlerRig;
        Vector3 bowlerRootSim;          // bowler's feet at the moment of release, in match model coordinates
        Transform[] stumps;
        Vector3 camLook;

        // Read-only view of the match, used by the HUD (Crease.UI) and by automated play tests.
        // The HUD reads these every frame; it never changes match state except through the methods below.
        public Team BattingTeam { get { return user; } }
        public Team FieldingTeam { get { return opp; } }
        public Stadium Ground { get { return stadium; } }
        public int TotalOvers { get { return Overs; } }
        public int Runs { get { return runs; } }
        public int Wickets { get { return wkts; } }
        public int Balls { get { return balls; } }
        public int Fours { get { return fours; } }
        public int Sixes { get { return sixes; } }
        public int PerfectShots { get { return perfect; } }
        public IList<string> ThisOver { get { return over; } }
        public Player Batter { get { return batterInfo; } }
        public Player CurrentBowler { get { return bowlerInfo; } }
        public bool InningsOver { get { return phase == Phase.Over; } }
        public bool Loft { get { return loft; } }

        // The result of the ball just played, or null while the ball is on its way.
        public ShotResult LastResult { get { return res; } }
        public double SpeedKmh { get { return d.SpeedKmh; } }
        public string DeliveryType { get { return d.Type; } }
        public float TimeScale { get { return (float)diff.Speed; } }
        // Timing error at which a shot stops being an edge and becomes a miss, for the timing meter.
        public double MissWindow { get { return CricketSim.WindowEdge * batterInfo.Batting.Timing * diff.Assist; } }
        public double PerfectWindow { get { return CricketSim.WindowPerfect * batterInfo.Batting.Timing * diff.Assist; } }
        public double GoodWindow { get { return CricketSim.WindowGood * batterInfo.Batting.Timing * diff.Assist; } }
        // The shot assist suggestion, once the ball has been released, on difficulties that allow it.
        public bool HasHint { get { return diff.ShotAssist && phase == Phase.Bowling && input == null && t > 0; } }

        public float HitTime { get { return res != null && res.Hit != null ? hitT : 0f; } }
        public bool CanPlay { get { return phase == Phase.Bowling && input == null && t >= -0.25; } }
        public double TimeToContact { get { return d.Tc - t; } }
        public Shot Suggested { get { return CricketSim.SuggestShot(d); } }
        public void PlayShot(Shot shot) { Press(shot); }
        public void ToggleLoft() { loft = !loft; }
        public void Restart() { NewMatch(); }

        void Awake()
        {
            user = StartTeam ?? MatchData.Teams[0]; opp = StartOpponent ?? MatchData.Teams[1];
            stadium = StartGround ?? MatchData.Stadiums[0]; diff = MatchData.Difficulties[1];
            BuildWorld();
            NewMatch();
        }

        // ---------- world ----------

        Transform Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            // The material asset is used so shapes render correctly in player builds (see CreaseAssets.cs).
            if (baseMat == null) baseMat = Resources.Load<Material>("Crease/PlaceholderLit");
            if (baseMat == null) baseMat = r.sharedMaterial;
            r.material = new Material(baseMat) { color = color };
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            return go.transform;
        }

        static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        void BuildWorld()
        {
            float R = (float)stadium.Boundary;
            Vector3 centre = W(0, 0, CricketSim.ContactZ);
            float mid = (float)(CricketSim.StumpsZ - 1.22) / 2f;

            Transform pitch = Prim(PrimitiveType.Cube, "Pitch", W(0, 0, mid), new Vector3(3.05f, 0.02f, 24f), Hex("#cbb786"));
            var look = StadiumBuilder.DayLook();
            var unlit = Resources.Load<Material>("Crease/PlaceholderUnlit");
            StadiumBuilder.Build(transform, centre, R, baseMat, unlit != null ? unlit : baseMat, look, pitch);
            foreach (double z in new[] { -1.22, 0.0, CricketSim.StumpsZ - 1.22, CricketSim.StumpsZ })
                Prim(PrimitiveType.Cube, "Crease", W(0, 0.012, z), new Vector3(z == 0.0 || z == CricketSim.StumpsZ - 1.22 ? 3.66f : 2.64f, 0.005f, 0.05f), Color.white);

            stumps = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.115f;
                Prim(PrimitiveType.Cylinder, "StumpFar", W(x, 0.355, -1.22), new Vector3(0.038f, 0.355f, 0.038f), Hex("#f2e6c4"));
                var pivot = new GameObject("StumpPivot").transform;      // pivot at the base so a broken stump tips over
                pivot.SetParent(transform, false);
                pivot.localPosition = W(x, 0, CricketSim.StumpsZ);
                Prim(PrimitiveType.Cylinder, "Stump", new Vector3(0, 0.355f, 0), new Vector3(0.038f, 0.355f, 0.038f), Hex("#f2e6c4"), pivot);
                stumps[i] = pivot;
            }

            // Boundary rope.
            var rope = new GameObject("Rope").AddComponent<LineRenderer>();
            rope.transform.SetParent(transform, false);
            rope.loop = true; rope.positionCount = 120; rope.widthMultiplier = 0.3f; rope.useWorldSpace = true;
            rope.material = new Material(baseMat) { color = Color.white };
            for (int i = 0; i < 120; i++)
            {
                float a = i / 120f * Mathf.PI * 2f;
                rope.SetPosition(i, centre + new Vector3(Mathf.Sin(a) * R, 0.1f, Mathf.Cos(a) * R));
            }

            // Players: everyone uses the same jointed rig (Presentation/PlayerRig.cs).
            batterRig = new PlayerRig(transform, baseMat, "Batter");
            bowlerRig = new PlayerRig(transform, baseMat, "Bowler");
            Player[] fielders = System.Array.FindAll(opp.Players, p => p.Role != Role.Keeper);
            float[,] spots = { { 2.3f, 22.6f }, { 22, 16 }, { 19, 2 }, { 9, -11 }, { -9, -11 }, { -21, 5 }, { -20, 20 } };
            var places = new List<Vector2>();
            for (int i = 0; i < spots.GetLength(0); i++) places.Add(new Vector2(spots[i, 0], spots[i, 1]));
            foreach (float phi in new[] { 0.3f, -0.3f }) places.Add(new Vector2(Mathf.Sin(phi) * R * 0.86f, (float)CricketSim.ContactZ - Mathf.Cos(phi) * R * 0.86f));
            for (int i = 0; i < places.Count; i++)
            {
                Vector2 p = places[i];
                float yaw = Mathf.Atan2(-p.x, (float)CricketSim.ContactZ - p.y) * Mathf.Rad2Deg;      // face the batter's end
                Player who = fielders[i % fielders.Length];
                StaticRig("Fielder", who, opp.Kit, RigRole.Fielder, "ready", new Vector3(p.x, 0, p.y), yaw);
            }
            Player keeper = System.Array.Find(opp.Players, p => p.Role == Role.Keeper);
            StaticRig("Keeper", keeper, opp.Kit, RigRole.Keeper, "crouch", new Vector3(0.75f, 0, 21.2f), 180f);
            var umpire = new Player { Name = "Umpire", Height = 1.78, Build = 1.05, Skin = "#b07a52", Hair = "#555555" };
            StaticRig("Umpire", umpire, opp.Kit, RigRole.Umpire, "idle", new Vector3(0, 0, -3.6f), 0f);

            ball = Prim(PrimitiveType.Sphere, "Ball", Vector3.zero, Vector3.one * 0.094f, Hex("#b3161c"));
            bounceMark = Prim(PrimitiveType.Cylinder, "BounceMark", Vector3.zero, new Vector3(0.17f, 0.002f, 0.17f), Hex("#3a2a18"));

            cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#8fc3ee");
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 900f; cam.fieldOfView = 32f;
            cam.transform.position = new Vector3(0.6f, 4.3f, -26.4f);
            camLook = new Vector3(0, 0.55f, -11.5f);
            Atmosphere.Apply(transform, cam, look);
        }

        // A rig that holds one pose for the whole match. simPos and yaw are in match model coordinates.
        void StaticRig(string name, Player who, Kit kit, RigRole role, string pose, Vector3 simPos, float yaw)
        {
            var rig = new PlayerRig(transform, baseMat, name);
            rig.SetLook(who, kit, role);
            rig.Apply(Skeleton.Solve(Skeleton.Poses[pose], (float)who.Height, (float)who.Build, simPos, yaw), Facing(yaw));
        }

        // The direction a yaw (match model degrees) faces, in Unity world space.
        static Vector3 Facing(float yaw) { float r = yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(r), 0, -Mathf.Cos(r)); }

        // ---------- match ----------

        void NewMatch()
        {
            seed = (uint)(System.DateTime.UtcNow.Ticks & 0x7fffffff);
            runs = wkts = balls = striker = fours = sixes = perfect = 0;
            over.Clear();
            StartBall();
        }

        void StartBall()
        {
            bowlerInfo = System.Array.FindAll(opp.Players, p => p.Role == Role.Bowler)[(balls / 6) % opp.Bowlers.Length];
            bowler = CricketSim.ApplyPitch(bowlerInfo.Bowling, stadium.Pitch);
            batterInfo = user.Players[Mathf.Min(striker, user.Players.Length - 1)];
            d = CricketSim.MakeDelivery(CricketSim.BallSeed(seed, balls), bowler);
            t = -RunUp; input = null; res = null; phase = Phase.Bowling;
            hitT = wait = stopped = broken = 0;
            batterRig.SetLook(batterInfo, user.Kit, RigRole.Batter);
            bowlerRig.SetLook(bowlerInfo, opp.Kit, RigRole.Bowler);
            // Place the bowler so the bowling hand is exactly at the release point when t = 0.
            Joints rel = Skeleton.Solve(Skeleton.Poses["release"], (float)bowlerInfo.Height, (float)bowlerInfo.Build, Vector3.zero, 0);
            bowlerRootSim = new Vector3((float)d.X0 - rel.RHa.x, 0, rel.RHa.z);      // rel is in Unity space: its z is the negated model z
        }

        void Press(Shot shot)
        {
            if (phase != Phase.Bowling || input != null || t < -0.25) return;
            input = new ShotInput { Shot = shot, Loft = loft, TapT = t };
        }

        void Resolve()
        {
            res = CricketSim.ResolveShot(d, input, batterInfo.Batting, stadium.Boundary, diff.Assist);
            runs += res.Runs; balls++;
            if (res.IsWicket) wkts++;
            if (res.Runs == 4) fours++;
            if (res.Runs == 6) sixes++;
            if (res.Tier == Tier.Perfect) perfect++;
            over.Add(res.IsWicket ? "W" : res.Runs.ToString());
            phase = res.Hit != null ? Phase.Hit : Phase.Through;
        }

        void FinishBall()
        {
            if (res.IsWicket) striker++;
            if (balls % 6 == 0) over.Clear();
            if (balls >= Overs * 6 || wkts >= MaxWkts) { phase = Phase.Over; return; }
            StartBall();
        }

        void Update()
        {
            ReadKeys();
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (phase == Phase.Result)
            {
                wait += dt;
                if (res.Outcome == Outcome.Bowled) broken = Mathf.Min(1, broken + dt * 3.5f);
                if (wait > 1.7f) FinishBall();
            }
            else if (phase != Phase.Over)
            {
                t += dt * diff.Speed;
                if (res == null && t >= d.Tc) Resolve();
                if (phase == Phase.Hit)
                {
                    hitT += dt;
                    double dist; CricketSim.HitPos(res.Hit, hitT, out dist);
                    if (res.Hit.StopAt.HasValue && dist >= res.Hit.StopAt.Value) stopped += dt;
                    double settle = res.Hit.T + res.Hit.Vh * CricketSim.RollKeep / CricketSim.RollDecel;
                    if (hitT > System.Math.Min(settle, 4.0) || stopped > 0.5f) { phase = Phase.Result; wait = 0; }
                }
                else if (phase == Phase.Through)
                {
                    if (res.Outcome == Outcome.Bowled && t >= d.Ts) broken = Mathf.Min(1, broken + dt * 3.5f);
                    if (t > d.Ts + 0.25) { phase = Phase.Result; wait = 0; }
                }
            }
            Pose(dt);
        }

        void ReadKeys()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.aKey.wasPressedThisFrame) Press(Shot.Pull);
            if (k.sKey.wasPressedThisFrame) Press(Shot.Flick);
            if (k.wKey.wasPressedThisFrame) Press(Shot.Straight);
            if (k.dKey.wasPressedThisFrame) Press(Shot.Cover);
            if (k.eKey.wasPressedThisFrame) Press(Shot.Cut);
            if (k.spaceKey.wasPressedThisFrame) Press(Shot.Defend);
            if (k.lKey.wasPressedThisFrame) loft = !loft;
            if (k.enterKey.wasPressedThisFrame && phase == Phase.Over) NewMatch();
        }

        // ---------- placing things each frame ----------

        void Pose(float dt)
        {
            if (d == null) return;
            float tf = (float)t;

            // Bowler runs in and bowls; the bowling hand reaches the release point at t = 0.
            float bz = tf < 0 ? tf * 5.2f : Mathf.Min(tf, 0.7f) * 2.4f;
            Joints bj = Skeleton.Solve(Skeleton.BowlingAction(tf), (float)bowlerInfo.Height, (float)bowlerInfo.Build, bowlerRootSim + new Vector3(0, 0, bz), 0);
            bowlerRig.Apply(bj, Facing(0));
            Vector3 hand = bj.RHa;

            // Batter: stance, backlift as the ball is released, then the chosen shot.
            Presentation.Pose bp0;
            if (tf < 0) bp0 = Skeleton.Poses["stance"];
            else if (input == null) bp0 = Skeleton.Blend("stance", "backlift", Skeleton.Ease(tf / 0.2f));
            else
            {
                Presentation.Pose lifted = Skeleton.Blend("stance", "backlift", Skeleton.Ease((float)input.TapT / 0.2f));
                string[] shotPose = { "drive", "offside", "offside", "legside", "legside", "block" };      // indexed by Shot
                bp0 = Skeleton.Blend(lifted, Skeleton.Poses[shotPose[(int)input.Shot]], Skeleton.Ease((float)((t - input.TapT) / CricketSim.SwingLead)));
            }
            batterRig.Apply(Skeleton.Solve(bp0, (float)batterInfo.Height, (float)batterInfo.Build, new Vector3(-0.42f, 0, (float)CricketSim.StumpsZ - 1.25f), 90f), new Vector3(-0.15f, 0, 1f));

            // Ball.
            Vector3 bp;
            if (t < 0) bp = hand;
            else if (res != null && res.Hit != null) { double s; bp = ToWorld(CricketSim.HitPos(res.Hit, hitT, out s)); }
            else if (res != null && res.Outcome == Outcome.Bowled) bp = ToWorld(CricketSim.BallPos(d, System.Math.Min(t, d.Ts)));
            else bp = ToWorld(CricketSim.BallPos(d, t));
            bp.y = Mathf.Max(bp.y, 0.047f);
            ball.localPosition = bp;

            bounceMark.gameObject.SetActive(t > d.Tb);
            bounceMark.localPosition = W(d.BounceX, 0.012, d.Zb);
            for (int i = 0; i < 3; i++)
                stumps[i].localRotation = Quaternion.Euler(-broken * (32f + i * 12f), 0, (i - 1) * 22f * broken);

            // Camera: behind the batter, then following the ball after a hit.
            Vector3 eye = new Vector3(0.6f, 4.3f, -26.4f), look = new Vector3(0, 0.55f, -11.5f);
            float fov = 32f;
            if (res != null && res.Hit != null)
            {
                float dist = new Vector2(bp.x, bp.z + (float)CricketSim.ContactZ).magnitude;
                look = new Vector3(bp.x, Mathf.Max(0.5f, bp.y * 0.7f), bp.z);
                eye = new Vector3(0.6f + bp.x * 0.22f, 5f + dist * 0.1f, -27f - Mathf.Max(0, -bp.z - (float)CricketSim.ContactZ) * 0.6f);
                fov = 32f - Mathf.Min(8f, dist * 0.12f);
            }
            float kc = 1f - Mathf.Exp(-dt * 4.5f);
            cam.transform.position = Vector3.Lerp(cam.transform.position, eye, kc);
            camLook = Vector3.Lerp(camLook, look, kc);
            cam.transform.LookAt(camLook);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, kc);
        }

        // The score card, result banner, timing meter and shot buttons live in Crease.UI (MatchHud.cs).
    }
}
