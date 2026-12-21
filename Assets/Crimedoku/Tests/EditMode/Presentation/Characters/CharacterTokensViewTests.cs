using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Placement;
using Crimedoku.Presentation.Characters;
using Crimedoku.Tests.Domain.TestUtils;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Characters
{
    /// <summary>
    /// Tests for CharacterTokensView with the real token prefab of the game, so they also
    /// find a prefab that lost a child, its mask settings or its sorting layer.
    /// The portrait catalog is made in the test: the tests must not break when an artist
    /// changes the portraits of a season.
    /// Showing a second level is not tested here: the view removes the old tokens
    /// with Destroy, and Unity allows Destroy only in Play Mode.
    /// </summary>
    [TestFixture]
    public class CharacterTokensViewTests
    {
        private const string PrefabPath = "Assets/Crimedoku/Prefabs/CharacterToken.prefab";
        private const string CharacterLayer = "Character";
        private const float Diameter = 0.8f;
        private const float Tolerance = 0.0001f;

        private readonly List<Object> _created = new List<Object>();

        private SortingGroup _prefab;
        private CharacterTokensView _view;
        private PortraitCatalog _catalog;
        private LevelData _level;

        [SetUp]
        public void SetUp()
        {
            _prefab = AssetDatabase.LoadAssetAtPath<SortingGroup>(PrefabPath);
            Assert.IsTrue(_prefab != null, $"There is no prefab with a SortingGroup at {PrefabPath}.");

            _view = CreateView(_prefab);

            // Portraits of different sizes: the view must make all of them fill the ring.
            _catalog = CreateCatalog(("lady", CreateSprite(4, 4)), ("butler", CreateSprite(8, 4)), ("maid", CreateSprite(2, 2)));

            // 1 is in (0, 0), 2 in (1, 2), 3 in (2, 1).
            _level = CreateLevel(("lady", 0, 0), ("butler", 1, 2), ("maid", 2, 1));
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode. The tokens are children, they go too.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- The prefab ----------

        // The ring is drawn over the portrait, the mask cuts only the portrait (its Custom Range
        // is around the order of the portrait), and everything is on the Character layer,
        // so tokens are drawn over the objects and the walls.
        [Test]
        public void Prefab_MaskCutsOnlyPortraitAndRingIsOnTop()
        {
            // Arrange
            SpriteRenderer portrait = _prefab.transform.Find("Portrait").GetComponent<SpriteRenderer>();
            SpriteRenderer ring = _prefab.transform.Find("Ring").GetComponent<SpriteRenderer>();
            SpriteMask mask = _prefab.transform.Find("Mask").GetComponent<SpriteMask>();

            // Assert
            Assert.AreEqual(CharacterLayer, _prefab.sortingLayerName);
            Assert.AreEqual(CharacterLayer, portrait.sortingLayerName);
            Assert.AreEqual(CharacterLayer, ring.sortingLayerName);

            Assert.AreEqual(SpriteMaskInteraction.VisibleInsideMask, portrait.maskInteraction);
            Assert.AreEqual(SpriteMaskInteraction.None, ring.maskInteraction);

            Assert.IsTrue(mask.isCustomRangeActive);
            Assert.Greater(portrait.sortingOrder, mask.backSortingOrder);
            Assert.LessOrEqual(portrait.sortingOrder, mask.frontSortingOrder);
            Assert.Greater(ring.sortingOrder, mask.frontSortingOrder);
        }

        // ---------- Show ----------

        [Test]
        public void Show_Solution_TokenInCellOfEveryCharacter()
        {
            // Act
            _view.Show(_level, _level.Solution, _catalog);

            // Assert
            List<Transform> tokens = GetTokens();

            Assert.AreEqual(3, tokens.Count);
            AssertPosition(0, 0, tokens[0]);
            AssertPosition(1, 2, tokens[1]);
            AssertPosition(2, 1, tokens[2]);
        }

        [Test]
        public void Show_Solution_TokensHavePortraitsOfTheirCharacters()
        {
            // Act
            _view.Show(_level, _level.Solution, _catalog);

            // Assert
            List<Transform> tokens = GetTokens();

            Assert.AreEqual(GetCatalogSprite("lady"), GetPortrait(tokens[0]).sprite);
            Assert.AreEqual(GetCatalogSprite("butler"), GetPortrait(tokens[1]).sprite);
            Assert.AreEqual(GetCatalogSprite("maid"), GetPortrait(tokens[2]).sprite);
        }

        // The name helps to find a token in the Hierarchy.
        [Test]
        public void Show_Solution_TokenNameHasIdAndPortrait()
        {
            // Act
            _view.Show(_level, _level.Solution, _catalog);

            // Assert
            Assert.AreEqual("Token 2 (butler)", GetTokens()[1].name);
        }

        [Test]
        public void Show_Solution_RingIsDiameterWide()
        {
            // Act
            _view.Show(_level, _level.Solution, _catalog);

            // Assert
            SpriteRenderer ring = GetTokens()[0].Find("Ring").GetComponent<SpriteRenderer>();
            Assert.AreEqual(Diameter, ring.bounds.size.x, Tolerance);
            Assert.AreEqual(Diameter, ring.bounds.size.y, Tolerance);
        }

        // Every portrait covers the ring, whatever its size: the short side is as wide as the ring.
        [Test]
        public void Show_PortraitsOfDifferentSizes_EveryOneCoversRing()
        {
            // Act
            _view.Show(_level, _level.Solution, _catalog);

            // Assert
            foreach (Transform token in GetTokens())
            {
                Vector3 size = GetPortrait(token).bounds.size;
                Assert.AreEqual(Diameter, Mathf.Min(size.x, size.y), Tolerance, token.name);
            }
        }

        // Characters in the hand of the player have no cell, so they get no token.
        [Test]
        public void Show_PlacementWithOneOnMap_OnlyThatOneHasToken()
        {
            // Arrange
            PlacementState placement = new PlacementState(_level);
            placement.Place(2, new GridPosition(0, 1));

            // Act
            _view.Show(_level, placement, _catalog);

            // Assert
            Transform token = GetTokens().Single();
            Assert.AreEqual("Token 2 (butler)", token.name);
            AssertPosition(0, 1, token);
        }

        [Test]
        public void Show_NobodyOnMap_NoTokens()
        {
            // Act
            _view.Show(_level, new PlacementState(_level), _catalog);

            // Assert
            CollectionAssert.IsEmpty(GetTokens());
        }

        // ---------- Mistakes ----------

        [Test]
        public void Show_PortraitNotInCatalog_ThrowsWithCharacterAndPortrait()
        {
            // Arrange
            LevelData level = CreateLevel(("lady", 0, 0), ("cook", 1, 2), ("maid", 2, 1));

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => _view.Show(level, level.Solution, _catalog));

            // Assert
            StringAssert.Contains("Character 2", exception.Message);
            StringAssert.Contains("'cook'", exception.Message);
        }

        [Test]
        public void Show_NoPrefab_ThrowsWithClearMessage()
        {
            // Arrange
            CharacterTokensView view = CreateView(null);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => view.Show(_level, _level.Solution, _catalog));

            // Assert
            Assert.AreEqual("Token Prefab is not assigned.", exception.Message);
        }

        // A prefab without the Ring child: a clear message, not a NullReferenceException.
        [Test]
        public void Show_PrefabWithoutRing_ThrowsWithChildName()
        {
            // Arrange
            SortingGroup brokenPrefab = new GameObject("Broken token").AddComponent<SortingGroup>();
            _created.Add(brokenPrefab.gameObject);
            CharacterTokensView view = CreateView(brokenPrefab);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => view.Show(_level, _level.Solution, _catalog));

            // Assert
            Assert.AreEqual("Token Prefab has no child 'Ring' with a SpriteRenderer.", exception.Message);
        }

        [Test]
        public void Show_NullLevel_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(null, _level.Solution, _catalog));
            Assert.AreEqual("level", exception.ParamName);
        }

        [Test]
        public void Show_NullPositions_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(_level, null, _catalog));
            Assert.AreEqual("positions", exception.ParamName);
        }

        [Test]
        public void Show_NullCatalog_ThrowsArgumentNullException()
        {
            var exception = Assert.Throws<ArgumentNullException>(() => _view.Show(_level, _level.Solution, null));
            Assert.AreEqual("catalog", exception.ParamName);
        }

        // ---------- HideToken and ShowAllTokens ----------

        [Test]
        public void HideToken_CharacterOnMap_HidesOnlyItsToken()
        {
            // Arrange
            _view.Show(_level, _level.Solution, _catalog);

            // Act
            _view.HideToken(2);

            // Assert
            List<Transform> tokens = GetTokens();

            Assert.IsTrue(tokens[0].gameObject.activeSelf);
            Assert.IsFalse(tokens[1].gameObject.activeSelf);
            Assert.IsTrue(tokens[2].gameObject.activeSelf);
        }

        // The card of a character in the hand is dragged: there is no token to hide.
        [TestCase(2)]
        [TestCase(99)] // Not in the level: also not a mistake, there is just no token.
        public void HideToken_NoTokenOfCharacter_NothingIsHidden(int characterId)
        {
            // Arrange
            PlacementState placement = new PlacementState(_level);
            placement.Place(1, new GridPosition(0, 0));
            placement.Place(3, new GridPosition(2, 1));
            _view.Show(_level, placement, _catalog);

            // Act
            _view.HideToken(characterId);

            // Assert
            List<Transform> tokens = GetTokens();

            Assert.AreEqual(2, tokens.Count);
            Assert.IsTrue(tokens.All(token => token.gameObject.activeSelf));
        }

        [Test]
        public void ShowAllTokens_AfterHideToken_AllAreShown()
        {
            // Arrange
            _view.Show(_level, _level.Solution, _catalog);
            _view.HideToken(1);
            _view.HideToken(3);

            // Act
            _view.ShowAllTokens();

            // Assert
            Assert.IsTrue(GetTokens().All(token => token.gameObject.activeSelf));
        }

        [Test]
        public void HideToken_SecondTime_StaysHidden()
        {
            // Arrange
            _view.Show(_level, _level.Solution, _catalog);
            _view.HideToken(2);

            // Act
            _view.HideToken(2);

            // Assert
            Assert.IsFalse(GetTokens()[1].gameObject.activeSelf);
        }

        [Test]
        public void HideTokenAndShowAllTokens_BeforeShow_DoNotThrow()
        {
            Assert.DoesNotThrow(() => _view.HideToken(1));
            Assert.DoesNotThrow(() => _view.ShowAllTokens());
        }

        // ---------- Helpers ----------

        private List<Transform> GetTokens()
        {
            return _view.transform.Cast<Transform>().ToList();
        }

        private static SpriteRenderer GetPortrait(Transform token)
        {
            return token.Find("Portrait").GetComponent<SpriteRenderer>();
        }

        private Sprite GetCatalogSprite(string portraitId)
        {
            Assert.IsTrue(_catalog.TryGetSprite(portraitId, out Sprite sprite));
            return sprite;
        }

        private static void AssertPosition(int x, int y, Transform token)
        {
            Assert.AreEqual(x, token.localPosition.x, Tolerance, token.name);
            Assert.AreEqual(y, token.localPosition.y, Tolerance, token.name);
        }

        // A 3 x 3 level of one room; character 1 is the victim.
        private static LevelData CreateLevel(params (string portraitId, int x, int y)[] characters)
        {
            CharacterData[] cast = new CharacterData[characters.Length];
            (int, int, int)[] solution = new (int, int, int)[characters.Length];

            for (int i = 0; i < characters.Length; i++)
            {
                int id = i + 1;
                CharacterRole role = id == 1 ? CharacterRole.Victim : CharacterRole.Suspect;
                cast[i] = new CharacterData(id, $"name.{id}", "bio", role, characters[i].portraitId);
                solution[i] = (id, characters[i].x, characters[i].y);
            }

            return new LevelBuilder(3, 3)
                .WithBackgroundRoom(1)
                .WithCharacters(cast)
                .WithSolution(solution)
                .Build();
        }

        // The fields are private, so we fill them like the Inspector does.
        private CharacterTokensView CreateView(SortingGroup prefab)
        {
            CharacterTokensView view = new GameObject("CharacterTokensView").AddComponent<CharacterTokensView>();
            _created.Add(view.gameObject);

            SerializedObject serializedView = new SerializedObject(view);
            serializedView.FindProperty("_tokenPrefab").objectReferenceValue = prefab;
            serializedView.FindProperty("_diameter").floatValue = Diameter;
            serializedView.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private PortraitCatalog CreateCatalog(params (string id, Sprite sprite)[] entries)
        {
            PortraitCatalog catalog = ScriptableObject.CreateInstance<PortraitCatalog>();
            catalog.name = "TestPortraits";
            _created.Add(catalog);

            SerializedObject serializedCatalog = new SerializedObject(catalog);
            SerializedProperty list = serializedCatalog.FindProperty("_entries");
            list.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_id").stringValue = entries[i].id;
                entry.FindPropertyRelative("_sprite").objectReferenceValue = entries[i].sprite;
            }

            serializedCatalog.ApplyModifiedPropertiesWithoutUndo();
            return catalog;
        }

        // A picture of width x height pixels at 4 pixels per unit.
        private Sprite CreateSprite(int width, int height)
        {
            Texture2D texture = new Texture2D(width, height);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 4f);

            _created.Add(sprite);
            _created.Add(texture);
            return sprite;
        }
    }
}
