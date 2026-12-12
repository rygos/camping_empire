namespace CampingEmpire.Application
{
    public static class SceneCatalog
    {
        public const string Bootstrap = "Bootstrap";
        public const string MainMenu = "MainMenu";
        public const string World = "World";
        public const string Directory = "Assets/CampingEmpire/Scenes";

        public static string PathFor(string sceneName) => Directory + "/" + sceneName + ".unity";
    }
}
