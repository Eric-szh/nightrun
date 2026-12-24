namespace YourMod
{
    /// <summary>
    /// 《附属模组指南》"做出第一把枪"用：读档后往店里放一把样板枪，方便试。发布前删掉。
    /// For "Your First Gun" in the guide: puts the sample rifle in your store after loading, so you can try it. Remove before release.
    /// </summary>
    internal static class TestGun
    {
        // [put_in_store]
        internal static void PutInStore()
        {
            ModHook.OnGameLoadedLate += () =>
            {
                GameItem gun = ModHelper.SpawnItem("yourmod.rifle");
                if (gun != null) ModHelper.MoveItemToInventory(gun);
            };
        }
        // [/put_in_store]
    }
}
