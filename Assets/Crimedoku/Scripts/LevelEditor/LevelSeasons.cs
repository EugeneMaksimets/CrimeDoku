using System;
using System.Collections.Generic;
using System.Linq;
using Crimedoku.Infrastructure.Levels;
using Crimedoku.Presentation.Seasons;
using UnityEngine;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// Finds the season of a level file. The level file does not know its season:
    /// the season knows its levels (its LevelCatalog). The editor needs the season
    /// to offer only the floors of its era.
    /// </summary>
    public static class LevelSeasons
    {
        // 1. The season whose LevelCatalog has this file.
        // 2. A new level is in no catalog yet. "Add to the game" will put it into
        //    newLevelsCatalog, so it gets the season of that catalog.
        // null = no season fits. A level can be in only one season (SeasonTests check it),
        // so the first found season is the only one.
        public static Season Find(IEnumerable<Season> seasons, TextAsset file, LevelCatalog newLevelsCatalog)
        {
            if (seasons == null)
                throw new ArgumentNullException(nameof(seasons));

            // "!= null", not "?.": Unity says a deleted asset is null only through "==".
            List<Season> knownSeasons = seasons
                .Where(season => season != null && season.LevelCatalog != null)
                .ToList();

            if (file != null)
            {
                Season seasonOfFile = knownSeasons.FirstOrDefault(
                    season => LevelCatalogList.FindNumber(season.LevelCatalog, file) > 0);

                if (seasonOfFile != null)
                    return seasonOfFile;
            }

            if (newLevelsCatalog == null)
                return null;

            return knownSeasons.FirstOrDefault(season => season.LevelCatalog == newLevelsCatalog);
        }
    }
}
