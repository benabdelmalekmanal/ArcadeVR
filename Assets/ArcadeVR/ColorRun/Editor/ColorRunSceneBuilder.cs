using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

namespace ArcadeVR.ColorRun
{
    public static class ColorRunSceneBuilder
    {
        [MenuItem("Tools/ArcadeVR/Build Color Run VR")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            const string path = ColorRunGameManager.ScenePath;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                AssetDatabase.GUIDToAssetPath("895f6f3c2d334633b5800312285058d2"));
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/ArcadeVR/ColorRun/Materials/Neon.mat");
            if (!prefab || !material) throw new System.InvalidOperationException("Missing XR setup or Neon material.");
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path)
                ? EditorSceneManager.OpenScene(path)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var game = Object.FindObjectOfType<ColorRunGameManager>();
            if (!game) game = new GameObject("Color Run VR").AddComponent<ColorRunGameManager>();
            if (!game.rig)
                game.rig = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponentInChildren<XROrigin>();
            game.neon = material;
            var gloves=game.GetComponent<ArcadeGloves>();
            if (!gloves) gloves=game.gameObject.AddComponent<ArcadeGloves>();
            gloves.rig=game.rig;
            const string hands="Assets/Oculus/SampleFramework/Core/CustomHands/";
            gloves.leftPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(hands+"CustomHandLeft.prefab");
            gloves.rightPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(hands+"CustomHandRight.prefab");
            gloves.gloveShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/ArcadeVR/ColorRun/Materials/ArcadeGlove.shader");
            game.simulatorPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(
                AssetDatabase.GUIDToAssetPath("18ddb545287c546e19cc77dc9fbb2189"));
            if (!gloves.leftPrefab || !gloves.rightPrefab || !gloves.gloveShader || !game.simulatorPrefab)
                throw new System.InvalidOperationException("Missing Oculus hands, glove shader or XR simulator.");
            foreach (var hand in new[]{gloves.leftPrefab,gloves.rightPrefab})
            {
                var animator=hand.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.runtimeAnimatorController || !animator.GetComponentInChildren<SkinnedMeshRenderer>(true))
                    throw new System.InvalidOperationException("Missing articulated glove mesh or animator on "+hand.name);
                foreach (var finger in new[]{"thumb","index","middle","ring","pinky"})
                    if (!animator.GetComponentsInChildren<Transform>(true).Any(t=>t.name.EndsWith("_"+finger+"3")))
                        throw new System.InvalidOperationException("Missing finger "+finger+" on "+hand.name);
            }
            EditorUtility.SetDirty(gloves);
            game.player.Configure(game.rig);
            game.grid.off = Color.black;
            var previous = game.transform.Find("Color Run | Eclipse arena") ?? game.transform.Find("Generated arena");
            if (previous) Object.DestroyImmediate(previous.gameObject);
            game.Build();
            game.grid.Paint(new DynamicColorController(game.grid.Size,0,1,game.difficulty),0,1);
            game.ui.menu.position = new Vector3(0,1.55f,2.1f);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene,path)) throw new System.IO.IOException(path);
            var entries = EditorBuildSettings.scenes.ToList();
            var entry = entries.Find(e => e.path == path);
            if (entry == null) entries.Add(new EditorBuildSettingsScene(path,true));
            else entry.enabled = true;
            EditorBuildSettings.scenes = entries.ToArray();
        }
    }
}
