// A cricketer built from simple solid parts on the shared skeleton: legs, pads, boots, torso, arms,
// gloves, head, hair, cap or helmet with grille, and a bat. The same rig is used for everyone on
// the field; only colours and accessories change with the player and their role.
// Placeholder until rigged, textured models arrive.
using UnityEngine;
using Crease.Data;

namespace Crease.Game.Presentation
{
    public enum RigRole { Batter, Keeper, Bowler, Fielder, Umpire }

    public sealed class PlayerRig
    {
        readonly Transform root;
        readonly Material shirt, trousers, skin, trim, white, boot, bat, hair, dark;
        readonly Transform torso, pelvis, neck, head, hairCap, cap, peak, helmet, grille, blade, handle;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], knee = new Transform[2], pad = new Transform[2], foot = new Transform[2];
        readonly Transform[] upper = new Transform[2], fore = new Transform[2], shoulder = new Transform[2], elbow = new Transform[2], hand = new Transform[2];
        float build = 1f;
        bool padded, helmeted, hasBat;

        public PlayerRig(Transform parent, Material lit, string name)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            shirt = M(lit); trousers = M(lit); skin = M(lit); trim = M(lit); white = M(lit, "#f1f0ea"); boot = M(lit, "#f6f6f6");
            bat = M(lit, "#dcbf85"); hair = M(lit, "#1c1512"); dark = M(lit, "#23272f");
            for (int i = 0; i < 2; i++)
            {
                thigh[i] = Part(PrimitiveType.Capsule, "Thigh", trousers);
                shin[i] = Part(PrimitiveType.Capsule, "Shin", trousers);
                knee[i] = Part(PrimitiveType.Sphere, "Knee", trousers);
                pad[i] = Part(PrimitiveType.Cube, "Pad", white);
                foot[i] = Part(PrimitiveType.Cube, "Boot", boot);
                upper[i] = Part(PrimitiveType.Capsule, "Upper arm", shirt);
                fore[i] = Part(PrimitiveType.Capsule, "Forearm", skin);
                shoulder[i] = Part(PrimitiveType.Sphere, "Shoulder", shirt);
                elbow[i] = Part(PrimitiveType.Sphere, "Elbow", skin);
                hand[i] = Part(PrimitiveType.Sphere, "Hand", skin);
            }
            torso = Part(PrimitiveType.Capsule, "Torso", shirt);
            pelvis = Part(PrimitiveType.Sphere, "Pelvis", trousers);
            neck = Part(PrimitiveType.Cylinder, "Neck", skin);
            head = Part(PrimitiveType.Sphere, "Head", skin);
            hairCap = Part(PrimitiveType.Sphere, "Hair", hair);
            cap = Part(PrimitiveType.Sphere, "Cap", trim);
            peak = Part(PrimitiveType.Cube, "Peak", trim);
            helmet = Part(PrimitiveType.Sphere, "Helmet", trim);
            grille = Part(PrimitiveType.Cube, "Grille", dark);
            blade = Part(PrimitiveType.Cube, "Bat blade", bat);
            handle = Part(PrimitiveType.Cylinder, "Bat handle", dark);
            foreach (var t in new[] { knee[0], knee[1], elbow[0], elbow[1], hand[0], hand[1], neck, peak, grille, handle, hairCap })
                t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void SetLook(Player player, Kit kit, RigRole role)
        {
            build = (float)player.Build;
            Color shirtCol = role == RigRole.Umpire ? Hex("#f3f3f3") : Hex(kit.Shirt);
            Color trouserCol = role == RigRole.Umpire ? Hex("#1d2026") : Color.Lerp(Hex("#f1f0ea"), Hex(kit.Trousers), 0.35f);
            shirt.color = shirtCol; trousers.color = trouserCol;
            trim.color = role == RigRole.Umpire ? Hex("#1d2026") : Hex(kit.Trim);
            skin.color = Hex(player.Skin); hair.color = Hex(player.Hair);
            padded = role == RigRole.Batter || role == RigRole.Keeper;
            helmeted = role == RigRole.Batter;
            hasBat = role == RigRole.Batter;
            for (int i = 0; i < 2; i++)
            {
                pad[i].gameObject.SetActive(padded);
                hand[i].GetComponent<Renderer>().sharedMaterial = padded ? white : skin;
            }
            helmet.gameObject.SetActive(helmeted);
            grille.gameObject.SetActive(helmeted);
            cap.gameObject.SetActive(!helmeted && role != RigRole.Bowler);
            peak.gameObject.SetActive(role != RigRole.Bowler);
            hairCap.gameObject.SetActive(!helmeted);
            blade.gameObject.SetActive(hasBat);
            handle.gameObject.SetActive(hasBat);
        }

