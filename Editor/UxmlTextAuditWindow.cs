using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace WhaleShark.SmartLocalization.Editor
{
    public sealed class UxmlTextAuditWindow : EditorWindow
    {
        private const string AssetPrefix = "Assets/";
        private readonly List<AuditRow> rows = new List<AuditRow>();
        private Label summary;
        private ListView results;
        private string summaryText = "Scan Assets to review text in your project's UXML files.";

        [MenuItem("Tools/Smart Localization/Audit UXML Text")]
        private static void Open()
        {
            var window = GetWindow<UxmlTextAuditWindow>();
            window.titleContent = new GUIContent("UXML Text Audit");
            window.minSize = new Vector2(360, 220);
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            var scanButton = new Button(ScanAssets) { text = "Scan Assets" };
            scanButton.style.alignSelf = Align.FlexStart;
            root.Add(scanButton);
            summary = new Label(summaryText);
            summary.style.whiteSpace = WhiteSpace.Normal;
            root.Add(summary);

            results = new ListView
            {
                fixedItemHeight = 44,
                selectionType = SelectionType.None,
                makeItem = MakeRow,
                bindItem = BindRow,
                itemsSource = rows
            };
            results.style.flexGrow = 1;
            root.Add(results);
        }

        private void ScanAssets()
        {
            rows.Clear();
            var paths = AssetDatabase.GetAllAssetPaths()
                .Where(path => path.StartsWith(AssetPrefix, StringComparison.Ordinal)
                    && path.EndsWith(".uxml", StringComparison.OrdinalIgnoreCase)
                    && !AssetDatabase.IsValidFolder(path))
                .OrderBy(path => path, StringComparer.Ordinal);
            int files = 0;
            int errors = 0;
            foreach (var assetPath in paths)
            {
                files++;
                try
                {
                    var path = Path.Combine(Application.dataPath, assetPath.Substring(AssetPrefix.Length));
                    using (var reader = new StreamReader(path, new UTF8Encoding(false, true), true))
                    {
                        foreach (var finding in UxmlTextScanner.Scan(reader))
                        {
                            rows.Add(new AuditRow(assetPath, $"{assetPath}:{finding.Line}",
                                $"{finding.Element}.{finding.Attribute} = {finding.Value}"));
                        }
                    }
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException
                    || error is XmlException || error is DecoderFallbackException)
                {
                    errors++;
                    rows.Add(new AuditRow(assetPath, assetPath, $"Could not scan: {error.Message}"));
                }
            }

            summaryText = $"Files: {files}   ·   Candidates: {rows.Count - errors}   ·   Errors: {errors}";
            summary.text = summaryText;
            results.RefreshItems();
        }

        private VisualElement MakeRow()
        {
            var button = new Button { enableRichText = false };
            button.style.unityTextAlign = TextAnchor.MiddleLeft;
            button.style.overflow = Overflow.Hidden;
            button.clicked += () =>
            {
                var path = (string)button.userData;
                var asset = AssetDatabase.LoadMainAssetAtPath(path);
                if (asset == null)
                {
                    summary.text = $"Asset unavailable: {path}. Scan again to refresh.";
                    return;
                }
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            };
            return button;
        }

        private void BindRow(VisualElement element, int index)
        {
            var row = rows[index];
            var button = (Button)element;
            button.userData = row.Path;
            button.text = row.Location + "\n" + row.Detail;
            button.tooltip = button.text;
        }

        private sealed class AuditRow
        {
            public readonly string Path;
            public readonly string Location;
            public readonly string Detail;

            public AuditRow(string path, string location, string detail)
            {
                Path = path;
                Location = location;
                Detail = detail;
            }
        }
    }
}
