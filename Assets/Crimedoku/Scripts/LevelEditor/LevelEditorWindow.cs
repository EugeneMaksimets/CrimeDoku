using System;
using System.IO;
using Crimedoku.Infrastructure.Levels;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The window of the level editor (menu Crimedoku / Level Editor).
    /// Now it can open a level file, show a short text about it and its map,
    /// and save it back. The window only shows things and reacts to clicks.
    /// The work with the file is in LevelDocument, the map is drawn by LevelMapView.
    /// </summary>
    public sealed class LevelEditorWindow : EditorWindow
    {
        // Unity keeps [SerializeField] fields when scripts are compiled again.
        // All other fields become null then, so CreateGUI opens this file once more.
        [SerializeField]
        private TextAsset _file;

        // null = no file is chosen, or the file has a mistake and can not be opened.
        private LevelDocument _document;

        private Label _summary;
        private VisualElement _mapContainer;
        private HelpBox _error;
        private Button _saveButton;
        private Button _reloadButton;

        [MenuItem("Crimedoku/Level Editor")]
        private static void ShowWindow()
        {
            LevelEditorWindow window = GetWindow<LevelEditorWindow>();
            window.titleContent = new GUIContent("Level Editor");
            window.minSize = new Vector2(320, 360);
        }

        // Unity calls it when the window opens and after scripts are compiled again.
        private void CreateGUI()
        {
            // TextAsset, so the field shows only text files. A C# script is a TextAsset too:
            // then the user sees an error, because it is not a level.
            ObjectField fileField = new ObjectField("Level file")
            {
                objectType = typeof(TextAsset),
                allowSceneObjects = false,
                value = _file
            };

            fileField.RegisterValueChangedCallback(change =>
            {
                _file = change.newValue as TextAsset;
                OpenFile();
            });

            _summary = new Label();

            // The map takes all the free space of the window, and the buttons stay at the bottom.
            _mapContainer = new VisualElement();
            _mapContainer.style.flexGrow = 1;
            _mapContainer.style.flexBasis = 0;
            _mapContainer.style.minHeight = 100;

            _error = new HelpBox(string.Empty, HelpBoxMessageType.Error);
            _saveButton = new Button(SaveFile) { text = "Save" };
            _reloadButton = new Button(OpenFile) { text = "Reload from file" };

            rootVisualElement.Add(fileField);
            rootVisualElement.Add(_summary);
            rootVisualElement.Add(_mapContainer);
            rootVisualElement.Add(_error);
            rootVisualElement.Add(_saveButton);
            rootVisualElement.Add(_reloadButton);

            OpenFile();
        }

        private void OpenFile()
        {
            // First forget the old level: if the new file has a mistake,
            // the button "Save" must not write the old level.
            _document = null;
            string error = null;

            if (_file != null)
            {
                try
                {
                    _document = LevelDocument.Open(AssetDatabase.GetAssetPath(_file));
                }
                // Only mistakes of the file. A bug in our code must still go to the Console.
                catch (Exception exception) when (IsFileProblem(exception))
                {
                    error = exception.Message;
                }
            }

            Refresh(error);
        }

        private void SaveFile()
        {
            try
            {
                if (_document.IsChangedOnDisk())
                {
                    Refresh("The file was changed outside of this window, so it was not saved. "
                        + "Press \"Reload from file\" to see the new version.");
                    return;
                }

                _document.Save();
            }
            catch (Exception exception) when (IsFileProblem(exception))
            {
                Refresh(exception.Message);
                return;
            }

            // We wrote the file without Unity, so Unity still has the old text in memory.
            AssetDatabase.ImportAsset(_document.FilePath);

            Refresh(null);
            ShowNotification(new GUIContent("Saved"));
        }

        // The only place that changes what we see, so the parts of the window always agree.
        private void Refresh(string error)
        {
            _summary.text = _document != null
                ? LevelSummary.CreateText(_document.Level)
                : "No level is open.";

            // The view does not follow the level, so we always make a new one.
            _mapContainer.Clear();

            if (_document != null)
                _mapContainer.Add(new LevelMapView(_document.Level));

            _error.text = error ?? string.Empty;
            _error.style.display = error != null ? DisplayStyle.Flex : DisplayStyle.None;

            _saveButton.SetEnabled(_document != null);
            _reloadButton.SetEnabled(_file != null);
        }

        // The file is written wrong, can not be read or written, or is read-only.
        private static bool IsFileProblem(Exception exception)
        {
            return exception is LevelFormatException
                || exception is IOException
                || exception is UnauthorizedAccessException;
        }
    }
}
