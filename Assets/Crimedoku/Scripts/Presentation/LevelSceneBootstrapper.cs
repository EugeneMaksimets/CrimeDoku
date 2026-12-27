using System;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Checking;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Hints;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Moves;
using Crimedoku.Domain.Placement;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Infrastructure.MapObjects;
using Crimedoku.Presentation.Background;
using Crimedoku.Presentation.BottomBar;
using Crimedoku.Presentation.Characters;
using Crimedoku.Presentation.Grid;
using Crimedoku.Presentation.Hand;
using Crimedoku.Presentation.Hints;
using Crimedoku.Presentation.Input;
using Crimedoku.Presentation.Lighting;
using Crimedoku.Presentation.MapObjects;
using Crimedoku.Presentation.Placement;
using Crimedoku.Presentation.Seasons;
using Crimedoku.Presentation.Testimony;
using UnityEngine;

namespace Crimedoku.Presentation
{
    /// <summary>
    /// The start point of the level scene: loads one level of the season and shows it.
    /// The season gives both the level and its pictures, so the level is always drawn
    /// in the style of its own era.
    /// It only connects the parts: LevelLoader makes a LevelData, GridView draws the floor,
    /// GridLinesView draws the cell grid over it,
    /// MapObjectsView draws the objects, GridWallsView draws the walls, NorthWallsView shows the height
    /// of the north walls with their decorations, RoomLightsView puts a lamp in every room,
    /// GridCameraFitter calculates the camera, BackgroundView covers the rest of the screen
    /// with the plum wall around the house, HouseShadowView puts a soft shadow under the house,
    /// CharacterTokensView puts the round portraits of the characters on the map,
    /// CellHighlightsView makes the cells of a hint glow under them,
    /// CellMarksView draws the player's crosses, VisibleMarks says which of them are seen,
    /// TestimonyCardView shows the testimony of the chosen character between the map and the hand,
    /// HandView shows the cards of all characters under it, above the bottom buttons,
    /// MapTapArea catches the taps and drags on the map, PlacementController turns them into moves,
    /// DragController remembers who is dragged, DragTokenView shows the portrait under the finger,
    /// MarkDrag remembers a drag of crosses over the map,
    /// UndoButtonView is the "Undo" button in the bar under the hand,
    /// AccuseButtonView is the "Accuse" button next to it,
    /// HintButtonView is the "Hint" button on the right.
    /// There must be no game rules here.
    /// </summary>
    public sealed class LevelSceneBootstrapper : MonoBehaviour
    {
        // The UI at the bottom (the testimony card, the hand and the buttons) may take
        // at most this part of the screen height, the rest is for the map.
        private const float MaxBottomUiPart = 0.6f;

        [Header("Game data")]
        [SerializeField]
        private Season _season;

        // Not in the Season: the rules of the objects are the same in every season.
        [SerializeField]
        private ObjectTypeCatalog _objectTypeCatalog;

        [Header("Presentation")]
        [SerializeField]
        private GridWallsView _gridWallsView;

        [SerializeField]
        private NorthWallsView _northWallsView;

        [SerializeField]
        private BackgroundView _backgroundView;

        [SerializeField]
        private HouseShadowView _houseShadowView;

        [SerializeField]
        private GridView _gridView;

        [SerializeField]
        private GridLinesView _gridLinesView;

        [SerializeField]
        private MapObjectsView _mapObjectsView;

        [SerializeField]
        private RoomLightsView _roomLightsView;

        [SerializeField]
        private CharacterTokensView _characterTokensView;

        [SerializeField]
        private CellHighlightsView _cellHighlightsView;

        [SerializeField]
        private CellMarksView _cellMarksView;

        // An invisible Image under the hand and the buttons, it catches the taps and drags on the map.
        [SerializeField]
        private MapTapArea _mapTapArea;

        [SerializeField]
        private DragTokenView _dragTokenView;

        [SerializeField]
        private UndoButtonView _undoButtonView;

        [SerializeField]
        private AccuseButtonView _accuseButtonView;

        [SerializeField]
        private HintButtonView _hintButtonView;

        [SerializeField]
        private TestimonyCardView _testimonyCardView;
        [SerializeField]
        private TestimonyListView _testimonyListView;

