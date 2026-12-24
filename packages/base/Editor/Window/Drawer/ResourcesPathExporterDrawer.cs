using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mu3Library.Editor.FileUtil;
using UnityEditor;
using UnityEngine;

namespace Mu3Library.Editor.Window.Drawer
{
    [CreateAssetMenu(fileName = FileName, menuName = MenuName, order = 0)]
    public class ResourcesPathExporterDrawer : Mu3WindowDrawer
    {
        public const string FileName = "ResourcesPathExporter";
        private const string ItemName = "Resources Path Exporter";
        private const string MenuName = MenuRoot + "/" + ItemName;
        private const string DefaultClassName = "ResourcePaths";

        [SerializeField, HideInInspector] private DefaultAsset _scriptSaveFolder;
        [SerializeField, HideInInspector] private string _scriptNamespace = "";
        [SerializeField, HideInInspector] private string _scriptClassName = "";

        [SerializeField, HideInInspector] private bool _foldoutPreview = false;

        private List<ResourceEntry> _entries = new();
        private bool _isDataLoaded = false;

        private const int GridColumns = 4;

        private class ResourceEntry
        {
            public string ResourcesRoot;
            public string ResourcePath;
            public string Name;
        }

        private class FolderNode
        {
            public string Name;
            public SortedDictionary<string, FolderNode> Subfolders = new();
            public SortedList<string, ResourceEntry> Assets = new();
        }

        private SerializedObject m_serializedObject;
        private SerializedObject _serializedObject
        {
            get
            {
                if (m_serializedObject == null)
                    m_serializedObject = new SerializedObject(this);
                return m_serializedObject;
            }
        }

        private SerializedProperty m_serializedPropScriptSaveFolder;
        private SerializedProperty _serializedPropScriptSaveFolder
        {
            get
            {
                if (m_serializedPropScriptSaveFolder == null)
                    m_serializedPropScriptSaveFolder = _serializedObject.FindProperty(nameof(_scriptSaveFolder));
                return m_serializedPropScriptSaveFolder;
            }
        }



        public override void OnBecameVisible()
        {
            base.OnBecameVisible();
            RefreshData();
        }

        public override void OnGUIHeader()
        {
            DrawFoldoutHeader1(ItemName, ref _foldout);
        }

        public override void OnGUIBody()
        {
            if (!_foldout) return;

            DrawStruct(() =>
            {
                if (!_isDataLoaded)
                    RefreshData();

                DrawRefreshButton(RefreshData);
                GUILayout.Space(4);

                DrawAssetsFolderField(_serializedObject, _serializedPropScriptSaveFolder);
                GUILayout.Space(4);

                DrawNamespaceField(_scriptNamespace, v => _scriptNamespace = v, "Resources Exporter: Namespace");
                GUILayout.Space(4);

                DrawClassNameField(_scriptClassName, v => _scriptClassName = v, "Resources Exporter: Class Name", DefaultClassName);
                GUILayout.Space(8);

                DrawResourcesPreview();
                GUILayout.Space(8);

                DrawValidationAndButton();

            }, 20, 20, 0, 0);
        }

        private void RefreshData()
            => RefreshData(AssetDatabase.GetAllAssetPaths());

        internal void RefreshData(IEnumerable<string> assetPaths)
        {
            _entries = CollectResourceEntries(assetPaths);
            _isDataLoaded = true;
        }

        private static List<ResourceEntry> CollectResourceEntries(IEnumerable<string> assetPaths)
        {
            const string resourcesFolder = "/Resources/";
            return assetPaths
                .Where(p => p.StartsWith("Assets/") && p.Contains(resourcesFolder))
                .Where(p => !AssetDatabase.IsValidFolder(p))
                .Select(p =>
                {
                    int idx = p.LastIndexOf(resourcesFolder);
                    string resourcePath = p.Substring(idx + resourcesFolder.Length);
                    // Strip extension
                    string noExt = resourcePath.Contains('.')
                        ? resourcePath.Substring(0, resourcePath.LastIndexOf('.'))
                        : resourcePath;
                    string name = Path.GetFileNameWithoutExtension(p);
                    return new ResourceEntry
                    {
                        ResourcesRoot = p.Substring(0, idx + resourcesFolder.Length - 1),
                        ResourcePath = noExt,
                        Name = name,
                    };
                })
                .Where(e => !string.IsNullOrEmpty(e.ResourcePath))
                .OrderBy(e => e.ResourcePath)
                .ToList();
        }

