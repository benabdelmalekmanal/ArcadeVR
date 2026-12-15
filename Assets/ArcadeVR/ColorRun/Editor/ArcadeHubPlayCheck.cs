using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ArcadeVR.ColorRun
{
    // Opt-in Play Mode check. Only runs from a fresh hub, never on editor reload.
    static class ArcadeHubPlayCheck
    {
        const string Command = "Tools/ArcadeVR/Test Hub PLAY Buttons";
        static readonly string[] Cards = { "MAZE VR", "FRUIT NINJA VR", "COLOR RUN VR" };
        static readonly string[] Paths = { MazeGame.ScenePath,
            "Assets/ArcadeVR/FruitNinja/FruitNinjaGame.unity", ColorRunGameManager.ScenePath };
        static int index, frame;
        static bool active, returning;
        static double deadline;

        [MenuItem(Command,true)]
        static bool CanRun() => !active && EditorApplication.isPlaying && !EditorApplication.isPaused &&
            SceneManager.GetActiveScene().path == MazeGame.HubPath;

        [MenuItem(Command)]
        static void Run()
        {
            index = 0;
            active = returning = true;
            WaitForScene();
            EditorApplication.update += Tick;
        }

        static void WaitForScene()
        {
            frame = Time.frameCount;
            deadline = EditorApplication.timeSinceStartup + 25;
        }

        static void Stop()
        {
            active = false;
            EditorApplication.update -= Tick;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) { Stop(); return; }
            string expected = returning ? MazeGame.HubPath : Paths[index];
            try
            {
                string path = SceneManager.GetActiveScene().path;
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException("Expected " + expected + ", got " + path);
                if (Time.frameCount < frame + 4) return;
                if (!returning)
                {
                    if (path != expected) return;
                    Debug.Log("PLAY OK: " + path);
                    returning = true;
                    index++;
                    MazeGame.Load(MazeGame.HubPath);
                    WaitForScene();
                    return;
                }
                if (path != MazeGame.HubPath) return;
                if (index == Cards.Length)
                {
                    Stop();
                    Debug.Log("All three PLAY buttons loaded their scenes and returned to ArcadeHub.");
                    return;
                }
                var hub = UnityEngine.Object.FindObjectOfType<ArcadeHub>();
                var menu = hub.transform.Find("ARCADE VR menu");
                // FruitHubEntry attaches its button to the original "Coming Soon" child.
                var button = menu.Find(Cards[index]+" card").GetComponentInChildren<Button>();
                var canvas = menu.GetComponent<Canvas>();
                if (!button.IsInteractable() || !button.image.raycastTarget ||
                    canvas.renderMode!=RenderMode.WorldSpace || !canvas.worldCamera ||
                    !menu.GetComponent<TrackedDeviceGraphicRaycaster>() || !EventSystem.current ||
                    !EventSystem.current.GetComponent<XRUIInputModule>() ||
                    !UnityEngine.Object.FindObjectOfType<XRInteractionManager>())
                    throw new InvalidOperationException("Invalid menu configuration for " + Cards[index]);
                var rect = button.image.rectTransform;
                var point = canvas.worldCamera.WorldToScreenPoint(rect.TransformPoint(rect.rect.center));
                if (point.z<=0 || !RectTransformUtility.RectangleContainsScreenPoint(rect,point,canvas.worldCamera))
                    throw new InvalidOperationException("Cannot target " + Cards[index]);
                var click = new PointerEventData(EventSystem.current) { position=point,button=PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(button.gameObject,click,ExecuteEvents.pointerClickHandler);
                returning = false;
                WaitForScene();
            }
            catch (Exception ex)
            {
                Stop();
                Debug.LogException(ex);
            }
        }
    }
}