        [SerializeField]
        private HandView _handView;

        [SerializeField]
        private Camera _gameCamera;

        // Free space on the left and on the right of the map, in cells (1 cell = 1 unit).
        // The outer walls will be drawn on the edge of the map, so they need this space.
        [SerializeField]
        private float _horizontalMargin = 0.25f;

        // To look at any level of the season in Play Mode. Later the number will come
        // from the level select menu. From 1, like the player and the level editor count.
        [Header("Testing")]
        [SerializeField]
        private int _levelNumber = 1;

        // On: everybody stands in the cell of the solution, to look at the tokens and at
        // the pale cards of the hand. Off: the start of the level, everybody is in the hand.
        [SerializeField]
        private bool _showSolution;

        // Only a help for the Inspector: a wrong number is fixed at once.
        // LoadLevel still checks it, because the catalog can change after that
        // (a level is removed), and then OnValidate of this scene is not called.
        private void OnValidate()
        {
            if (_season == null || _season.LevelCatalog == null)
                return;

            // Max: with an empty catalog the number stays 1, not 0.
            int levelCount = Mathf.Max(1, _season.LevelCatalog.Levels.Count);
            _levelNumber = Mathf.Clamp(_levelNumber, 1, levelCount);
        }

        private void Start()
        {
            CheckInspectorFields();

            LevelData level = LoadLevel();

            _gridView.Show(level, _season.FloorCatalog);
            _gridLinesView.Show(level, _season.FloorCatalog);
            _mapObjectsView.Show(level, _season.ObjectSpriteCatalog, _gridWallsView.WallThickness);
            _gridWallsView.Show(level.Grid);
            _northWallsView.Show(level.Grid, level.Objects);
            _roomLightsView.Show(level.Grid);
            _houseShadowView.Show(level.Grid);

            PlayerMoves moves = new PlayerMoves(level);

            if (_showSolution)
                ApplySolution(level, moves);

            // The tokens and the hand read the same positions, so they always agree.
            _characterTokensView.Show(level, moves.Placement, _season.PortraitCatalog);
            _handView.Show(level, moves.Placement, _season.PortraitCatalog);

            _testimonyCardView.Init();
            _testimonyCardView.Show(level, _season.PortraitCatalog);

            // The rows of the list are made once, at the start: a level does not change
            // the testimonies. The list stays closed until the scroll button of the card.
            _testimonyListView.Init();
            _testimonyListView.Show(level, _season.PortraitCatalog);

            // Every choice of a character comes here: a tap on a card or on a token,
            // a drag and the hint all select through the hand.
            // After a move nobody is selected (null), but the card keeps the last character:
            // otherwise it would blink after every move.
            _handView.SelectionChanged += characterId =>
            {
                if (characterId.HasValue)
                    _testimonyCardView.ShowCharacter(characterId.Value);
            };

            // BoardChanged comes only after the first move. Now there are no marks at the start,
            // but a saved level will have them.
            _cellMarksView.Show(VisibleMarks.Find(moves.Marks, moves.Placement));

            ConnectInput(level, moves);

            // The background needs to know what the camera sees, so it goes after FitCamera.
            GridCameraLayout cameraLayout = FitCamera(level.Grid);
            _backgroundView.Show(cameraLayout, _gameCamera.aspect);
        }