        private void DrawResourcesPreview()
        {
            if (_entries.Count == 0)
            {
                EditorGUILayout.HelpBox("No Resources assets found. Click Refresh.", MessageType.Info);
                return;
            }

            string countLabel = $"Resources Preview  ({_entries.Count} asset(s))";
            DrawFoldoutHeader2(countLabel, ref _foldoutPreview);

            if (!_foldoutPreview) return;

            DrawStruct(() =>
            {
                var byRoot = _entries.GroupBy(e => e.ResourcesRoot).OrderBy(g => g.Key);
                foreach (var group in byRoot)
                {
                    EditorGUILayout.LabelField($"[{group.Key}]", EditorStyles.boldLabel);

                    DrawStruct(() =>
                    {
                        float availWidth = EditorGUILayout.GetControlRect(false, 0).width;
                        float colWidth = Mathf.Floor(availWidth / GridColumns);
                        float lineHeight = EditorGUIUtility.singleLineHeight;

                        var sortedEntries = group.OrderBy(e => e.ResourcePath).ToList();
                        for (int i = 0; i < sortedEntries.Count; i += GridColumns)
                        {
                            Rect rowRect = EditorGUILayout.GetControlRect(false, lineHeight);
                            for (int col = 0; col < GridColumns; col++)
                            {
                                int idx = i + col;
                                if (idx >= sortedEntries.Count) break;
                                Rect cellRect = new Rect(
                                    rowRect.x + col * colWidth,
                                    rowRect.y,
                                    colWidth,
                                    rowRect.height);
                                EditorGUI.LabelField(cellRect, $"• {sortedEntries[idx].ResourcePath}");
                            }
                        }
                    }, 16);

                    GUILayout.Space(4);
                }
            }, 8);
        }

        private void DrawValidationAndButton()
        {
            string firstWarning = GetFirstWarning();

            if (firstWarning != null)
            {
                EditorGUILayout.HelpBox(firstWarning, MessageType.Warning);
                return;
            }

            if (GUILayout.Button("Generate C# Script", GUILayout.Height(30)))
            {
                GenerateScript();
            }
        }

        private string GetFirstWarning()
        {
            if (_entries.Count == 0)
                return "No Resources assets found. Click Refresh.";

            if (_scriptSaveFolder == null)
                return "Script Save Folder is not set. Drag & drop a project folder.";

            return GetNamespaceWarning(_scriptNamespace);
        }

        private void GenerateScript()
        {
            string assetPath = FileFinder.GetAssetPath(_scriptSaveFolder);
            string systemPath = FilePathConvertor.AssetPathToSystemPath(assetPath);

            if (!Directory.Exists(systemPath))
            {
                Debug.LogWarning($"Folder not found. name: {_scriptSaveFolder.name}");
                _scriptSaveFolder = null;
                _serializedObject.ApplyModifiedProperties();
                return;
            }

            string className = !string.IsNullOrWhiteSpace(_scriptClassName)
                ? SanitizeIdentifier(_scriptClassName.Trim())
                : DefaultClassName;
            if (!TryBuildScriptBody(className, out string scriptBody, out string error))
            {
                Debug.LogError($"Resources path script was not generated. {error}");
                return;
            }

            string filePath = FileCreator.WriteScript(systemPath, className, scriptBody);

            AssetDatabase.Refresh();

            Debug.Log($"Resources path script generated. path: {filePath}");
        }

        internal bool TryBuildScriptBody(string className, out string scriptBody, out string error)
        {
            var byRoot = _entries.GroupBy(e => e.ResourcesRoot).OrderBy(g => g.Key).ToList();

            List<object> classContent;
            if (byRoot.Count == 1)
            {
                classContent = BuildFolderContent(BuildTree(byRoot[0]), className);
            }
            else
            {
                classContent = new List<object>();
                var usedNames = new HashSet<string> { className };
                foreach (var group in byRoot)
                {
                    string parentDir = Path.GetFileName(Path.GetDirectoryName(group.Key)) ?? "Root";
                    FolderNode root = BuildTree(group);
                    string rootClassName = MakeFolderClassName(parentDir, root, "", usedNames);
                    classContent.Add(new ScriptBuilder.CodeBlock
                    {
                        Header = $"public static class {rootClassName}",
                        Content = BuildFolderContent(root, rootClassName)
                    });
                }
            }

            var classBlock = new ScriptBuilder.CodeBlock
            {
                Header = $"public static class {className}",
                Content = classContent
            };

            string usingStatement = "using System.Collections.Generic;" + System.Environment.NewLine
                + "using Mu3Library.Resource.Data;" + System.Environment.NewLine + System.Environment.NewLine;

            ScriptBuilder.CodeBlock rootBlock = classBlock;
            if (!string.IsNullOrWhiteSpace(_scriptNamespace))
            {
                rootBlock = new ScriptBuilder.CodeBlock
                {
                    Header = $"namespace {_scriptNamespace.Trim()}",
                    Content = new List<object> { classBlock }
                };
            }

            if (!ScriptBuilder.TryBuild(4, out string script, out error, rootBlock))
            {
                scriptBody = null;
                return false;
            }

            scriptBody = usingStatement + script;
            return true;
        }

