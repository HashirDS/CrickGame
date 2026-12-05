// Keeps the player's profile in memory and in a file on the device (Application.persistentDataPath).
// The rules and the save format are in Crease.Cards.Profile.
using System.IO;
using Crease.Cards;
using UnityEngine;

namespace Crease.SquadUI
{
    public static class ProfileStore
    {
        static Profile current;

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, "profile.txt"); } }

        public static Profile Current
        {
            get
            {
                if (current == null)
                {
                    string text = null;
                    try { if (File.Exists(FilePath)) text = File.ReadAllText(FilePath); }
                    catch (IOException e) { Debug.LogWarning("Could not read the profile, starting a new one: " + e.Message); }
                    current = Profile.Load(text);
                }
                return current;
            }
        }

        /// <summary>Writes to a temp file first, then swaps it in, so a crash mid-write cannot lose the save.</summary>
        public static void Save()
        {
            if (current == null) return;
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, current.Save());
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (IOException e) { Debug.LogWarning("Could not save the profile: " + e.Message); }
        }

        /// <summary>For tests: start from a fresh profile without touching the saved file.</summary>
        public static void UseForTests(Profile p) { current = p; }
    }
}
