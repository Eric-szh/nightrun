using NightRun.Rules;

namespace NightRun
{







    internal static class Folder
    {
        public const string Id = "nightrun.folder";
        public const string Sprite = "nightrun_folder";
        public const int Inner = 6;


        public static GameItem Make()
        {
            GameItem item = ItemDirectory.CreateEmptyItem(Id);
            item.SetSpriteAndShapeFromMod(NightRunMod.Id, Sprite);
            item.name = Loc.T("nightrun.folder.name");
            item.shortDescription = Loc.T("nightrun.folder.desc");
            item.unitValue = 0;
            var built = DirectoryUtils.CreateGridWindow(Inner, Inner);
            item.SetContentWindow(built.Item1);
            item.SetGameItemType("DOCUMENT");
            item.EnableTag("DOCUMENT", false);
            item.EnableTag("IMPORTANT_TAG", false);
            item.EnableTag("CONTAINER_TAG", false);
            ContainerHelper.AllowOnlyTaggedItem(built.Item2, "TUTORIAL_PAPER_TAG", false, false);
            AudioHelper.InitCartonCard(item);
            return item;
        }
    }
}
