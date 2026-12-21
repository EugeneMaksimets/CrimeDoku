namespace Crimedoku.Presentation.Hand
{
    /// <summary>
    /// How one card of the hand must look now. The result of HandCards.
    /// The states can come together: a selected card of a character on the map,
    /// a victim that is already on the map.
    /// </summary>
    public readonly struct HandCardLook
    {
        public int CharacterId { get; }

        // A black ribbon in the corner of the card.
        public bool IsVictim { get; }

        // The character stands on the map: the card stays in its place, but pale,
        // so the order of the hand does not jump while the player plays.
        public bool IsOnMap { get; }

        // A gold glow around the card.
        public bool IsSelected { get; }

        public HandCardLook(int characterId, bool isVictim, bool isOnMap, bool isSelected)
        {
            CharacterId = characterId;
            IsVictim = isVictim;
            IsOnMap = isOnMap;
            IsSelected = isSelected;
        }
    }
}
