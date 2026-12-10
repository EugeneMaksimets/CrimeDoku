using Crimedoku.Domain.MapObjects;

namespace Crimedoku.Tests.Domain.TestUtils
{
    /// <summary>
    /// Ready object types for tests: two you can stand on and one you can not.
    /// Types can not be changed after creation, so all tests can share the same instances.
    /// </summary>
    internal static class TestObjectTypes
    {
        // A character can sit on a sofa: the cell is free.
        public static readonly MapObjectType Sofa = new MapObjectType("sofa", true);

        // A second type you can stand on: for tests that need "another free object".
        public static readonly MapObjectType Rug = new MapObjectType("rug", true);

        // Nobody can stand on a table: the cell is Blocked.
        public static readonly MapObjectType Table = new MapObjectType("table", false);
    }
}
