// One skeleton and one set of poses shared by every person on the field, ported from the browser
// build (cricket-demo/characters.js). A pose gives each limb a direction; Solve turns a pose into
// joint positions. Real rigged models with motion-captured clips will replace the poses later; the
// match code only asks for "batter at this moment" and "bowler at this moment", so that swap is local.
using System.Collections.Generic;
using UnityEngine;

namespace Crease.Game.Presentation
{
    // A limb direction as (pitch, roll) in degrees, in the character's own space:
    // (0,0) hangs straight down, pitch swings it forward, roll swings it to the character's left.
    public struct Pose
    {
        public float Lean, Lift;
        public Vector2 LUA, LFA, RUA, RFA, LTh, LSh, RTh, RSh, Bat;
        public bool HasBat;

        public Pose(float lean, float lift, Vector2 lua, Vector2 lfa, Vector2 rua, Vector2 rfa, Vector2 lth, Vector2 lsh, Vector2 rth, Vector2 rsh, Vector2? bat = null)
        {
            Lean = lean; Lift = lift; LUA = lua; LFA = lfa; RUA = rua; RFA = rfa; LTh = lth; LSh = lsh; RTh = rth; RSh = rsh;
            HasBat = bat.HasValue; Bat = bat ?? Vector2.zero;
        }
    }

    // Joint positions in Unity world space.
    public sealed class Joints
    {
        public Vector3 Hips, Chest, Head, LSh, LEl, LHa, RSh, REl, RHa, LHip, LKn, LFt, RHip, RKn, RFt, Grip, BatTip;
        public bool HasBat;
        public float Scale;
    }

    public static class Skeleton
    {
        const float Spine = 0.50f, Neck = 0.10f, HeadLen = 0.115f, UpperArm = 0.30f, ForeArm = 0.27f, Thigh = 0.46f, Shin = 0.46f, Shoulder = 0.19f, Hip = 0.10f, BatLen = 0.86f;

        static Vector2 V(float p, float r) { return new Vector2(p, r); }

        public static readonly Dictionary<string, Pose> Poses = new Dictionary<string, Pose>
        {
            { "idle",     new Pose(4, 0,  V(5, 12),   V(15, 8),   V(5, -12),  V(15, -8),  V(2, 8),   V(-2, 6),   V(2, -8),   V(-2, -6)) },
            { "crouch",   new Pose(34, 0, V(55, 12),  V(85, -8),  V(55, -12), V(85, 8),   V(78, 26), V(-42, 12), V(78, -26), V(-42, -12)) },
            { "ready",    new Pose(22, 0, V(35, 15),  V(70, 5),   V(35, -15), V(70, -5),  V(30, 16), V(-25, 12), V(30, -16), V(-25, -12)) },
            // Batter. The character's left side points at the bowler.
            { "stance",   new Pose(18, 0, V(30, -20), V(55, -45), V(28, 8),   V(60, 12),  V(10, 12), V(-12, 10), V(10, -12), V(-12, -10), V(12, -14)) },
            { "backlift", new Pose(16, 0, V(40, -50), V(75, -85), V(22, -38), V(62, -75), V(10, 16), V(-12, 8),  V(12, -12), V(-14, -10), V(0, -150)) },
            { "drive",    new Pose(26, 0, V(50, 60),  V(40, 100), V(55, 40),  V(45, 95),  V(4, 36),  V(-4, 8),   V(0, -14),  V(-6, -26),  V(10, 122)) },
            { "offside",  new Pose(22, 0, V(70, 30),  V(80, 45),  V(75, 5),   V(85, 30),  V(18, 26), V(-10, 8),  V(6, -14),  V(-10, -18), V(72, 52)) },
            { "legside",  new Pose(10, 0, V(-25, 55), V(-55, 80), V(-10, 45), V(-60, 75), V(-6, 22), V(-4, 10),  V(-4, -16), V(-8, -12),  V(-62, 68)) },
            { "block",    new Pose(24, 0, V(40, 20),  V(35, 25),  V(40, 5),   V(38, 22),  V(6, 28),  V(-6, 8),   V(4, -12),  V(-8, -18),  V(4, 14)) },
            // Bowler. Faces the batter.
            { "runA",     new Pose(14, 0, V(-30, 6),  V(35, 6),   V(35, -6),  V(85, -6),  V(38, 3),  V(-18, 3),  V(-24, -3), V(-72, -3)) },
            { "runB",     new Pose(14, 0, V(35, 6),   V(85, 6),   V(-30, -6), V(35, -6),  V(-24, 3), V(-72, 3),  V(38, -3),  V(-18, -3)) },
            { "gather",   new Pose(2, 0.28f, V(168, 10), V(172, 10), V(-45, -10), V(25, -10), V(45, 3), V(-30, 3), V(-10, -3), V(-55, -3)) },
            { "release",  new Pose(14, 0, V(25, 12),  V(70, 12),  V(176, -4), V(178, -4), V(26, 3),  V(16, 3),   V(-32, -3), V(-62, -3)) },
            { "follow",   new Pose(40, 0, V(-40, 14), V(-10, 14), V(40, 34),  V(20, 46),  V(-10, 3), V(-40, 3),  V(40, -3),  V(-10, -3)) },
        };