        // face: the horizontal direction the head looks, in world space.
        public void Apply(Joints j, Vector3 face)
        {
            float s = j.Scale, w = build;
            Vector3[] hip = { j.LHip, j.RHip }, kn = { j.LKn, j.RKn }, ft = { j.LFt, j.RFt };
            Vector3[] sh = { j.LSh, j.RSh }, el = { j.LEl, j.REl }, ha = { j.LHa, j.RHa };
            face.y = 0;
            if (face.sqrMagnitude < 1e-4f) face = Vector3.forward;
            face.Normalize();
            var faceRot = Quaternion.LookRotation(face);

            for (int i = 0; i < 2; i++)
            {
                Limb(thigh[i], hip[i], kn[i], 0.088f * w * s);
                Limb(shin[i], kn[i], ft[i], 0.066f * w * s);
                Ball(knee[i], kn[i], 0.075f * w * s);
                if (padded)
                {
                    pad[i].position = (kn[i] + Vector3.up * 0.1f * s + ft[i]) / 2 + face * 0.05f * s;
                    pad[i].rotation = Quaternion.LookRotation(face, (kn[i] - ft[i]).normalized);
                    pad[i].localScale = new Vector3(0.17f * s, (kn[i] - ft[i]).magnitude + 0.1f * s, 0.1f * s);
                }
                foot[i].position = ft[i] + Vector3.up * 0.035f * s + face * 0.06f * s;
                foot[i].rotation = faceRot;
                foot[i].localScale = new Vector3(0.11f * s, 0.07f * s, 0.27f * s);

                Limb(upper[i], sh[i], el[i], 0.062f * w * s);
                Limb(fore[i], el[i], ha[i], 0.048f * w * s);
                Ball(shoulder[i], sh[i], 0.072f * w * s);
                Ball(elbow[i], el[i], 0.05f * w * s);
                Ball(hand[i], ha[i], (padded ? 0.068f : 0.05f) * s);
            }

            // Torso: along the spine, as wide as the shoulders.
            Vector3 spine = j.Chest - j.Hips;
            Vector3 across = (j.LSh - j.RSh).normalized;
            Vector3 fwd = Vector3.Cross(across, spine.normalized);
            if (fwd.sqrMagnitude < 1e-4f) fwd = face;
            torso.rotation = Quaternion.LookRotation(fwd, spine.normalized);
            torso.position = (j.Hips + j.Chest) / 2 + spine.normalized * 0.04f * s;
            torso.localScale = new Vector3(0.42f * w * s, spine.magnitude * 0.62f, 0.26f * w * s);
            pelvis.position = j.Hips;
            pelvis.rotation = torso.rotation;
            pelvis.localScale = new Vector3(0.34f * w * s, 0.24f * s, 0.25f * w * s);

            // Head and headgear.
            Limb(neck, j.Chest, j.Head - spine.normalized * 0.08f * s, 0.05f * s);
            float hr = 0.112f * s;
            head.position = j.Head;
            head.rotation = faceRot;
            head.localScale = new Vector3(hr * 1.8f, hr * 2.2f, hr * 2f);
            hairCap.position = j.Head + Vector3.up * hr * 0.25f - face * hr * 0.15f;
            hairCap.rotation = faceRot;
            hairCap.localScale = new Vector3(hr * 1.92f, hr * 1.9f, hr * 2.05f);
            cap.position = j.Head + Vector3.up * hr * 0.45f;
            cap.rotation = faceRot;
            cap.localScale = new Vector3(hr * 2.05f, hr * 1.35f, hr * 2.1f);
            helmet.position = j.Head + Vector3.up * hr * 0.3f - face * hr * 0.05f;
            helmet.rotation = faceRot;
            helmet.localScale = new Vector3(hr * 2.35f, hr * 2.2f, hr * 2.45f);
            float peakLen = helmeted ? 0.8f : 1.0f;
            peak.position = j.Head + Vector3.up * hr * (helmeted ? 0.62f : 0.55f) + face * hr * (helmeted ? 1.3f : 1.25f);
            peak.rotation = faceRot * Quaternion.Euler(-8f, 0, 0);
            peak.localScale = new Vector3(hr * 1.9f, hr * 0.12f, hr * peakLen);
            grille.position = j.Head - Vector3.up * hr * 0.25f + face * hr * 1.12f;
            grille.rotation = faceRot;
            grille.localScale = new Vector3(hr * 1.6f, hr * 0.9f, hr * 0.08f);

            // Bat: handle from the hands, then the blade.
            if (hasBat && j.HasBat)
            {
                Vector3 dir = (j.BatTip - j.Grip).normalized;
                float hl = 0.28f * s, bl = 0.58f * s;
                Limb(handle, j.Grip, j.Grip + dir * hl, 0.019f * s);
                Vector3 side = Vector3.Cross(dir, Vector3.up);
                if (side.sqrMagnitude < 1e-3f) side = Vector3.right;
                blade.rotation = Quaternion.LookRotation(Vector3.Cross(side.normalized, dir), dir);
                blade.position = j.Grip + dir * (hl + bl / 2);
                blade.localScale = new Vector3(0.108f * s, bl, 0.05f * s);
            }
        }

        // ---------- helpers ----------

        // Unity's capsule and cylinder are 2 units tall, along local y.
        static void Limb(Transform t, Vector3 a, Vector3 b, float radius)
        {
            Vector3 d = b - a;
            float len = Mathf.Max(d.magnitude, 1e-4f);
            t.position = (a + b) / 2;
            t.rotation = Quaternion.FromToRotation(Vector3.up, d / len);
            t.localScale = new Vector3(radius * 2, len / 2 + radius * 0.5f, radius * 2);
        }

        static void Ball(Transform t, Vector3 p, float radius)
        {
            t.position = p;
            t.localScale = Vector3.one * radius * 2;
        }

        Transform Part(PrimitiveType type, string name, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.transform.SetParent(root, false);
            return go.transform;
        }

        static Material M(Material lit, string hex = null)
        {
            var m = new Material(lit);
            if (hex != null) m.color = Hex(hex);
            return m;
        }

        static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
    }
}
