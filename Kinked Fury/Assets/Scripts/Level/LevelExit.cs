using KinkedFury.Controller;
using KinkedFury.Whip;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace KinkedFury.Level
{
    /// <summary>
    /// Reloads this level when the player reaches the exit, carrying over their whip loadout.
    /// Needs a Collider2D set to Is Trigger on the same object.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        public bool Reached { get; private set; }

        private GUIStyle style;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Reached || other.GetComponentInParent<PlayerController>() == null) return;

            Reached = true;
            Scene scene = gameObject.scene;
            string path = scene.path;
            WhipLoadout previousLoadout = FindLoadout(scene);
            AsyncOperation reload = ReloadScene(scene);
            if (reload == null)
            {
                Reached = false;
                return;
            }

            if (previousLoadout != null)
                reload.completed += _ => RestoreLoadout(path, previousLoadout);
        }

        private static AsyncOperation ReloadScene(Scene scene)
        {
#if UNITY_EDITOR
            // Allow Play Mode from the open scene even when it is outside the build's scene list.
            if (scene.buildIndex < 0)
                return EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            return SceneManager.LoadSceneAsync(scene.path, LoadSceneMode.Single);
        }

        private static void RestoreLoadout(string scenePath, WhipLoadout previous)
        {
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            if (!scene.isLoaded) return;

            WhipLoadout current = FindLoadout(scene);
            if (current == null) return;

            for (int slot = 0; slot < WhipLoadout.SlotCount; slot++)
                current.SetShape(slot, previous.GetShape(slot));
            current.Select(previous.Selected);
        }

        private static WhipLoadout FindLoadout(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var holder = root.GetComponentInChildren<WhipLoadoutHolder>();
                if (holder != null) return holder.Loadout;
            }
            return null;
        }

        private void OnGUI()
        {
            if (!Reached) return;
            style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 48,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white },
            };
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), "LEVEL COMPLETE", style);
        }
    }
}