        // Who listens to whom: the finger, the moves and the pictures do not know each other.
        private void ConnectInput(LevelData level, PlayerMoves moves)
        {
            PlacementController placementController = new PlacementController(moves, _handView);
            DragController dragController = new DragController(moves, placementController);
            MarkDrag markDrag = new MarkDrag(level, moves, placementController);

            // One finger does one thing: it carries a character or draws crosses.
            // While it is busy, the buttons and a second finger must not change the board under it.
            bool IsFingerBusy()
            {
                return dragController.IsDragging || markDrag.IsDragging;
            }

            // After every move the tokens are drawn again. The controller does not know
            // about the tokens, so its tests do not need them.
            // Every move also changes what can be undone and who can be accused,
            // so both buttons are updated here too.
            // The glow of a hint goes out: it was about the old board.
            // The crosses are drawn again: a mark is a move, and a character can cover a mark or leave it.
            placementController.BoardChanged += () =>
            {
                _characterTokensView.Show(level, moves.Placement, _season.PortraitCatalog);
                _undoButtonView.SetAvailable(moves.CanUndo);
                RefreshAccuseButton(level, moves.Placement);
                _cellHighlightsView.Hide();
                _cellMarksView.Show(VisibleMarks.Find(moves.Marks, moves.Placement));
            };

            _mapTapArea.CellTapped += placementController.OnCellTapped;

            _undoButtonView.Init();
            _accuseButtonView.Init();
            _hintButtonView.Init();

            // Not while the finger is busy: the drop of a character would then make
            // its move on a board that has changed under it, and a drag of crosses
            // is one move that is not finished yet (PlayerMoves.Undo would throw).
            _undoButtonView.Clicked += () =>
            {
                if (IsFingerBusy())
                    return;

                placementController.Undo();
            };

            // Not while the finger is busy, like Undo: the character under the finger is not on the map.
            // For now only a message: the answer, the stars and the win screen come later.
            _accuseButtonView.Clicked += () =>
            {
                if (IsFingerBusy())
                    return;

                SolutionCheckResult result = SolutionChecker.Check(level, moves.Placement);

                if (result.IsSolved)
                    Debug.Log("Accusation: right.");
                else
                    Debug.Log("Accusation: wrong.");
            };

            // Not while the finger is busy, like Undo and Accuse. The button is never grey, so it is not
            // updated after a move: grey would tell that everybody stands right.
            // The hint is found at the press, so it is about the board as it is now.
            // Its character is selected in the hand, so one tap on the gold cell makes the move,
            // and the hand scrolls to its card, so the player sees who it is.
            // The text is only in the Console for now: the panel for it comes later.
            _hintButtonView.Clicked += () =>
            {
                if (IsFingerBusy())
                    return;

                Hint hint = HintFinder.Find(level, moves.Placement);
                _cellHighlightsView.Show(HintHighlight.GetCells(hint));

                if (hint.Kind != HintKind.None)
                {
                    _handView.Select(hint.CharacterId);
                    _handView.ScrollToCard(hint.CharacterId);
                }

                Debug.Log(HintMessage.ToTemporaryText(level, hint));
            };

            // BoardChanged comes only after the first move, so the start is set here.
            // With the solution shown both buttons are on: those moves can be undone,
            // and the killer is already alone with the victim.
            _undoButtonView.SetAvailable(moves.CanUndo);
            RefreshAccuseButton(level, moves.Placement);

            // Not while the finger is busy, like the other buttons: a list over the map
            // would hide the board under a character that is still being carried.
            _testimonyCardView.ListRequested += characterId =>
            {
                if (IsFingerBusy())
                    return;

                _testimonyListView.Open(characterId);
            };

            // A drag can start from a token on the map or from a card of the hand.
            // Only the start is different, then both go the same way.
            // A drag from a token takes the character, a drag from any other cell of the house
            // draws crosses. The busy check is needed: MapTapArea stops only a second finger
            // on the map, not a finger on the map while another one carries a card of the hand.
            _mapTapArea.DragStarted += cell =>
            {
                if (IsFingerBusy())
                    return;

                if (dragController.TryStartFromCell(cell, out int characterId))
                {
                    // The character is under the finger now, not on its old cell.
                    _characterTokensView.HideToken(characterId);
                    _dragTokenView.Show(FindPortrait(level, characterId), GetCellPixels());
                    return;
                }

                markDrag.TryStart(cell);
            };

            // The same the other way: no card from the hand while crosses are drawn.
            _handView.CardDragStarted += characterId =>
            {
                if (IsFingerBusy())
                    return;

                if (dragController.TryStartFromHand(characterId))
                {
                    // A dark card: the character also stands on the map, and its token must hide too.
                    _characterTokensView.HideToken(characterId);
                    _dragTokenView.Show(FindPortrait(level, characterId), GetCellPixels());
                }
            };

            // A second finger in the other place also sends its moves and its end:
            // only the finger that has taken the character may move and drop it.
            Action<DragSource, Vector2> move = (source, screenPoint) =>
            {
                if (dragController.IsDraggingFrom(source))
                    _dragTokenView.MoveTo(screenPoint);
            };

            Action<DragSource, Vector2> drop = (source, screenPoint) =>
            {
                if (!dragController.IsDraggingFrom(source))
                    return;

                _dragTokenView.Hide();
                // Before the move: after a wrong drop there is no move, and nothing else
                // would show the token again. After a move the tokens are drawn again anyway.
                _characterTokensView.ShowAllTokens();

                // The hand first: under it there is also a "cell", but outside the house.
                if (_handView.ContainsScreenPoint(screenPoint))
                    dragController.DropOnHand();
                else
                    dragController.DropOnCell(_mapTapArea.ToCell(screenPoint));
            };

            _mapTapArea.DragMoved += screenPoint => move(DragSource.Map, screenPoint);
            _handView.CardDragMoved += screenPoint => move(DragSource.Hand, screenPoint);

            _mapTapArea.DragEnded += screenPoint => drop(DragSource.Map, screenPoint);
            _handView.CardDragEnded += screenPoint => drop(DragSource.Hand, screenPoint);

            // The crosses are drawn at once, under the finger. The changed cells are not used yet:
            // later they will appear one by one with an animation, in the order of the finger.
            markDrag.MarksChanged += _ => _cellMarksView.Show(VisibleMarks.Find(moves.Marks, moves.Placement));

            // Not over the hand: under it there are "cells" of the map that the player does not see.
            _mapTapArea.DragMoved += screenPoint =>
            {
                if (!markDrag.IsDragging || _handView.ContainsScreenPoint(screenPoint))
                    return;

                markDrag.MoveTo(_mapTapArea.ToCell(screenPoint));
            };

            // The point of the end is not marked: the last DragMoved has already given its cell,
            // and over the hand it is not a real cell. BoardChanged then draws the board.
            // Finish does nothing when no crosses are drawn.
            _mapTapArea.DragEnded += _ => markDrag.Finish();
        }

