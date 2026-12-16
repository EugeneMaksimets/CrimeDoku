using System;
using System.Collections.Generic;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Infrastructure.Levels
{
    /// <summary>
    /// Makes a LevelData that is ready to play from the text of a level file.
    /// It only connects the steps: LevelJson reads the text, LevelMapper makes a LevelData,
    /// LevelValidator checks the game rules.
    /// There are two kinds of problems, and each one has its own exception:
    /// LevelFormatException (the file is written wrong) and
    /// InvalidLevelException (the file can be read, but the level breaks the rules).
    /// </summary>
    public sealed class LevelLoader
    {
        private readonly IReadOnlyDictionary<string, MapObjectType> _objectTypes;
        private readonly LevelMapper _mapper;
        private readonly LevelValidator _validator;

        // objectTypes is the catalog: type id ("sofa") -> the type.
        // It is here and not in Load, because all levels use the same catalog.
        public LevelLoader(IReadOnlyDictionary<string, MapObjectType> objectTypes)
        {
            if (objectTypes == null)
                throw new ArgumentNullException(nameof(objectTypes));

            _objectTypes = objectTypes;
            _mapper = new LevelMapper();
            _validator = new LevelValidator();
        }

        // It does not check that the level has only one solution: UniquenessSolver can work
        // for minutes on a big grid, so only the level editor and the tests use it, not the game.
        public LevelData Load(string json)
        {
            if (json == null)
                throw new ArgumentNullException(nameof(json));

            LevelDto levelDto = LevelJson.Read(json);
            LevelData level = _mapper.ToLevelData(levelDto, _objectTypes);
            LevelValidationResult validationResult = _validator.Validate(level);

            if (!validationResult.IsValid)
                throw new InvalidLevelException(validationResult.Errors);

            return level;
        }
    }
}
