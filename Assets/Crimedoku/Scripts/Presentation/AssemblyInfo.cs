// Crimedoku.Presentation: everything that the player sees and touches: the map on sprites,
// the characters, the cards with clues, the buttons.
//
// Presentation knows Domain and Infrastructure, but they must never know Presentation.
// It only shows the level and tells the Domain what the player did: the rules of the game
// stay in Domain.
//
// Sizes on the map: one cell = 1 unit, and the center of the cell (x, y) is at the point (x, y).
//
// This file has no code. It is here because Unity does not compile an assembly without scripts.
