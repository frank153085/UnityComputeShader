using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ComputeShaderTutorial.Editor
{
    // 文件命名遵循 Docs/StudyPlan.md，新增章节后自动出现在入口中。
    public class TutorialWindow : EditorWindow
    {
        private const string Root = "Assets/ComputeShaderTutorial";
        private (string part, string title, string doc, string scene)[] chapters;
        private Vector2 scroll;

        [MenuItem("Tools/Compute Shader Tutorial")]
        private static void Open()
        {
            GetWindow<TutorialWindow>("Compute Shader 教程").minSize = new Vector2(370, 180);
        }

        private void OnEnable() => RefreshChapters();
        private void OnProjectChange() => RefreshChapters();
        private void OnFocus() => RefreshChapters();

        private void RefreshChapters()
        {
            string[] scenes = Directory.GetFiles(Root, "Chapter??.unity", SearchOption.AllDirectories);
            System.Array.Sort(scenes, System.StringComparer.Ordinal);
            chapters = System.Array.ConvertAll(scenes, path =>
            {
                string part = Directory.GetParent(path).Parent.Name;
                string number = Path.GetFileNameWithoutExtension(path).Substring("Chapter".Length);
                string folder = Path.Combine("Docs", part);
                string[] docs = Directory.Exists(folder) ? Directory.GetFiles(folder, number + "-*.md") : new string[0];
                string doc = docs.Length == 1 ? docs[0] : null;
                string title = doc == null ? "第 " + number + " 章" : Path.GetFileNameWithoutExtension(doc);
                return (part, title, doc, path.Replace('\\', '/'));
            });
            Repaint();
        }

        private void OnGUI()
        {
            GUILayout.Space(8);
            EditorGUILayout.LabelField("Unity Compute Shader", EditorStyles.boldLabel);
            if (GUILayout.Button("查看完整学习计划"))
                EditorUtility.OpenWithDefaultApp(Path.GetFullPath("Docs/StudyPlan.md"));

            GUILayout.Space(8);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                EditorGUILayout.HelpBox("请先停止播放，再切换章节。", MessageType.Info);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            string previousPart = null;
            foreach (var (part, title, doc, scene) in chapters)
            {
                if (part != previousPart)
                {
                    EditorGUILayout.LabelField(part, EditorStyles.boldLabel);
                    previousPart = part;
                }

                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(title);
                using (new EditorGUI.DisabledScope(doc == null))
                    if (GUILayout.Button("文档", GUILayout.Width(56)))
                        EditorUtility.OpenWithDefaultApp(Path.GetFullPath(doc));

                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("打开场景", GUILayout.Width(84)) &&
                        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene(scene);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
