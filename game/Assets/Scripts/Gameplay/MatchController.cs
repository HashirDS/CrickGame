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

namespace Crease.Game
{
    public sealed class MatchController : MonoBehaviour
    {
        const float RunUp = 1.7f;
        const int Overs = 5, MaxWkts = 10;

        enum Phase { Bowling, Hit, Through, Result, Over }

        // Builds the match in whatever scene is open, so pressing Play is all it takes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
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
        Transform ball, batRoot, batPivot, bowlerRoot, bowlerArm, bounceMark;
        Transform[] stumps;
        Renderer batterShirt, bowlerShirt;
        Vector3 camLook;
        string banner = "", timing = "";

        // Read-only view of the match, used by the HUD and by automated play tests.
        public int Runs { get { return runs; } }
        public int Wickets { get { return wkts; } }
        public int Balls { get { return balls; } }
        public float HitTime { get { return res != null && res.Hit != null ? hitT : 0f; } }
        public bool CanPlay { get { return phase == Phase.Bowling && input == null && t >= -0.25; } }
        public double TimeToContact { get { return d.Tc - t; } }
        public Shot Suggested { get { return CricketSim.SuggestShot(d); } }
        public void PlayShot(Shot shot) { Press(shot); }

        void Awake()
        {
            user = MatchData.Teams[0]; opp = MatchData.Teams[1];
            stadium = MatchData.Stadiums[0]; diff = MatchData.Difficulties[1];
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

            Prim(PrimitiveType.Cylinder, "Outfield", centre + Vector3.down * 0.02f, new Vector3(2 * R + 12, 0.01f, 2 * R + 12), Hex("#3f9c48"));
            Prim(PrimitiveType.Cube, "Pitch", W(0, 0, mid), new Vector3(3.05f, 0.02f, 24f), Hex("#cbb786"));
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

            // Boundary rope and a simple ring of stands.
            var rope = new GameObject("Rope").AddComponent<LineRenderer>();
            rope.transform.SetParent(transform, false);
            rope.loop = true; rope.positionCount = 120; rope.widthMultiplier = 0.3f; rope.useWorldSpace = true;
            rope.material = new Material(baseMat) { color = Color.white };
            for (int i = 0; i < 120; i++)
            {
                float a = i / 120f * Mathf.PI * 2f;
                rope.SetPosition(i, centre + new Vector3(Mathf.Sin(a) * R, 0.1f, Mathf.Cos(a) * R));
            }
            for (int i = 0; i < 60; i++)
            {
                float a = i / 60f * Mathf.PI * 2f;
                Transform stand = Prim(PrimitiveType.Cube, "Stand", centre + new Vector3(Mathf.Sin(a) * (R + 16), 7f, Mathf.Cos(a) * (R + 16)),
                                       new Vector3((R + 16) * 2f * Mathf.PI / 60f + 0.2f, 14f, 18f), Hex(i % 2 == 0 ? "#3f6fb0" : "#35609b"));
                stand.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0) * Quaternion.Euler(-28f, 0, 0);
            }
            Prim(PrimitiveType.Cube, "SightScreen", centre + new Vector3(0, 3.4f, R + 4.4f), new Vector3(12f, 6.8f, 0.4f), Hex("#f4f4f0"));

