using System;
using System.Collections.Generic;
using Crimedoku.Domain.Character;
using Crimedoku.Domain.Grid;
using Crimedoku.Domain.Level;
using UnityEngine;
using UnityEngine.Rendering;

namespace Crimedoku.Presentation.Characters
{
    /// <summary>
    /// Draws the characters that stand on the map: a round token with the portrait
    /// of the character in every cell where somebody stands. Characters in the hand
    /// get no token here: the hand is drawn by its own view.
    /// It takes "who stands where" as ICharacterPositions, so the same code shows
    /// the solution of the level and the placement of the player.
    /// </summary>
    public sealed class CharacterTokensView : MonoBehaviour
    {
        // The names of the children of the token prefab that the code changes.
        private const string PortraitChildName = "Portrait";
        private const string RingChildName = "Ring";

        // The root has a SortingGroup: the token is drawn as one picture, and its round
        // SpriteMask cuts only its own portrait, not the portraits of other tokens.
        // Children: Portrait (SpriteRenderer, Visible Inside Mask), Mask (SpriteMask),
        // Ring (SpriteRenderer over the portrait).
        [SerializeField]
        private SortingGroup _tokenPrefab;

        // In cells: the outer size of the gold ring.
        [SerializeField, Range(0.1f, 1f)]
        private float _diameter = 0.8f;

        // We remember the tokens to remove them when the level is shown again.
        private readonly List<GameObject> _tokens = new List<GameObject>();

        public void Show(LevelData level, ICharacterPositions positions, PortraitCatalog catalog)
        {
            if (level == null)
                throw new ArgumentNullException(nameof(level));

            if (positions == null)
                throw new ArgumentNullException(nameof(positions));

            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));

            SpriteRenderer prefabRing = FindPart(_tokenPrefab, RingChildName, "Token Prefab");
            FindPart(_tokenPrefab, PortraitChildName, "Token Prefab");

            if (prefabRing.sprite == null)
                throw new InvalidOperationException("Token Prefab has no ring picture.");

            float ringWidth = prefabRing.sprite.bounds.size.x;
            float tokenScale = CharacterTokenLayout.CalculateTokenScale(_diameter, ringWidth);

            Clear();

            foreach (CharacterData character in level.Characters)
            {
                if (!positions.TryGetPosition(character.Id, out GridPosition cell))
                    continue;

                ShowToken(character, cell, GetPortrait(character, catalog), ringWidth, tokenScale);
            }
        }

        // The portrait must be there: a token without a face would be a stranger on the map.
        // SeasonTests check every level of the game, so this happens only with a broken season.
        private static Sprite GetPortrait(CharacterData character, PortraitCatalog catalog)
        {
            if (!catalog.TryGetSprite(character.PortraitId, out Sprite portrait))
            {
                throw new InvalidOperationException(
                    $"Character {character.Id} has the portrait '{character.PortraitId}', but it is not in {catalog.name}.");
            }

            return portrait;
        }

        private void ShowToken(CharacterData character, GridPosition cell, Sprite portrait, float ringWidth, float tokenScale)
        {
            SortingGroup token = Instantiate(_tokenPrefab, transform);
            token.name = $"Token {character.Id} ({character.PortraitId})";

            // Local position: if we move the view, the tokens move with it.
            token.transform.localPosition = CharacterTokenLayout.CalculateCenter(cell);
            token.transform.localScale = new Vector3(tokenScale, tokenScale, 1f);

            SpriteRenderer portraitRenderer = FindPart(token, PortraitChildName, token.name);
            portraitRenderer.sprite = portrait;

            float portraitScale = CharacterTokenLayout.CalculatePortraitScale(ringWidth, portrait.bounds.size);
            portraitRenderer.transform.localScale = new Vector3(portraitScale, portraitScale, 1f);

            _tokens.Add(token.gameObject);
        }

        // A clear message about a broken prefab instead of a NullReferenceException.
        private static SpriteRenderer FindPart(SortingGroup token, string childName, string owner)
        {
            if (token == null)
                throw new InvalidOperationException($"{owner} is not assigned.");

            Transform child = token.transform.Find(childName);
            SpriteRenderer spriteRenderer = child != null ? child.GetComponent<SpriteRenderer>() : null;

            if (spriteRenderer == null)
                throw new InvalidOperationException($"{owner} has no child '{childName}' with a SpriteRenderer.");

            return spriteRenderer;
        }

        private void Clear()
        {
            foreach (GameObject token in _tokens)
                Destroy(token);

            _tokens.Clear();
        }
    }
}