        // Asked at every drag and not once: the camera is fitted later than the input is connected.
        private float GetCellPixels()
        {
            return DragTokenLayout.CalculateCellPixels(_gameCamera.orthographicSize, _gameCamera.pixelHeight);
        }

        private Sprite FindPortrait(LevelData level, int characterId)
        {
            foreach (CharacterData character in level.Characters)
            {
                if (character.Id == characterId)
                    return _season.PortraitCatalog.GetPortrait(character);
            }

            throw new InvalidOperationException($"There is no character {characterId} in the level.");
        }

        // A clear message at the start is better than a NullReferenceException
        // somewhere in the middle of loading.
        private void CheckInspectorFields()
        {
            if (_season == null)
                throw new InvalidOperationException("Season is not assigned.");

            if (_season.LevelCatalog == null)
                throw new InvalidOperationException($"LevelCatalog is not assigned in the season '{_season.name}'.");

            if (_season.FloorCatalog == null)
                throw new InvalidOperationException($"FloorCatalog is not assigned in the season '{_season.name}'.");

            if (_season.ObjectSpriteCatalog == null)
                throw new InvalidOperationException($"ObjectSpriteCatalog is not assigned in the season '{_season.name}'.");

            if (_season.PortraitCatalog == null)
                throw new InvalidOperationException($"PortraitCatalog is not assigned in the season '{_season.name}'.");

            if (_objectTypeCatalog == null)
                throw new InvalidOperationException("ObjectTypeCatalog is not assigned.");

            if (_gridView == null)
                throw new InvalidOperationException("GridView is not assigned.");

            if (_gridLinesView == null)
                throw new InvalidOperationException("GridLinesView is not assigned.");

            if (_mapObjectsView == null)
                throw new InvalidOperationException("MapObjectsView is not assigned.");

            if (_gameCamera == null)
                throw new InvalidOperationException("Game Camera is not assigned.");

            if (_gridWallsView == null)
                throw new InvalidOperationException("GridWallsView is not assigned.");

            if (_northWallsView == null)
                throw new InvalidOperationException("NorthWallsView is not assigned.");

            if (_roomLightsView == null)
                throw new InvalidOperationException("RoomLightsView is not assigned.");

            if (_backgroundView == null)
                throw new InvalidOperationException("BackgroundView is not assigned.");

            if (_houseShadowView == null)
                throw new InvalidOperationException("HouseShadowView is not assigned.");

            if (_characterTokensView == null)
                throw new InvalidOperationException("CharacterTokensView is not assigned.");

            if (_handView == null)
                throw new InvalidOperationException("HandView is not assigned.");

            if (_mapTapArea == null)
                throw new InvalidOperationException("MapTapArea is not assigned.");

            if (_dragTokenView == null)
                throw new InvalidOperationException("DragTokenView is not assigned.");

            if (_undoButtonView == null)
                throw new InvalidOperationException("UndoButtonView is not assigned.");

            if (_accuseButtonView == null)
                throw new InvalidOperationException("AccuseButtonView is not assigned.");

            if (_hintButtonView == null)
                throw new InvalidOperationException("HintButtonView is not assigned.");

            if (_cellHighlightsView == null)
                throw new InvalidOperationException("CellHighlightsView is not assigned.");

            if (_cellMarksView == null)
                throw new InvalidOperationException("CellMarksView is not assigned.");

            if (_testimonyCardView == null)
                throw new InvalidOperationException("TestimonyCardView is not assigned.");

            if (_testimonyListView == null)
                throw new InvalidOperationException("TestimonyListView is not assigned.");
        }