            // Batter: body, head, helmet, and a bat on a pivot at the hands.
            batRoot = new GameObject("Batter").transform; batRoot.SetParent(transform, false);
            batRoot.localPosition = W(-0.42, 0, CricketSim.StumpsZ - 1.25);
            batterShirt = Prim(PrimitiveType.Capsule, "Body", new Vector3(0, 0.9f, 0), new Vector3(0.42f, 0.9f, 0.32f), Color.gray, batRoot).GetComponent<Renderer>();
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0, 1.72f, 0.03f), Vector3.one * 0.25f, Hex("#f2c230"), batRoot);
            batPivot = new GameObject("BatPivot").transform; batPivot.SetParent(batRoot, false);
            batPivot.localPosition = new Vector3(0.36f, 0.95f, 0.12f);
            Prim(PrimitiveType.Cube, "Bat", new Vector3(0, -0.43f, 0), new Vector3(0.108f, 0.86f, 0.045f), Hex("#dcbf85"), batPivot);

            // Bowler: body, head, and a bowling arm on a pivot at the shoulder.
            bowlerRoot = new GameObject("Bowler").transform; bowlerRoot.SetParent(transform, false);
            bowlerShirt = Prim(PrimitiveType.Capsule, "Body", new Vector3(0, 0.95f, 0), new Vector3(0.42f, 0.95f, 0.32f), Color.gray, bowlerRoot).GetComponent<Renderer>();
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0, 1.82f, 0), Vector3.one * 0.24f, Hex("#8f5e3c"), bowlerRoot);
            bowlerArm = new GameObject("ArmPivot").transform; bowlerArm.SetParent(bowlerRoot, false);
            bowlerArm.localPosition = new Vector3(-0.24f, 1.5f, 0);
            Prim(PrimitiveType.Cube, "Arm", new Vector3(0, 0.3f, 0), new Vector3(0.09f, 0.6f, 0.09f), Hex("#8f5e3c"), bowlerArm);

            // Fielders, keeper and umpire stand still for now.
            Color field = Hex(opp.Kit.Shirt);
            float[,] spots = { { 2.3f, 22.6f }, { 22, 16 }, { 19, 2 }, { 9, -11 }, { -9, -11 }, { -21, 5 }, { -20, 20 } };
            for (int i = 0; i < spots.GetLength(0); i++) Figure("Fielder", W(spots[i, 0], 0, spots[i, 1]), field);
            foreach (float phi in new[] { 0.3f, -0.3f })
                Figure("Deep", W(Mathf.Sin(phi) * R * 0.86f, 0, CricketSim.ContactZ - Mathf.Cos(phi) * R * 0.86f), field);
            Figure("Keeper", W(0.25, 0, 21), field, 0.55f);      // crouching
            Figure("Umpire", W(0, 0, -3.6), Hex("#f3f3f3"));

            ball = Prim(PrimitiveType.Sphere, "Ball", Vector3.zero, Vector3.one * 0.094f, Hex("#b3161c"));
            bounceMark = Prim(PrimitiveType.Cylinder, "BounceMark", Vector3.zero, new Vector3(0.17f, 0.002f, 0.17f), Hex("#3a2a18"));

            cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#8fc3ee");
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 900f; cam.fieldOfView = 32f;
            cam.transform.position = new Vector3(0.6f, 3.4f, -25.8f);
            camLook = new Vector3(0, 0.55f, -11.5f);
            if (FindFirstObjectByType<Light>() == null)
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.3f;
                sun.transform.rotation = Quaternion.Euler(52, -35, 0);
            }
        }

        void Figure(string name, Vector3 pos, Color shirt, float height = 1f)
        {
            var root = new GameObject(name).transform; root.SetParent(transform, false); root.localPosition = pos;
            root.localScale = new Vector3(1, height, 1);
            Prim(PrimitiveType.Capsule, "Body", new Vector3(0, 0.9f, 0), new Vector3(0.42f, 0.9f, 0.32f), shirt, root);
            Prim(PrimitiveType.Sphere, "Head", new Vector3(0, 1.75f, 0), Vector3.one * 0.24f, Hex("#a06a43"), root);
        }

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
            banner = ""; timing = "";
            batterShirt.material.color = Hex(user.Kit.Shirt);
            bowlerShirt.material.color = Hex(opp.Kit.Shirt);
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
            banner = res.Text;
            if (res.Err.HasValue)
            {
                int ms = Mathf.RoundToInt((float)(System.Math.Abs(res.Err.Value) / diff.Speed * 1000));
                timing = res.Tier + " · " + ms + " ms " + (res.Err.Value < 0 ? "early" : "late") + (res.Unsuited ? " · wrong shot" : "");
            }
            else timing = "No shot";
        }

        void FinishBall()
        {
            if (res.IsWicket) striker++;
            if (balls % 6 == 0) over.Clear();
            if (balls >= Overs * 6 || wkts >= MaxWkts) { phase = Phase.Over; banner = user.Name + " " + runs + "/" + wkts; return; }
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

            // Bowler runs in, the arm comes over, and the hand is at the release point at t = 0.
            float armLen = 0.6f;
            Vector3 release = W(d.X0, d.H, 0);
            float bz = tf < 0 ? tf * 5.2f : Mathf.Min(tf, 0.7f) * 2.4f;                 // distance along the pitch, towards the batter
            bowlerRoot.localPosition = new Vector3(release.x + 0.24f, 0, release.z - bz);
            float arm = Mathf.Clamp01((tf + 0.3f) / 0.3f);                              // 0 = arm back, 1 = arm straight up at release
            float follow = Mathf.Clamp01(tf / 0.25f);
            bowlerArm.localRotation = Quaternion.Euler(Mathf.Lerp(150f, 0f, arm) - follow * 120f, 0, 0);
            Vector3 hand = bowlerArm.TransformPoint(new Vector3(0, armLen, 0));

            // Bat: stance, backlift, then the swing in the direction of the chosen shot.
            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(tf / 0.2f));
            float angle = Mathf.Lerp(12f, 125f, tf < 0 ? 0 : lift), yaw = 0;
            if (input != null)
            {
                float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01((float)((t - input.TapT) / CricketSim.SwingLead)));
                float from = Mathf.Lerp(12f, 125f, Mathf.SmoothStep(0, 1, Mathf.Clamp01((float)input.TapT / 0.2f)));
                float[] shotYaw = { 0f, 35f, 80f, -35f, -80f, 0f };                      // indexed by Shot
                angle = Mathf.Lerp(from, input.Shot == Shot.Defend ? -8f : -105f, k);
                yaw = shotYaw[(int)input.Shot] * k;
            }
            batPivot.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(angle, 0, 0);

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
            Vector3 eye = new Vector3(0.6f, 3.4f, -25.8f), look = new Vector3(0, 0.55f, -11.5f);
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

        // ---------- HUD (immediate mode, placeholder) ----------

        void OnGUI()
        {
            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = Screen.width / s;
            var big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            var mid = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            var centre = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter, fontSize = 32 };
            var btn = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };

            GUI.Box(new Rect(12, 12, 300, 112), GUIContent.none);
            GUI.Label(new Rect(24, 16, 290, 34), user.Short + "  " + runs + "/" + wkts, big);
            GUI.Label(new Rect(24, 50, 290, 22), "Overs " + (balls / 6) + "." + (balls % 6) + " / " + Overs + "    " + string.Join(" ", over), mid);
            GUI.Label(new Rect(24, 72, 290, 22), batterInfo.Name, mid);
            GUI.Label(new Rect(24, 94, 290, 22), bowlerInfo.Name + " · " + bowlerInfo.Style + (res != null ? " · " + Mathf.RoundToInt((float)d.SpeedKmh) + " km/h" : ""), mid);

            if (banner != "")
            {
                GUI.Box(new Rect(w / 2 - 230, 130, 460, 84), GUIContent.none);
                GUI.Label(new Rect(w / 2 - 230, 134, 460, 44), banner, centre);
                GUI.Label(new Rect(w / 2 - 230, 178, 460, 26), phase == Phase.Over ? fours + " fours · " + sixes + " sixes · " + perfect + " perfect" : timing,
                          new GUIStyle(mid) { alignment = TextAnchor.MiddleCenter });
            }

            if (phase == Phase.Over)
            {
                if (GUI.Button(new Rect(w / 2 - 90, 230, 180, 54), "Play again", btn)) NewMatch();
                return;
            }

            string[] names = { "Pull (A)", "Flick (S)", "Drive (W)", "Cover (D)", "Cut (E)" };
            Shot[] shots = { Shot.Pull, Shot.Flick, Shot.Straight, Shot.Cover, Shot.Cut };
            for (int i = 0; i < 5; i++)
            {
                float a = (-90 + i * 45) * Mathf.Deg2Rad;      // buttons sit in the direction each shot goes
                var r = new Rect(w - 190 + Mathf.Sin(a) * 130 - 52, 640 - Mathf.Cos(a) * 110 - 28, 104, 56);
                if (GUI.RepeatButton(r, names[i], btn)) Press(shots[i]);
            }
            if (GUI.RepeatButton(new Rect(20, 640, 130, 56), "Defend", btn)) Press(Shot.Defend);
            if (GUI.Button(new Rect(160, 640, 130, 56), loft ? "Loft: ON (L)" : "Loft: off (L)", btn)) loft = !loft;
        }
    }
}
