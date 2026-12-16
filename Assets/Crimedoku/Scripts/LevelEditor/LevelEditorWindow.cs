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
    /// paint rooms with the mouse, undo it and save the file.
    /// The window only connects the parts: LevelDocument works with the file and Undo,
    /// LevelMap changes the rooms, RoomPalette chooses a room, LevelMapView draws the map.
    /// </summary>
    public sealed class LevelEditorWindow : EditorWindow
    {
        // Unity keeps [SerializeField] fields when scripts are compiled again.
        // All other fields become null then, so CreateGUI opens this file once more.
        [SerializeField]
        private TextAsset _file;

        // null = no file is chosen, or the file has a mistake and can not be opened.
        private LevelDocument _document;

        // The map of _document.Level. Undo gives the document a new Level,
        // so ShowLevel makes a new map too. An old map would change the old level.
        private LevelMap _map;

        private Label _summary;
        private RoomPalette _roomPalette;
        private LevelMapView _mapView;
        private HelpBox _error;
        private Button _undoButton;
        private Button _saveButton;
        private Button _reloadButton;

        [MenuItem("Crimedoku/Level Editor")]
        private static void ShowWindow()
        {
            LevelEditorWindow window = GetWindow<LevelEditorWindow>();
            window.titleContent = new GUIContent("Level Editor");
            window.minSize = new Vector2(320, 420);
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
            _mapView = new LevelMapView();
            _mapView.style.flexBasis = 0;
            _mapView.style.minHeight = 100;
            _mapView.StrokeStarted += StartStroke;
            _mapView.CellTouched += PaintCell;
            _mapView.StrokeEnded += EndStroke;

            _roomPalette = new RoomPalette();
            _error = new HelpBox(string.Empty, HelpBoxMessageType.Error);
            _undoButton = new Button(UndoChange) { text = "Undo" };
            _saveButton = new Button(SaveFile) { text = "Save" };
            _reloadButton = new Button(OpenFile) { text = "Reload from file" };

            rootVisualElement.Add(fileField);
            rootVisualElement.Add(_summary);
            rootVisualElement.Add(_roomPalette);
            rootVisualElement.Add(_mapView);
            rootVisualElement.Add(_error);
            rootVisualElement.Add(_undoButton);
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

            ShowLevel();
            RefreshState(error);
        }

        private void SaveFile()
        {
            try
            {
                if (_document.IsChangedOnDisk())
                {
                    RefreshState("The file was changed outside of this window, so it was not saved. "
                        + "Press \"Reload from file\" to see the new version.");
                    return;
                }

                _document.Save();
            }
            catch (Exception exception) when (IsFileProblem(exception))
            {
                RefreshState(exception.Message);
                return;
            }

            // We wrote the file without Unity, so Unity still has the old text in memory.
            AssetDatabase.ImportAsset(_document.FilePath);

            RefreshState(null);
            ShowNotification(new GUIContent("Saved"));
        }

        private void UndoChange()
        {
            if (_document.Undo())
                ShowLevel();

            RefreshState(null);
        }

        // ---------- Painting: one stroke of the mouse = one step for Undo ----------

        private void StartStroke()
        {
            _document.BeginChange();
        }

        private void PaintCell(int x, int y)
        {
            int roomId = _roomPalette.SelectedRoomId;

            // The level has no rooms, so there is nothing to paint with.
            if (roomId == LevelMap.NoRoom)
                return;

            if (_map.SetRoomId(x, y, roomId))
                _mapView.UpdateCell(x, y);
        }

        private void EndStroke()
        {
            // The stroke can end because another file was opened, and that file has a mistake.
            if (_document == null)
                return;

            _document.EndChange();

            // It does not touch the error: the file still has the same problem.
            RefreshButtons();
        }

        // ---------- What we see ----------

        // Shows the whole level again: after opening a file and after Undo.
        // Not after every painted cell, because then the map would be made again during a stroke.
        private void ShowLevel()
        {
            _map = _document != null ? new LevelMap(_document.Level) : null;

            _summary.text = _document != null
                ? LevelSummary.CreateText(_document.Level)
                : "No level is open.";

            _roomPalette.Show(_document?.Level.Rooms);
            _mapView.Show(_map);
        }

        // Shows what the last action gave: an error (null = no error) and which buttons work now.
        private void RefreshState(string error)
        {
            _error.text = error ?? string.Empty;
            _error.style.display = error != null ? DisplayStyle.Flex : DisplayStyle.None;

            RefreshButtons();
        }

        private void RefreshButtons()
        {
            _undoButton.SetEnabled(_document != null && _document.CanUndo);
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