        private static FolderNode BuildTree(IEnumerable<ResourceEntry> entries)
        {
            var root = new FolderNode { Name = "" };
            foreach (ResourceEntry entry in entries)
            {
                string[] parts = entry.ResourcePath.Split('/');
                FolderNode current = root;
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    if (!current.Subfolders.TryGetValue(parts[i], out FolderNode child))
                    {
                        child = new FolderNode { Name = parts[i] };
                        current.Subfolders[parts[i]] = child;
                    }
                    current = child;
                }
                string assetName = parts[parts.Length - 1];
                if (!current.Assets.ContainsKey(assetName))
                    current.Assets.Add(assetName, entry);
            }
            return root;
        }

        private static List<object> BuildFolderContent(FolderNode node, string className, string folderPath = "")
        {
            var content = new List<object>();
            var fieldNames = new List<string>();
            HashSet<string> usedNames = GetAddedMemberNames(node, folderPath);
            usedNames.Add(className);

            if (!string.IsNullOrEmpty(folderPath))
            {
                content.Add($"public const string FolderPath = \"{folderPath}\";");
                content.Add("");
            }

            foreach (var kvp in node.Assets)
            {
                string identifier = MakeUniqueIdentifier(kvp.Value.ResourcePath, usedNames);
                string resPath = kvp.Value.ResourcePath;
                string assetName = kvp.Value.Name;
                content.Add($"public static readonly ResourcePathData {identifier} = new ResourcePathData(\"{resPath}\", \"{assetName}\");");
                fieldNames.Add(identifier);
            }

            if (fieldNames.Count > 0)
            {
                content.Add("");
                var allEntries = fieldNames.Select(n => (object)$"{n},").ToList();
                content.Add(new ScriptBuilder.CodeBlock
                {
                    Header = "public static readonly IReadOnlyList<ResourcePathData> All = new ResourcePathData[]",
                    Content = allEntries,
                    Suffix = ";"
                });
            }

            if (node.Assets.Count > 0 && node.Subfolders.Count > 0)
                content.Add("");

            foreach (var kvp in node.Subfolders)
            {
                string childPath = string.IsNullOrEmpty(folderPath) ? kvp.Key : $"{folderPath}/{kvp.Key}";
                string childClassName = MakeFolderClassName(kvp.Key, kvp.Value, childPath, usedNames);
                List<object> childContent = BuildFolderContent(kvp.Value, childClassName, childPath);
                content.Add(new ScriptBuilder.CodeBlock
                {
                    Header = $"public static class {childClassName}",
                    Content = childContent
                });
            }

            return content;
        }

        /// <summary>
        /// The names of the members <see cref="BuildFolderContent"/> adds to the class of a folder besides its assets and subfolders.
        /// </summary>
        private static HashSet<string> GetAddedMemberNames(FolderNode node, string folderPath)
        {
            var names = new HashSet<string>();
            if (!string.IsNullOrEmpty(folderPath))
                names.Add("FolderPath");
            if (node.Assets.Count > 0)
                names.Add("All");
            return names;
        }

        /// <summary>
        /// Names the class of a folder apart from the names used beside it and from the members added to it.
        /// </summary>
        private static string MakeFolderClassName(string folderName, FolderNode node, string folderPath, ISet<string> usedNames)
        {
            HashSet<string> takenNames = GetAddedMemberNames(node, folderPath);
            takenNames.UnionWith(usedNames);
            string className = MakeUniqueIdentifier(folderName, takenNames);
            usedNames.Add(className);
            return className;
        }

        /// <summary>
        /// Adds a number to a name that is already used, such as Player_2, and marks the result as used.
        /// </summary>
        private static string MakeUniqueIdentifier(string name, ISet<string> usedIdentifiers)
        {
            string baseIdentifier = SanitizeIdentifier(name);
            string identifier = baseIdentifier;
            int suffix = 2;
            while (!usedIdentifiers.Add(identifier))
                identifier = $"{baseIdentifier}_{suffix++}";
            return identifier;
        }

        private static string SanitizeIdentifier(string name)
            => ScriptIdentifier.SanitizePascal(name);
    }
}
