using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Infrastructure.MapObjects;
using Crimedoku.Presentation.Seasons;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The window of the level editor (menu Crimedoku / Level Editor): makes, changes, checks
    /// and saves level files. The window only connects the parts:
    /// LevelDocument has the open file and Undo, IMapBrush changes the level with the mouse,
    /// the classes LevelRooms, LevelCharacters, LevelClues... change it with buttons,
    /// LevelCheck looks for problems, and the views (LevelMapView, RoomView...) show everything.
    /// </summary>
    public sealed class LevelEditorWindow : EditorWindow, ILevelChanger
    {
        private const string LevelsFolder = "Assets/Crimedoku/Levels";

        // A key of the object palette. No object type has an empty id.
        private const string Eraser = "";

        private static readonly Color ToolColor = new Color(0.3f, 0.3f, 0.3f);
        private static readonly Color StandColor = new Color(0.2f, 0.4f, 0.25f);
        private static readonly Color BlockedColor = new Color(0.45f, 0.25f, 0.2f);
        private static readonly Color SuspectColor = new Color(0.25f, 0.35f, 0.5f);
        private static readonly Color VictimColor = new Color(0.5f, 0.2f, 0.25f);

        // Light green: it is seen on the blue and the red buttons of the characters.
        private static readonly Color PlacedCharacterTextColor = new Color(0.6f, 1f, 0.6f);

        // Unity keeps [SerializeField] fields when scripts are compiled again.
        // All other fields become null then, so CreateGUI opens this file once more.
        [SerializeField]
        private TextAsset _file;

        // The unsaved level and the text of its file, so a compilation does not delete the work.
        // Empty = nothing is unsaved. See LevelDocument.Restore.
        [SerializeField]
        private string _unsavedLevelText;

        [SerializeField]
        private string _unsavedFileText;

        // null = no file is chosen, or the file has a mistake and can not be opened.
        private LevelDocument _document;

        // The map of _document.Level. Undo gives the document a new Level,
        // so ShowLevel makes a new map too. An old map would change the old level.
        private LevelMap _map;

        private IReadOnlyDictionary<string, MapObjectType> _objectTypes = new Dictionary<string, MapObjectType>();
        private LevelCatalog _catalog;

        // All seasons of the project, and the season of the open level (null = in no season).
        // The season gives the floors that the author can choose for a room.
        private IReadOnlyList<Season> _seasons = Array.Empty<Season>();
        private Season _season;

        // The problems of _document.Level now. null = no level is open.
        private LevelCheck _check;

        // What the current stroke does. null = there is no stroke, or nothing to paint with.
        private IMapBrush _brush;
        private bool _isChangedByStroke;

        // The frames on the map. Made again after every check and every answer of the solver.
        private MapHighlights _highlights = MapHighlights.None;

        private ObjectField _fileField;
        private Button _undoButton;
        private Button _saveButton;
        private Button _reloadButton;
        private Button _catalogButton;
        private HelpBox _error;
        private VisualElement _levelArea;
        private Palette<EditorMode> _modes;
        private Palette<int> _rooms;
        private Palette<string> _objects;
        private Palette<int> _characters;
        private Button _addButton;
        private LevelMapView _mapView;
        private ScrollView _details;
        private LevelCheckView _checkView;

        // null = another mode is open now.
        private CharacterView _characterView;

        [MenuItem("Crimedoku/Level Editor")]
        private static void ShowWindow()
        {
            LevelEditorWindow window = GetWindow<LevelEditorWindow>();
            window.titleContent = new GUIContent("Level Editor");
            window.minSize = new Vector2(720, 560);
        }

        // ---------- Life of the window ----------

        // Unity calls it when the window opens and after scripts are compiled again.
        private void CreateGUI()
        {
            saveChangesMessage = "The level has unsaved changes.";

            CreateToolbar();
            CreateLevelArea();
            CreateHotkeys();

            string error = LoadCatalogs();

            if (string.IsNullOrEmpty(_unsavedLevelText))
            {
                OpenFile();

                if (error != null)
                    RefreshState(error);

                return;
            }

            RestoreUnsavedLevel();
            ShowLevel();
            RefreshState(error);
        }

        private void OnDisable()
        {
            _checkView?.StopSolver();
        }

        // Unity calls it when the author closes the window and answers "Save".
        // If the file was not saved, we do not call the base method:
        // then the window stays open and the work is not lost.
        public override void SaveChanges()
        {
            if (SaveFile())
                base.SaveChanges();
        }

        public override void DiscardChanges()
        {
            ForgetUnsavedLevel();
            base.DiscardChanges();
        }

        // ---------- Controls ----------

        private void CreateToolbar()
        {
            // TextAsset, so the field shows only text files. A C# script is a TextAsset too:
            // then the user sees an error, because it is not a level.
            _fileField = new ObjectField("Level file")
            {
                objectType = typeof(TextAsset),
                allowSceneObjects = false,
                value = _file
            };

            _fileField.RegisterValueChangedCallback(change => ChooseFile(change.newValue as TextAsset));

            _undoButton = new Button(UndoChange) { text = "Undo" };
            _saveButton = new Button(() => SaveFile()) { text = "Save" };
            _reloadButton = new Button(ReloadFile) { text = "Reload from file" };
            _catalogButton = new Button(AddToCatalog);

            VisualElement buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.flexShrink = 0;
            buttons.Add(new Button(ShowNewLevelMenu) { text = "New level..." });
            buttons.Add(_undoButton);
            buttons.Add(_saveButton);
            buttons.Add(_reloadButton);
            buttons.Add(_catalogButton);

            _error = new HelpBox(string.Empty, HelpBoxMessageType.Error);

            rootVisualElement.Add(_fileField);
            rootVisualElement.Add(buttons);
            rootVisualElement.Add(_error);
        }

        private void CreateLevelArea()
        {
            _modes = new Palette<EditorMode>();
            _modes.Show(new[]
            {
                new PaletteItem<EditorMode>(EditorMode.Rooms, "1. Rooms", ToolColor),
                new PaletteItem<EditorMode>(EditorMode.Objects, "2. Objects", ToolColor),
                new PaletteItem<EditorMode>(EditorMode.Characters, "3. Characters and clues", ToolColor)
            });

            _rooms = new Palette<int>();
            _objects = new Palette<string>();
            _characters = new Palette<int>();
            _addButton = new Button(AddItem);
            _addButton.style.alignSelf = Align.FlexStart;

            _modes.Clicked += ChangeMode;
            _rooms.Clicked += ShowDetails;
            _objects.Clicked += ShowDetails;
            _characters.Clicked += ShowDetails;

            // The map takes all the free space, and the problems stay at the bottom.
            _mapView = new LevelMapView();
            _mapView.style.flexBasis = 0;
            _mapView.style.minHeight = 100;
            _mapView.style.marginTop = 4;
            _mapView.HasCross = HasCross;
            _mapView.GetHighlight = (x, y) => _highlights.Get(x, y);
            _mapView.CanStandOn = typeId =>
                _objectTypes.TryGetValue(typeId, out MapObjectType type) ? type.CanStandOn : (bool?)null;
            _mapView.StrokeStarted += StartStroke;
            _mapView.CellTouched += TouchCell;
            _mapView.StrokeEnded += EndStroke;

            VisualElement left = new VisualElement();
            left.style.flexGrow = 1;
            left.style.flexBasis = 0;
            left.Add(_modes);
            left.Add(_rooms);
            left.Add(_objects);
            left.Add(_characters);
            left.Add(_addButton);
            left.Add(_mapView);

            _details = new ScrollView();
            _details.style.width = 330;
            _details.style.flexShrink = 0;
            _details.style.paddingLeft = 6;

            VisualElement top = new VisualElement();
            top.style.flexDirection = FlexDirection.Row;
            top.style.flexGrow = 1;
            top.style.flexBasis = 0;
            top.Add(left);
            top.Add(_details);

            _checkView = new LevelCheckView();
            _checkView.ResultChanged += ShowHighlights;

            _levelArea = new VisualElement();
            _levelArea.style.flexGrow = 1;
            _levelArea.Add(top);
            _levelArea.Add(_checkView);

            rootVisualElement.Add(_levelArea);
        }

        // TrickleDown: the window hears the key before the button or the palette that has the focus.
        // The root is focusable, so the keys work also when nothing else has the focus.
        private void CreateHotkeys()
        {
            rootVisualElement.focusable = true;
            rootVisualElement.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            rootVisualElement.RegisterCallback<PointerDownEvent>(FocusWindowRoot, TrickleDown.TrickleDown);
        }

        // A click on the map does not give the focus to anything, so we give it to the root.
        // Then a text field loses the focus and sends its text, like after Enter.
        // A click into a text field is not changed: the author must be able to type "1" in a name.
        private void FocusWindowRoot(PointerDownEvent pointerEvent)
        {
            if (!IsTyping(pointerEvent.target as VisualElement))
                rootVisualElement.Focus();
        }

        private void OnKeyDown(KeyDownEvent keyEvent)
        {
            if (_document == null || _brush != null || IsTyping(keyEvent.target as VisualElement))
                return;

            // Ctrl on Windows, and Ctrl or Cmd on a Mac.
            bool isCommand = keyEvent.ctrlKey || keyEvent.commandKey;
            EditorHotkey hotkey = EditorHotkeys.Find(keyEvent.keyCode, isCommand);

            if (hotkey == EditorHotkey.None)
                return;

            if (EditorHotkeys.TryGetMode(hotkey, out EditorMode mode))
            {
                _modes.Select(mode);
                ChangeMode();
            }
            else if (hotkey == EditorHotkey.Undo && _document.CanUndo)
            {
                UndoChange();
            }
            else if (hotkey == EditorHotkey.Save && hasUnsavedChanges)
            {
                SaveFile();
            }

            // The key is ours, so Unity and the other controls must not use it too.
            keyEvent.StopImmediatePropagation();
        }

        private static bool IsTyping(VisualElement element)
        {
            for (VisualElement current = element; current != null; current = current.parent)
            {
                if (current is TextField)
                    return true;
            }

            return false;
        }

        // Returns an error, or null if both catalogs are found.
        private string LoadCatalogs()
        {
            _catalog = FindAsset<LevelCatalog>();
            _seasons = FindAssets<Season>();
            ObjectTypeCatalog objectTypeCatalog = FindAsset<ObjectTypeCatalog>();

            if (objectTypeCatalog == null)
                return "There is no ObjectTypeCatalog asset in the project.";

            try
            {
                _objectTypes = objectTypeCatalog.CreateTypes();
            }
            // An empty or a repeated id in the asset.
            catch (InvalidOperationException exception)
            {
                return exception.Message;
            }

            return _catalog == null ? "There is no LevelCatalog asset in the project." : null;
        }

        private static T FindAsset<T>() where T : ScriptableObject
        {
            return FindAssets<T>().FirstOrDefault();
        }

        // The portraits a new character can get. null: no season, or no portrait catalog in it.
        private static IReadOnlyList<string> GetPortraitIds(Season season)
        {
            return season != null && season.PortraitCatalog != null ? season.PortraitCatalog.PortraitIds : null;
        }

        // Sorted by path, so the order is the same every time.
        private static IReadOnlyList<T> FindAssets<T>() where T : ScriptableObject
        {
            return AssetDatabase.FindAssets($"t:{typeof(T).Name}")
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .Where(asset => asset != null)
                .ToList();
        }

        // ---------- File ----------

        private void ChooseFile(TextAsset file)
        {
            if (!CanLeaveLevel())
            {
                // Without notify, or this method would be called again.
                _fileField.SetValueWithoutNotify(_file);
                return;
            }

            _file = file;
            OpenFile();
        }

        private void ReloadFile()
        {
            if (CanLeaveLevel())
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

        private void RestoreUnsavedLevel()
        {
            string path = AssetDatabase.GetAssetPath(_file);

            // The file was deleted, so there is no place to save the level.
            if (!string.IsNullOrEmpty(path))
                _document = LevelDocument.Restore(path, _unsavedFileText, _unsavedLevelText);
        }

        // Returns false if the file was not saved.
        private bool SaveFile()
        {
            try
            {
                if (_document.IsChangedOnDisk())
                {
                    RefreshState("The file was changed outside of this window, so it was not saved. "
                        + "Press \"Reload from file\" to see the new version.");
                    return false;
                }

                _document.Save();
            }
            catch (Exception exception) when (IsFileProblem(exception))
            {
                RefreshState(exception.Message);
                return false;
            }

            // We wrote the file without Unity, so Unity still has the old text in memory.
            AssetDatabase.ImportAsset(_document.FilePath);

            RefreshState(null);
            ShowNotification(new GUIContent("Saved"));

            return true;
        }

        // Asks about unsaved changes before another level is opened.
        // false = the author wants to stay with this level, or it could not be saved.
        private bool CanLeaveLevel()
        {
            if (_document == null || !_document.HasUnsavedChanges)
                return true;

            DialogResult answer = EditorDialog.DisplayComplexDecisionDialog(
                "Level Editor",
                $"{_document.FilePath} has unsaved changes.",
                "Save",
                "Do not save",
                "Cancel");

            if (answer == DialogResult.DefaultAction)
                return SaveFile();

            return answer == DialogResult.AlternateAction;
        }

        private void ShowNewLevelMenu()
        {
            GenericMenu menu = new GenericMenu();

            for (int size = LevelValidator.MinGridSize; size <= LevelValidator.MaxGridSize; size++)
            {
                // A copy for the lambda: "size" is one variable for the whole loop.
                int chosenSize = size;
                menu.AddItem(new GUIContent($"{size} x {size}"), false, () => AskFileAndCreateLevel(chosenSize));
            }

            menu.ShowAsContext();
        }

        private void AskFileAndCreateLevel(int size)
        {
            if (!CanLeaveLevel())
                return;

            string[] names = AssetDatabase.FindAssets($"t:{nameof(TextAsset)}", new[] { LevelsFolder })
                .Select(guid => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();

            string path = EditorUtility.SaveFilePanelInProject(
                "New level",
                NewLevel.FindFreeName(names),
                "json",
                "The file name is the id of the level. Do not change it after the release.",
                LevelsFolder);

            // Empty = the author pressed "Cancel".
            if (!string.IsNullOrEmpty(path))
                CreateLevel(path, size);
        }

        private void CreateLevel(string path, int size)
        {
            try
            {
                // A new file is in no catalog yet: it gets the season of the catalog
                // where "Add to the game" will put it.
                Season season = LevelSeasons.Find(_seasons, null, _catalog);
                LevelDocument.CreateFile(path, NewLevel.Create(size, GetPortraitIds(season)));
            }
            catch (Exception exception) when (IsFileProblem(exception))
            {
                RefreshState(exception.Message);
                return;
            }

            AssetDatabase.ImportAsset(path);

            _file = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            _fileField.SetValueWithoutNotify(_file);
            _modes.Select(EditorMode.Rooms);
            OpenFile();
        }

        private void AddToCatalog()
        {
            LevelCatalogList.Add(_catalog, _file);
            RefreshButtons();
        }

        // The file is written wrong, can not be read or written, or is read-only.
        private static bool IsFileProblem(Exception exception)
        {
            return exception is LevelFormatException
                || exception is IOException
                || exception is UnauthorizedAccessException;
        }

        // ---------- Changes: one call or one stroke of the mouse = one step for Undo ----------

        public void Change(Action change)
        {
            _document.BeginChange();
            change();
            _document.EndChange();

            ShowLevel();
            RefreshButtons();
        }

        public void ChangeText(Action change)
        {
            // The author wrote a text, did not press Enter, and opened another file that has
            // a mistake. The old text field is removed, and it sends its text at the last moment.
            if (_document == null)
                return;

            _document.BeginChange();
            change();
            _document.EndChange();

            // Everything that shows names, but not the panel with the text fields.
            ShowPalettes();
            _details.Query<PopupField<int>>().ForEach(popup => popup.SetValueWithoutNotify(popup.value));
            CheckLevel();
            _characterView?.ShowPossibleCells(_check);
            ShowHighlights();
            RefreshButtons();
        }

        private void UndoChange()
        {
            if (_document.Undo())
                ShowLevel();

            RefreshState(null);
        }

        // The button "+ Room" or "+ Character". The new item is chosen at once.
        private void AddItem()
        {
            if (_modes.SelectedKey == EditorMode.Rooms)
            {
                int id = 0;
                Change(() => id = LevelRooms.Add(_document.Level));
                _rooms.Select(id);
            }
            else
            {
                int id = 0;
                Change(() => id = LevelCharacters.Add(_document.Level, GetPortraitIds(_season)));
                _characters.Select(id);
            }

            ShowDetails();
        }

        private void StartStroke()
        {
            _brush = CreateBrush();
            _isChangedByStroke = false;
            _document.BeginChange();
        }

        // null = the level has no rooms or no characters, so there is nothing to paint with.
        private IMapBrush CreateBrush()
        {
            switch (_modes.SelectedKey)
            {
                case EditorMode.Rooms:
                    return _rooms.HasSelection ? new RoomBrush(_map, _rooms.SelectedKey) : null;

                case EditorMode.Objects:
                    if (!_objects.HasSelection)
                        return null;

                    if (_objects.SelectedKey == Eraser)
                        return new ObjectEraser(_document.Level);

                    return new ObjectBrush(_document.Level, _objects.SelectedKey);

                case EditorMode.Characters:
                    return _characters.HasSelection
                        ? new CharacterBrush(_document.Level, _characters.SelectedKey)
                        : null;

                default:
                    return null;
            }
        }

        private void TouchCell(int x, int y)
        {
            if (_brush == null || !_brush.Touch(x, y))
                return;

            _isChangedByStroke = true;
            _mapView.UpdateCells();
        }

        private void EndStroke()
        {
            _brush = null;

            // The stroke can end because another file was opened, and that file has a mistake.
            if (_document == null)
                return;

            _document.EndChange();

            // A click that changed nothing must not delete the answer of the solver.
            if (!_isChangedByStroke)
                return;

            ShowPalettes();
            CheckLevel();
            ShowDetails();
            RefreshButtons();
        }

        // ---------- What we see ----------

        // Shows the whole level again. Not after every touched cell,
        // because then the map would be made again during a stroke.
        private void ShowLevel()
        {
            // Here, not in OpenFile: "Add to the game" and a restored level need it too.
            _season = LevelSeasons.Find(_seasons, _file, _catalog);
            _map = _document != null ? new LevelMap(_document.Level) : null;
            _mapView.Show(_map);

            // No level = only the toolbar is seen.
            _levelArea.style.display = _document != null ? DisplayStyle.Flex : DisplayStyle.None;

            if (_document != null)
                ShowPalettes();

            CheckLevel();
            ShowDetails();
        }

        private void ShowPalettes()
        {
            LevelDto level = _document.Level;

            // An id that is not positive is a mistake in the file. Such a room can not be painted.
            _rooms.Show(level.Rooms
                .Where(room => room != null && room.Id > LevelMap.NoRoom)
                .Select(room => new PaletteItem<int>(room.Id, LevelNames.OfRoom(level, room.Id), RoomColors.Get(room.Id))));

            _objects.Show(_objectTypes.Values
                .Select(type => new PaletteItem<string>(type.Id, type.Id, type.CanStandOn ? StandColor : BlockedColor))
                .Append(new PaletteItem<string>(Eraser, "Eraser", ToolColor)));

            _characters.Show(level.Characters
                .Where(character => character != null)
                .Select(character => CreateCharacterItem(level, character)));
        }

        private static PaletteItem<int> CreateCharacterItem(LevelDto level, CharacterDto character)
        {
            int[] cell = LevelCharacters.FindCell(level, character.Id);
            string place = cell != null ? $"({string.Join(", ", cell)})" : "(no cell)";

            // A character with a cell in the solution has green text,
            // so the author sees at once who is still not placed.
            return new PaletteItem<int>(
                character.Id,
                $"{LevelNames.OfCharacter(level, character.Id)} {place}",
                character.Role == CharacterRole.Victim ? VictimColor : SuspectColor,
                cell != null ? PlacedCharacterTextColor : Color.white);
        }

        // The crosses and the yellow frames on the map are only for the characters, so the map changes too.
        private void ChangeMode()
        {
            ShowDetails();
            ShowHighlights();
        }

        private bool HasCross(int x, int y)
        {
            return _modes.SelectedKey == EditorMode.Characters
                && ClosedCells.IsClosed(_document.Level, _objectTypes, x, y);
        }

        // The palette of the chosen mode and the panel on the right.
        private void ShowDetails()
        {
            EditorMode mode = _modes.SelectedKey;

            SetVisible(_rooms, mode == EditorMode.Rooms);
            SetVisible(_objects, mode == EditorMode.Objects);
            SetVisible(_characters, mode == EditorMode.Characters);
            SetVisible(_addButton, mode != EditorMode.Objects);
            _addButton.text = mode == EditorMode.Rooms ? "+ Room" : "+ Character";

            _details.Clear();
            _characterView = null;

            if (_document == null)
                return;

            LevelDto level = _document.Level;
            _details.Add(new LevelSettingsView(level, this));

            if (mode == EditorMode.Rooms && _rooms.HasSelection)
            {
                RoomDto room = level.Rooms.First(item => item != null && item.Id == _rooms.SelectedKey);
                _details.Add(new RoomView(level, room, _season, this));
            }

            if (mode == EditorMode.Objects)
            {
                _details.Add(EditorControls.CreateHeader("Objects"));
                _details.Add(EditorControls.CreateHelp(
                    "One stroke on the map makes one object: click for a chair, drag over two cells for a sofa. "
                    + "Start on an object of the same type to make it longer. The eraser removes the whole object.\n\n"
                    + "Green: a character can stand on it. Brown: nobody can stand there.\n\n"
                    + "An object must be a rectangle (1x1, 2x1, 2x2...): every object is drawn with one picture."));

                _details.Add(new ObjectLooksView(level, _season, this));
            }

            if (mode == EditorMode.Characters && _characters.HasSelection)
            {
                CharacterDto character = level.Characters
                    .First(item => item != null && item.Id == _characters.SelectedKey);

                _characterView = new CharacterView(level, character, _season, this);
                _details.Add(_characterView);
                _characterView.ShowPossibleCells(_check);
            }

            // Another character was chosen: its yellow frames are different.
            ShowHighlights();
        }

        // Pink frames: the cells where two solutions are different (only after the solver found them).
        // Yellow frames: where the chosen character can stand by its own clues (only in the mode of characters).
        private void ShowHighlights()
        {
            IReadOnlyList<GridPosition> possibleCells = Array.Empty<GridPosition>();

            if (_check != null && _modes.SelectedKey == EditorMode.Characters && _characters.HasSelection)
                possibleCells = _check.FindPossibleCells(_characters.SelectedKey);

            UniquenessResult result = _checkView.Result;
            IReadOnlyList<GridPosition> otherSolutionCells = result != null
                ? SolverReport.FindDifferentCells(result)
                : Array.Empty<GridPosition>();

            _highlights = new MapHighlights(possibleCells, otherSolutionCells);
            _mapView.UpdateCells();
        }

        // Call it before ShowDetails: the panel of a character uses the result.
        private void CheckLevel()
        {
            _check = _document != null ? LevelCheck.Run(_document.Level, _objectTypes) : null;
            _checkView.Show(_document?.Level, _check);
        }

        // Shows what the last action gave: an error (null = no error) and which buttons work now.
        private void RefreshState(string error)
        {
            _error.text = error ?? string.Empty;
            SetVisible(_error, error != null);

            RefreshButtons();
        }

        private void RefreshButtons()
        {
            RememberUnsavedLevel();

            _undoButton.SetEnabled(_document != null && _document.CanUndo);
            _saveButton.SetEnabled(hasUnsavedChanges);
            _reloadButton.SetEnabled(_file != null);

            int number = _catalog != null ? LevelCatalogList.FindNumber(_catalog, _file) : 0;
            _catalogButton.text = number > 0 ? $"In the game: level {number}" : "Add to the game";

            // Only a correct and saved level: the game reads the file, not this window.
            _catalogButton.SetEnabled(
                _catalog != null && number == 0 && _check != null && _check.IsValid && !hasUnsavedChanges);
        }

        // hasUnsavedChanges belongs to EditorWindow: Unity shows a star near the title
        // and asks the author before closing the window.
        private void RememberUnsavedLevel()
        {
            if (_document == null || !_document.HasUnsavedChanges)
            {
                ForgetUnsavedLevel();
                return;
            }

            _unsavedLevelText = _document.CreateLevelText();
            _unsavedFileText = _document.FileText;
            hasUnsavedChanges = true;
        }

        private void ForgetUnsavedLevel()
        {
            _unsavedLevelText = null;
            _unsavedFileText = null;
            hasUnsavedChanges = false;
        }

        private static void SetVisible(VisualElement element, bool isVisible)
        {
            element.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