        // Bowling action, keyed in seconds relative to the moment of release.
        static readonly (float t, string pose)[] Bowl = { (-0.48f, "runA"), (-0.26f, "gather"), (0f, "release"), (0.28f, "follow"), (0.9f, "idle") };

        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        public static Pose Blend(Pose a, Pose b, float t)
        {
            var o = new Pose
            {
                Lean = Mathf.Lerp(a.Lean, b.Lean, t), Lift = Mathf.Lerp(a.Lift, b.Lift, t),
                LUA = Vector2.Lerp(a.LUA, b.LUA, t), LFA = Vector2.Lerp(a.LFA, b.LFA, t), RUA = Vector2.Lerp(a.RUA, b.RUA, t), RFA = Vector2.Lerp(a.RFA, b.RFA, t),
                LTh = Vector2.Lerp(a.LTh, b.LTh, t), LSh = Vector2.Lerp(a.LSh, b.LSh, t), RTh = Vector2.Lerp(a.RTh, b.RTh, t), RSh = Vector2.Lerp(a.RSh, b.RSh, t),
                HasBat = a.HasBat || b.HasBat,
            };
            Vector2 pb = a.HasBat ? a.Bat : b.Bat, qb = b.HasBat ? b.Bat : a.Bat;
            o.Bat = Vector2.Lerp(pb, qb, t);
            return o;
        }

        public static Pose Blend(string a, string b, float t) { return Blend(Poses[a], Poses[b], t); }

        public static Pose BowlingAction(float t)
        {
            if (t < Bowl[0].t) return RunCycle(t * 2.4f);
            for (int i = 1; i < Bowl.Length; i++)
                if (t <= Bowl[i].t) return Blend(Bowl[i - 1].pose, Bowl[i].pose, Ease((t - Bowl[i - 1].t) / (Bowl[i].t - Bowl[i - 1].t)));
            return Poses[Bowl[Bowl.Length - 1].pose];
        }

        public static Pose RunCycle(float phase)
        {
            float t = (Mathf.Sin(phase * Mathf.PI * 2) + 1) / 2;
            var p = Blend("runA", "runB", t);
            p.Lift = 0.06f * Mathf.Abs(Mathf.Cos(phase * Mathf.PI * 2));
            return p;
        }

        static Vector3 Dir(Vector2 a)
        {
            float p = a.x * Mathf.Deg2Rad, r = a.y * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(r) * Mathf.Cos(p), -Mathf.Cos(p) * Mathf.Cos(r), Mathf.Sin(p));
        }

        // simPos: feet position in the match model's coordinates (x off side, y up, z towards the batter).
        // yaw in degrees in that same space. The result is converted to Unity world space.
        public static Joints Solve(Pose pose, float height, float build, Vector3 simPos, float yaw)
        {
            float s = height / 1.8f, w = build;
            Vector3 lTh = Dir(pose.LTh), lSh = Dir(pose.LSh), rTh = Dir(pose.RTh), rSh = Dir(pose.RSh);
            float dropL = lTh.y * Thigh + lSh.y * Shin, dropR = rTh.y * Thigh + rSh.y * Shin;
            float hipY = -Mathf.Min(dropL, dropR) + 0.04f + pose.Lift;          // keeps the lower foot on the ground

            float lean = pose.Lean * Mathf.Deg2Rad;
            var up = new Vector3(0, Mathf.Cos(lean), Mathf.Sin(lean));
            var hips = new Vector3(0, hipY, 0);
            var chest = hips + up * Spine;
            var head = chest + up * (Neck + HeadLen);
            var lShoulder = new Vector3(Shoulder * w, chest.y - 0.04f, chest.z);
            var rShoulder = new Vector3(-Shoulder * w, chest.y - 0.04f, chest.z);
            var lEl = lShoulder + Dir(pose.LUA) * UpperArm;
            var rEl = rShoulder + Dir(pose.RUA) * UpperArm;
            var lHa = lEl + Dir(pose.LFA) * ForeArm;
            var rHa = rEl + Dir(pose.RFA) * ForeArm;
            var lHip = new Vector3(Hip * w, hipY, 0);
            var rHip = new Vector3(-Hip * w, hipY, 0);
            var lKn = lHip + lTh * Thigh; var rKn = rHip + rTh * Thigh;
            var lFt = lKn + lSh * Shin; var rFt = rKn + rSh * Shin;

            float c = Mathf.Cos(yaw * Mathf.Deg2Rad), sn = Mathf.Sin(yaw * Mathf.Deg2Rad);
            System.Func<Vector3, Vector3> world = p =>
            {
                float x = simPos.x + (p.x * c + p.z * sn) * s, y = simPos.y + p.y * s, z = simPos.z + (-p.x * sn + p.z * c) * s;
                return new Vector3(x, y, -z);      // match model z points at the batter; Unity's z is flipped (see MatchController)
            };

            var j = new Joints
            {
                Hips = world(hips), Chest = world(chest), Head = world(head),
                LSh = world(lShoulder), LEl = world(lEl), LHa = world(lHa), RSh = world(rShoulder), REl = world(rEl), RHa = world(rHa),
                LHip = world(lHip), LKn = world(lKn), LFt = world(lFt), RHip = world(rHip), RKn = world(rKn), RFt = world(rFt),
                HasBat = pose.HasBat, Scale = s,
            };
            if (pose.HasBat)
            {
                var grip = (lHa + rHa) / 2;
                j.Grip = world(grip);
                j.BatTip = world(grip + Dir(pose.Bat) * (BatLen / s));
            }
            return j;
        }
    }
}
