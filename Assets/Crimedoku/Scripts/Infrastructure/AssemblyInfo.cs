// Crimedoku.Infrastructure: everything that connects the game rules (Domain) with the
// outside world: the JSON format of a level, the mapper JSON <-> LevelData, loading of levels.
//
// Infrastructure knows Domain, but Domain must never know Infrastructure.
// Newtonsoft.Json is used only here: the Domain assembly has no reference to it.
//
// This file has no code. It is here because Unity does not compile an assembly without scripts.
