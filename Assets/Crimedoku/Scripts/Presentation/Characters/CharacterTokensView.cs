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

        // We remember the tokens to remove them when the level is shown again,
        // and by the character id to hide the token of the character that is dragged.
        private readonly Dictionary<int, GameObject> _tokensById = new Dictionary<int, GameObject>();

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

                ShowToken(character, cell, catalog.GetPortrait(character), ringWidth, tokenScale);
            }
        }

        // While the character is dragged, it is under the finger and not on its old cell.
        // A character in the hand has no token: then nothing is hidden, it is not a mistake.
        public void HideToken(int characterId)
        {
            if (_tokensById.TryGetValue(characterId, out GameObject token))
                token.SetActive(false);
        }

        // At the end of every drag, also when there was no move: then nothing draws the tokens
        // again, and the hidden token would stay hidden.
        public void ShowAllTokens()
        {
            foreach (GameObject token in _tokensById.Values)
                token.SetActive(true);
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

            _tokensById.Add(character.Id, token.gameObject);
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

        // The old tokens are removed only at the end of the frame (Destroy), but they leave
        // the dictionary at once: HideToken and ShowAllTokens must see only the new ones.
        private void Clear()
        {
            foreach (GameObject token in _tokensById.Values)
                Destroy(token);

            _tokensById.Clear();
        }
    }
}