        private LevelData LoadLevel()
        {
            int levelCount = _season.LevelCatalog.Levels.Count;

            // A clear message instead of ArgumentOutOfRangeException. It also covers
            // an empty catalog: then no number is correct.
            if (_levelNumber < 1 || _levelNumber > levelCount)
            {
                throw new InvalidOperationException(
                    $"There is no level {_levelNumber} in the season '{_season.name}': it has {levelCount} levels.");
            }

            TextAsset levelAsset = _season.LevelCatalog.Levels[_levelNumber - 1];

            if (levelAsset == null)
                throw new InvalidOperationException($"Level {_levelNumber} in the season '{_season.name}' is empty.");

            LevelLoader loader = new LevelLoader(_objectTypeCatalog.CreateTypes());

            return loader.Load(levelAsset.text);
        }

        private GridCameraLayout FitCamera(GridData grid)
        {
            // The testimony card is the highest part of the UI at the bottom: the hand
            // and the bar of buttons are under it. So the map goes above the top of the card.
            // Clamp: a broken layout of the UI must not make the map disappear.
            float cardTop = ScreenRects.GetTop((RectTransform)_testimonyCardView.transform);
            float bottomUiPart = Mathf.Clamp(cardTop / _gameCamera.pixelHeight, 0f, MaxBottomUiPart);

            GridCameraLayout layout = GridCameraFitter.Calculate(
                grid.Width,
                grid.Height,
                _gameCamera.aspect,
                _horizontalMargin,
                bottomUiPart);

            // Keep the old z: the camera must stay in front of the map (z = -10),
            // at z = 0 it does not see the sprites.
            Vector3 cameraPosition = _gameCamera.transform.position;

            _gameCamera.transform.position = new Vector3(
                layout.Center.x,
                layout.Center.y,
                cameraPosition.z);

            _gameCamera.orthographic = true;
            _gameCamera.orthographicSize = layout.OrthographicSize;

            return layout;
        }

        // Only for testing. It uses the same moves as the player, so the rest of the scene
        // works the same way with the solution and without it.
        private void ApplySolution(LevelData level, PlayerMoves moves)
        {
            foreach (int characterId in level.Solution.CharacterIds)
            {
                if (!level.Solution.TryGetPosition(characterId, out GridPosition position))
                    continue;

                PlaceResult result = moves.Place(characterId, position);

                // The solution of a correct level has no wrong cells, so this is a mistake in the level.
                if (result != PlaceResult.Placed)
                {
                    throw new InvalidOperationException($"Could not place character {characterId} at solution position {position}.");
                }
            }
        }

        // The rule "who is the suspect" lives in AccuseSuspect, here we only show the answer.
        private void RefreshAccuseButton(LevelData level, PlacementState placement)
        {
            if (AccuseSuspect.TryGetName(level, placement, out string name))
                _accuseButtonView.ShowSuspect(name);
            else
                _accuseButtonView.SetUnavailable();
        }
    }
}
