using KinkedFury.Whip;
using UnityEditor;
using UnityEngine;

namespace KinkedFury.EditorTools
{
    /// <summary>Wires the audio sources and clips shared by the gameplay scenes.</summary>
    internal static class GameplayAudioSetup
    {
        private const string MusicPath = "Assets/Sounds/Music/Dark-Cinematic-Tension-Loop.wav";
        private const string WhipSoundFolder = "Assets/Sounds/FX/";

        public static void EnsureAudio()
        {
            Camera camera = Camera.main;
            if (camera != null)
            {
                AudioSource music = camera.GetComponent<AudioSource>();
                if (music == null)
                {
                    music = camera.gameObject.AddComponent<AudioSource>();
                    music.volume = 0.15f;
                }

                music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
                music.playOnAwake = true;
                music.loop = true;
            }

            WhipAttack whip = Object.FindFirstObjectByType<WhipAttack>();
            if (whip == null) return;

            var serialized = new SerializedObject(whip);
            SerializedProperty sourceProperty = serialized.FindProperty("swingAudio");
            var source = sourceProperty.objectReferenceValue as AudioSource;
            if (source == null)
            {
                source = whip.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.volume = 0.65f;
                sourceProperty.objectReferenceValue = source;
            }

            SetClip(serialized, "rootHitClip", "Whip_Dull.mp3");
            SetClip(serialized, "tipHitClip", "Whip_Sharp.mp3");
            SetClip(serialized, "reflectClip", "Whip_Pop.mp3");
            SetClip(serialized, "standardClip", "Whip_Standard.mp3");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetClip(SerializedObject serialized, string property, string fileName)
        {
            serialized.FindProperty(property).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>(WhipSoundFolder + fileName);
        }
    }
}
