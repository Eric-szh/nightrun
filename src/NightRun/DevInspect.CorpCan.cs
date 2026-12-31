#if !NR_RELEASE
using NightRun.Rules;

namespace NightRun
{




    internal static partial class DevInspect
    {
        private const string CcCan = "corp_presence_fresh_meat_can";
        private static GameItem _ccCan;
        private static int _ccFed, _ccKcal;
        private static bool _ccMay;

        private static void AddCorpCanSteps()
        {
            ExpEnter("range-half", "公司增强的鲜肉罐头");
            SqStep("cc-eat", "带着一罐鲜肉罐头，照原版双击的入口吃", "罐头没了，饱食涨了", b =>
            {
                BattleView.DevReset();
                string why;
                _ccCan = RunSession.DevFound(CcCan, out why);
                if (_ccCan == null) return Fail("罐头生成不了：" + why);
                if (b.Player.Needs == null) b.Player.Needs = NightRun.Rules.Needs.Start(b.Cfg);
                b.Player.Needs.Fed = 800;
                b.Player.AP = b.Cfg.ActionPoints;
                _ccFed = b.Player.Needs.Fed;
                _ccKcal = Provisions.Kcal(_ccCan);
                _ccMay = _ccCan.MayActivateSlotItem() && _ccCan.CanActivateSlotItem();
                _ccCan.ActivateSlotItem();
                BattleView.DevSettle();
                return true;
            }, b =>
            {
                int fed = b.Player.Needs.Fed;
                string note = "饱食 " + _ccFed + " → " + fed + "（" + _ccKcal + " 千卡），罐头没了 " + !GAlive(_ccCan);
                return MtWant("真双击问不过", _ccMay) + MtWant(note, fed > _ccFed && !GAlive(_ccCan));
            });
            SqStep("cc-gun", "右手公司增强的左轮，双击换弹问得过", "右手块是罗森手作左轮", b =>
            {
                string why;
                if (!RunSession.DevHoldGunId("corp_presence_rosen_revolver", "罗森左轮", out why)) return Fail("拿不到右手：" + why);
                GameItem gun = GearWindow.ItemIn(1);
                if (gun == null) return Fail("右手没有枪");
                _ccMay = gun.MayActivateSlotItem() && gun.CanActivateSlotItem();
                return true;
            }, b => MtWant("真双击问不过", _ccMay));
        }
    }
}
#endif
