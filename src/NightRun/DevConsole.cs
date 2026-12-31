#pragma warning disable CS0618
#if !NR_RELEASE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NightRun.Rules;
using NightRunShared;
using UnityEngine;

namespace NightRun
{

    internal class ConsoleTicker : MonoBehaviour
    {
        private void Update()
        {
            long perf = PerfMeter.Now();
            try { DevConsole.Channel.Tick(); DevDemo.Tick(); PerfMeter.Add("控制台指令", perf); }
            catch (Exception e) { ProbeLog.Line("!! [控制台] 每帧出错：" + e.GetType().Name + ": " + e.Message); }
        }
    }









    internal static class DevConsole
    {

        internal static readonly ConsoleChannel Channel = new ConsoleChannel(NightRunMod.Id, Run, AfterRun, s => ProbeLog.Line("!! [控制台] " + s));

        private static GameObject _go;
        private static int _runs;

        public static void Boot()
        {
            if (!NightRunMod.Dev || _go != null) return;
            _go = new GameObject("nightrun_console");
            UnityEngine.Object.DontDestroyOnLoad(_go);
            _go.AddComponent<ConsoleTicker>();
            ProbeLog.Line("[控制台] 每帧钩子挂上了，等 " + ConsoleChannel.RequestFile);
        }


        private static void AfterRun(ConsoleRequest r, bool ok, long ms, string body)
        {
            _runs++;
            ProbeLog.Line("[控制台] 第 " + _runs + " 条：" + r.Cmd + " " + string.Join(" ", r.Pos.ToArray()) + " → " + (ok ? "成功" : "失败") + "，" + ms + " 毫秒（序号 " + r.Seq + "）");
            ProbeLog.Write();
        }


        private static void Trace(string s) { ProbeLog.Line("[控制台] " + s); }




        internal const int TermMaxLines = 8;






        internal static string RunInProcess(string line, out bool ok)
        {
            var r = new ConsoleRequest { Seq = "in-process" };
            string[] toks = (line ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < toks.Length; i++)
            {
                if (i == 0) { r.Cmd = toks[0].ToLowerInvariant(); continue; }
                int eq = toks[i].IndexOf('=');
                if (eq > 0) r.Kv[toks[i].Substring(0, eq).ToLowerInvariant()] = toks[i].Substring(eq + 1);
                else r.Pos.Add(toks[i]);
            }
            ProbeLog.Line("[终端] $ " + string.Join(" ", toks));
            string body;
            try { body = Run(r, out ok); }
            catch (Exception e)
            {
                ok = false;
                body = "出错：" + e.GetType().Name + ": " + e.Message;
            }
            string[] lines = (body ?? "").Replace("\r", "").TrimEnd('\n').Split('\n');
            int n = lines.Length;
            if (n == 1 && lines[0] == "") ProbeLog.Line("[终端] → （没有返回）");
            for (int i = 0; i < n && i < TermMaxLines; i++) ProbeLog.Line("[终端] → " + lines[i]);
            if (n > TermMaxLines) ProbeLog.Line("[终端] → …共 " + n + " 行");
            if (!ok) ProbeLog.Line("[终端] → （指令报失败）");
            return body ?? "";
        }

        internal static string RunInProcess(string line)
        {
            bool ok;
            return RunInProcess(line, out ok);
        }



        private static string Run(ConsoleRequest r, out bool ok)
        {
            ok = true;
            switch (r.Cmd)
            {
                case "ping": return "pong\nbuild=" + NightRunMod.BuildKind + "\nscene=" + Scene() + "\ntime=" + Time.realtimeSinceStartup.ToString("0.0");
                case "help": case "": return Help();
                case "state": return State();
                case "items": return Items(r, out ok);
                case "layout": return Layout(r);
                case "log": return Log(r);
                case "lines": return Lists(r, out ok);
                case "spawn": return Spawn(r, out ok);
                case "batonmod": return BatonMod(r, out ok);
                case "set": return Set(r, out ok);
                case "scene3d": return BattleView.DevScene3D(r, out ok);
                case "skip": return GameCmds.Skip(r, DevCmds.DismissCustomers, out ok);
                case "goto": return Goto(r, out ok);
                case "act": return Act(r, out ok);
                case "dev": return Dev(r, out ok);
                case "click": return DevConsoleUi.Click(r, out ok);
                case "type": return DevConsoleUi.Type(r, out ok);
                case "move": return DevConsoleUi.Move(r, out ok);
                case "dragblock": { string res = DevDragBlock.Set((r.P(0) ?? "off").Trim().ToLowerInvariant()); ok = res.StartsWith("拖放拦截"); return res; }
                case "modscan": return DevConsoleUi.ModScan(r, out ok);
                case "mod": return DevConsoleUi.Mod(r, out ok);
                case "moddata": return ModData(r, out ok);
                case "bag": return DevConsoleBag.Bag(r, out ok);
                case "measure": return DevConsoleBag.Measure(out ok);
                case "key": return DevConsoleBag.Key(r, out ok);
                case "hit": return DevConsoleBag.Hit(r, out ok);
                case "routemap": return DevConsoleBag.RouteMapCmd(r, out ok);
                case "shelf": return DevConsoleBag.Shelf(r, out ok);
                case "modcfg": return DevConsoleBag.ModCfg(r, out ok);
                case "home": return DevConsoleBag.Home(out ok);
                case "shutter": return GameCmds.Shutter(out ok);
                case "fillstore": return DevConsoleBag.FillStore(r, out ok);
                case "store": return DevConsoleBag.Store(r, out ok);
                case "look": return Look(r, out ok);
                case "challenge": return ChallengeCmd(r, out ok);
                case "ground": return GroundCmd(r, out ok);
                case "board": return BoardCmd(r, out ok);
                case "cell": return CellCmd(r, out ok);
                case "card": return CardCmd(r, out ok);
                case "stealth": return StealthCmd(r, out ok);
                case "video": return DevInspect.Video(r, out ok);
                case "demo": return DevDemo.Cmd(r, out ok);
                case "stage": return DevStage.Cmd(r, out ok);
                default:
                    ok = false;
                    return "不认识的指令：" + r.Cmd + "\n" + Help();
            }
        }

        private static string Help()
        {
            return string.Join("\n", new[]
            {
                "ping                                    看 mod 在不在、是哪一版",
                "state                                   在哪（scene）、店里第几天、现金、顾客；夜行里的地点、窗口、回合、行动点、两只手、备弹、场上的人",
                "items [where=carried|shop|all] [id=物品id片段] [uid=编号]   物品：编号 uniqueId、物品 id、件数、剩几发、在哪、名字、图标缩放 scale=（正常 1）",
                "layout [kind=种类,种类] [grep=字]        画面布局（和 layout.txt 同一份），可按种类、字筛",
                "log [n=40] [grep=字]                     mod 日志最后 n 行",
                "lines stats|moments [grep=字]            打印此刻的加成清单 / 战斗时机清单，从上到下就是先后（看板 1108）；在战斗里打的是这一局用的那份",
                "spawn <物品id> [where=去处] [n=1] [rounds=发数] [dur=护甲剩几点耐久] [fit=配件id,配件id] [class=sniper|mg|rifle|smg] [hand=carbon|aluminum|gold][water=pure|hq|base|ghost|rust|gutter] [rats=small|mid|big（只给 nightrun.ratpack：装好 3 只 350 克 / 6 只 400 克 / 12 只 400 克的活老鼠）] [discard=1]   生成（水瓶生成出来是空的，water= 灌满一种成品水）；去处：店里 ground（外出地面，默认）/backpack/packslot（背包本身放进背包槽）/pocket.left/pocket.right/backcounter/frontcounter/inventory；夜行里 left/right/util1/util2/armor1/armor2/backpack/ground（默认）/pocket.left/pocket.right；box 或 box:<编号> 放进这间房那只箱子的清单（编号从 0 数、默认 0；搜箱子打开时才出现，n= 有效，rounds/water 不适用）",
                "set ap <n>                               战斗中把行动点改成 n",
                "set god on|off / set oneshot on|off      试玩用的无敌、秒杀（看板 952）",
                "set enemypain <人编号或种类片段> <n>       战斗中把一个敌人的疼痛改成 n（0 到上限），摆“再挨一下就疼到动不了”（看板 664）",
                "set enemystun <人编号或种类片段>          战斗中让一个敌人这一回合晕着不动",
                "set enemyhp <人编号或种类片段> <n>         战斗中把一个敌人的生命改成 n（1 到上限），只改数、重画头顶血条",
                "set hp <n>                               战斗中把主角生命改成 n（1 到上限）；n 写 0 就倒地（有嗅盐会自动用掉、以 1 血站起来）。墙角靶场里你不会倒下：只能设 1 以上，测倒地进别的房间（goto room <slug>）",
                "cell drain <物品id或uid> <千焦>          找手格、身上（外出时带着的：地面、背包、口袋、装备格）、店里，第一件该 id 的武器，在它的子物品里找插着的能量电池，调原版 PowerHelper.DrawPowerSource 扣电；回报扣前、扣后的电量、用的哪种办法找到的电池、原版 MachineHelper.GetBatterySlot 取不取得到同一块（电击武器电池槽验收用）",
                "set bleed <0|1>                          战斗中让主角流血（1）或止住（0）：走规则里同一个流血状态，之后双击绷带、药膏、植皮片、鱼卵、医疗用品照常止血；state 的 bleeding= 看现在流不流",
                "set difficulty normal|expert|master     战斗中把这一间房的难度改掉（开发直接进的房按普通建）；之后 card 定专家、大师的卡按这个难度的牌组抽（体验汇报摆钻地，看板 508）",
                "set stomach <0|1>                       让主角肠胃不适（1）或治好（0）：改规则层 Needs.Sick（噬菌霉素片治的那个），路线图上改房间之间那一份、房间里改这间房的那一份；原来不启用饱食水分的地点会新开一份",
                "set visits <n>                           直接把原版 PlayerStore.visitLeftTonight（今晚可外出次数）改成 n，回报改前改后：模拟下层区地图\"家门口免费外出\"离开时加 1 的那一下，测今晚不外出的退还不叠加",
                "fillstore [all] [留空格数] | fillstore spots | fillstore clear   spots：对记着原处的每件东西，在它原来的库存、原来的格子上放一件同占地的螺丝，读回每格被谁占、报占住了没有。店里能放东西的地方（后台柜台、主库存、展示柜、储藏区的容器；加 all 再塞冰箱、工具箱、暗格等别的容器和记着原处的容器）用原版小物件塞满，每处可留 N 个空格；回报每处塞了多少、还剩多少空格。clear 删掉这条指令塞进去的东西（测回店时店里放不下那几级用）",
                "store space                              店里主库存、后台柜台、展示柜还放得下几个中背包（主库存先放一个储藏区再数）；量完删掉探子",
                "store clear [dry=1] [inv=main,back,showcase] [drop=片段,…] [keep=片段,…]  做固定测试档腾空位：删掉这几处最外面一层的物品（默认只清主库存）；装着东西的、储藏区、背包、武器留着，drop= 点名的照删（连里面的）。删了就没了",
                "dev heal                                 伤势清零、伤口标稳定（同开发面板'伤势清零'；dev save 后进存档）",
                "dev place <人编号或种类片段> <x> <y>       战斗中把一个敌人挪到那一格（编号、种类看 state 的 unit 行）；格子要在地图里、是空地、没人，否则拒绝并说原因；摆完重画",
                "set rounds <n> uid=<编号>               按发计数的子弹改成剩 n 发；是手上的枪就改弹匣里的发数",
                "set loaded <n> hand=left|right           手上那把枪弹匣里改成 n 发",
                "set jam <千分之几> hand=left|right        战斗中改手上那把枪的卡壳率（0 不会卡），体验剧本摆他亲手开枪的场面用",
                "skip customers                           遣散当前顾客和排队的人",
                "skip dialog [choice=序号]                对话往下推一下（和点对话框一样）；有选项时用 choice 选第几个（从 0 数）",
                "goto load [slot=存档位]                  主菜单读档（默认最近的存档位）",
                "goto reload                             游戏里读档（重载场景，走原版 PlayerStore.LoadGame，触发 OnGameLoadedInit；和快速读档同一条路）",
                "goto night                               店里强行出门去夜行地点（到了是目标板）",
                "goto route                               夜行里摆出路线图（已有路线就回到它，没有就按营地生成一条，只改内存）",
                "goto board                               夜行里回到目标板（关掉路线图、结算，重新打开目标板，只改内存）；在店里就先出门（和 goto night 同一步），到了是目标板",
                "board site <den|rat|scav>                目标板上选这个地点（和点左边地点卡同一个入口：只改选中的是谁、重画目标板，不出发；出发用 goto site）",
                "ground clear [all=1]                     店里或目标板上把外出地面的东西收走，给 spawn 腾地方（夜里的同时从这趟带着的清单里去掉）；地面上的容器默认留着，all=1 连容器和里面的东西一起收；战斗、路线图上拒绝",
                "set insurance on|off                     开通 / 关掉夜行保险（人脉面板里那一条的状态，不花钱）；目标板开着就重画",
                "set upper on|off                         开通 / 关掉上层区储藏室（人脉面板里那一条的状态，不花钱）",
                "set insured 1|0                          目标板上这一趟投保（走点'投保'同一个 BuyInsurance，真付保费；要先开通、够钱、没勾挑战不投保）/ 不投保（清掉投保记号，保费不退）",
                "goto site <den|rat|scav|地点id>          目标板上选这个地点、出发（路线图）",
                "goto node <路线图上的编号|boss> [any=1]  进路线图上第几间房（boss：难关房）",
                "goto room <房间slug> [arm=1] [seed=<整数>]  直接进一间房（店里就先出门）；goto rooms 列出全部 slug；seed 定死这间房的随机数，同一个种子每次一样",
                "dev roomrec                              交出这间房从进门到现在的逐步记录（JSON，给不开游戏的预演 tools/video/rehearse 用）；交出之后这间房不再记",
                "goto regress                             进真鼠标回归房",
                "goto shop                                夜行里回店（原版回店流程，不问地面上的东西）",
                "goto wild [den|rat|scav|地点id]          店里打开王尔德人脉面板、点这个地点的平息风声",
                "act mode hand=right（点模式按钮切连发/扫射/单发） | act shoot hand=right target=<人编号> | shootat hand= x= y= | reload hand= [rounds=Standard|Piercing|NonLethal] | endturn | move x= y= | aim hand= | clearjam hand= | melee hand= target= | zap hand= target=<人编号>（脉冲卫士远程电击，同 BattleAction.Zap；回报目标的生命和护甲值） | band hand= x1= y1= x2= y2=（机枪压一段：自动切压制档，点开火再点线的两头；录视频加 play=1，看板 632） | volley target=<人编号>（齐射：点底栏齐射再点他三下，两只手都打他，要两只手拿枪） | opendoor target= | search target= | leave  [play=1：动画照真点那样播，录视频用；不给就当场跳到播完]",
                "stage on [x y] [cursor=hide] | off | state   演出（录视频，看板 1041）：换上假鼠标（界面只认它、不认真鼠标，游戏不在前台也照演），游戏自己画光标；坐标同 layout（左上原点）",
                "stage move <x> <y> [ms=] | click [<x> <y>] [button=right] [n=2] | down|up [button=] | drag <x1> <y1> <x2> <y2> | wait <ms>   排进时间轴，马上返回；state 的 busy=0 表示演完",
                "stage cursor show|hide | stage fate hit|cover|dodge|pass|off | stage ghost 0|1|2|3   画不画光标；之后每一发开枪都落在这一档（换房间也生效）",
                "dev keepsite 1|0                         goto room 进房间时也设上地点（手摆房另加莽夫认地点，看板 895）",
                "dev downall | objective | returner [add=1]放倒全部敌人 / 标记任务完成 / 扒手下回合回来（add=1：这间房不是扒手出门了也先记一个要回来的人）（DevCmds）",
                "dev detail 1|0                           命中牌子和提示框一直展开明细（像按住明细键）/ 照常；体验剧本截图用",
                "dev hold <物品id>                         战斗里右手换成身上（地面、背包里）这把枪，同无人测试的 DevHoldGunId；开发进房自动给的双手冲锋枪占着手时用（看板 477）",
                "dev fitmod <配件id>                       给右手那把枪装一件配件（GameBridge.DevFitMod，和 spawn 的 fit= 同一个函数）；摆改枪面板的体验剧本用（看板 948）",
                "dev disarm left|right|back              勾轻装出发后照夺械摸走那只手的武器 / 把摸走的放回地面当作拿回来（看板 543）",
                "dev panel 0|1                           藏起 / 露出开发版才有的'夜行'地点小窗（同 F8）；体验截图卡先藏，免得压住画面",
                "dev tip id=<物品id>                      和 dev tip uid= 一样弹这件东西的提示框，按物品 id 找第一件（体验剧本 spawn 完不知道编号）",
                "dev routedone                            路线图上的房间全标成做完了，撤离点都能直接点（只改内存；体验汇报摆撤离，看板 489）",
                "dev save                                 调原版 PlayerStore.SaveGame()（和睡觉结算同一个函数）存进当前存档槽；测\"存档、重开、读档还在\"用它。回报槽号、存档预览时间有没有往前走；存的是内存里现在的状态，开发指令摆过的东西也进存档，只在测试存档上用",
                "dev frames [clear]                       量卡顿：clear 清零，再发一次读清零以来战斗画面的帧数、最长一帧、超过 33 毫秒的帧数",
                "dev down  让自己倒下，已清场的房间里也进正常的倒下结算（嗅盐算用过、生命设 0、报结算；set hp 0 在房间里倒下时也一样）",
                "dev mentor                               店里把导师（不能遣散）排进顾客队伍：摆\"关不了店\"的场面",
                "card <人编号|种类片段|boss> <卡名> [打谁]   打谁写 hero、我方人编号或种类片段，不写照规则挑。战斗中定死一个敌人这一回合亮的意图卡（他下一次行动出这张；包一层巡检的 ForceCard：他翻脸、牌堆只放这一张、走真规则抽）。卡名写枚举名 CartelLever、卡 id cartel_lever 或界面卡名 拉闸；boss 是账房头目。这回合用不上的照规则换底子卡、报失败（看板 252）",
                "stealth [fix seen|unseen|off]            这一间房看见你的判定定死：seen 没发现你的人看得见的距离里没挡就算看见（不管朝向），unseen 一律看不见（条满也没人发现、查看的撞上你当路被挡），off 照规则；出房间就恢复。不带参数只报 fix= alert=（看板 252）",
                "video rat|bleed|unaware|seed|lock|offer|parts|chips  录视频摆场，写法见 DevInspect.Video.cs（看板 1538）",
                "dev stealth solid=<实色> [soft=<浅色>]     战斗中把这间房的警觉条摆成几格（看板 074；两截加起来要小于条长，满了要靠涨）。摆 9 再结束回合就派人查看，摆 19 再结束回合就涨满",
                "set history <N> uid=<编号> [kinds=c,l,r,m] [b=0|1]  给一把枪写 N 条经历（原版枪械拓展的 VGE_HIST_*，N≤40，类型 c 冲突 l 联赛 r 纪录 m 租用，循环用）",
                "set powder <克> uid=<编号>             原版枪械拓展的火药（罐子、散装）剩几克（VGE_POWDER_GRAMS_INT）",
                "set gunclass <pistol|smg|shotgun|rifle|sniper|mg> uid=<编号> [one_hand=1] [fire=N] [acc=N] [ergo=N]  给一把枪挂长夜的类别标记（one_hand=1 另挂单手）（原版没有步枪、狙击枪、机枪），可顺手改火力、精准度；要在店里、进房前挂（这一趟登记过的枪不马上重读）",
                "set hostile <敌人编号或种类片段>          战斗中让这间房一个敌人变成已发现你、敌对（规则层 Mood=Hostile、朝向你；等着谈的也转敌对），改完重画",
                "modscan [mod id]                         调原版 F8 面板 mod-scan 用的同一个函数（ModSecurityDebug.Scan），默认 nightrun；原样回报 declared / detected / UNDECLARED 等行",
                "set cash <n>                             现金设成 n（原版 ModCash 加减差额）：摆要花钱的场面",
                "set day <n>                              天数改成 n（只改数字，不跑睡觉结算），目标板按这一天重抽地点；先改再 goto board",
                "moddata get|set <modId> <键> [整数]       读写存档里某个 mod 的整数数据（ModHelper.Get/SetModDataInt），摆别的 mod 的场面；写进存档；getstr|setstr 读写字符串（不带空格；值里带 = 的写 value=…）",
                "click <名字> [path=] [type=] [n=] [force=1]  按名字点我们的 UiButton 或 Unity 的 Button/Toggle/InputField（发 Unity 点击事件，灰着的点不动；名字看 layout kind=button）",
                "type <输入框名字> text=<字> [submit=1]     往 Unity 输入框填字（设 text + onEndEdit）",
                "move <uid> <去处> | move <uid> into=<容器uid>  放进 ground/backpack/packslot/pocket.left/pocket.right/gear.left…gear.util2/inventory（走玩家拖放落下的 TryAcceptAll，不证明拖放手势）",
                "mod list | open <id> | enable <id> | disable <id>   列 mod 和开关、批准；open 打开模组界面选中一行；开关原版只认玩家，控制台做不到（会说明）",
                "bag trash press   点\"销毁\"小窗口的按钮（同一个回调；放东西用 move <uid> trash，拿出来 move <uid> backpack；状态看 bag state 的 trash.window 一行）",
                "bag collapse|open|esc|close|pin|state|setting <0|1>|summaryfit on|off   夜行背包（结算窗口上 collapse 收起、open 常驻，summaryfit off 让它假装放不下）：收起 / 临时打开（走背包键同一个 KeyBinds.Dispatch）、pin 常驻（走退回同一段 BagDock.Fallback）、state 模式和各画面高度（第一行是一句话摘要）、setting 夜行时收起背包开关",
                "modcfg state|skip <0|1>|keepbag <0|1>   Mods 菜单模组设置：跳过揭晓（存 json）、常开背包（反过来写 options.txt）",
                "dragblock may|release|off             假装别的模组拦了拖放（看板 450）：may 让 MayTarget/CanTarget 返回假、Target 跳过原版；release 拖着东西时让原版松手整个不发生。用完 off",
                "shutter                                  点一下卷帘门旁的开始/结束营业按钮（原版 StoreShutterButton.OnClick，真鼠标点它走的同一个函数）；回报点前点后的 storeState、shutter_lock，这一下抛没抛异常（原文和调用栈）",
                "home                                     回店提示条最近一次弹的几行、还没弹的、记着原处的件数；目标板'未携带'上次画的几行",
                "shelf take <uid或物品id> <去处>          库存窗口开着时，把窗口里的东西搬走：去处 左手 右手 护甲 辅助 口袋1 口袋2 背包 地面（或 gear.* 等 move 的写法）；走和玩家拖放同一个收不收判断（含库存东西不许放地面），回报成没成和被拒的提示行",
                "shelf open|close|state|cat <0-4>|page <1|-1>目标板上店里的库存窗口：open 和点'库存'、close 和点'关闭库存'、cat 和点分类按钮（武器 护甲 辅助 弹药 补给）、page 和翻页同一个函数；state 写分类、页码、窗口里的东西",
                "measure                                  量现在开着的画面（目标板、路线图或战斗）：第一行一句话说结果，后面逐项明细，末行'判定 键=1/0'（巡检据此核对）；只读。bag measure 是同义写法",
                "key list | key <动作名>                   列出快捷键动作和当前的键；按一下某个动作（走真按键同一个 KeyBinds.Dispatch，不按住）",
                "hit x= y= | hit name=<控件名> | hit grid=bag | hit cell=<x:y|player> [n=5]   只读：这一点（屏幕像素、左上原点，和 layout 一样）上从上到下接住点击的前 n 个；grid=bag 问外出窗口每一格；cell= 战斗地图那一格中心最上层是不是那一格",
                "look                                     主角外观：look.json 里的选择、部件齐不齐、tokens 里的图、上次战斗画的是什么",
                "look set [mode=made|upload] [body=m|f] [outfit=] [skin=] [hair=] [haircolor=] [shirt=] [pants=] [file=图片名]   改外观（写进 look.json，只改给了的几项；给 file 就是图片模式；一项都没给会报错、不写盘）。键=值 在命令行里写 body=f 或 --body f 都行",
                "look reset | reload | open | close       回到默认外观 / 重读 Looks 部件 / 开、关外观窗口（要在目标板上）",
                "look dump [file=look_dump.png]           按现在的外观拼总览图写进 ModData（每种身体 × 空手、八张手画图、双持、倒地、七件原版物品图缩的；图片模式是站着和倒地）",
                "challenge                                挑战（手册 2.1c）：每个地点存着勾了什么、几点、提示弹过没有、挑战窗口里写了什么",
                "challenge <den|rat|scav|cartel|地点Id> <键,键:级,...>|none   直接改这个地点存着的挑战勾选（写进存档，不弹窗口）；键 " + string.Join(" ", Array.ConvertAll(Challenge.All, d => d.Key)) + "，分级的写 tough:3",
                "challenge reset                          清掉\"提示弹过\"（下次点挑战再弹一次过渡功能的提示）",
                "demo show text=<字，\\n 换行> [w=420] [h=300] | keys | poll | hide | scout   体验汇报（tools/demo.py）：左上角字幕框写字；听 Home 过、End 有问题、PageDown 下一张，poll 取走 keys=…；scout 把目标板上选着的地点记成踩过点",
                "challenge cap <地点> <点数> | captip   当作打通过、上限设成这个数 / 指着挑战窗口'上限 N 点'出说明框",
                "challenge open | toggle <键> | step <键> <+1|-1> | ok | cancel   开挑战窗口（和点目标板'挑战'同一个函数，第一次会先弹提示）/ 点一行 / 点分级的'-''+' / 点'确认'（提示窗口也是它）/ 点'取消'",
                "challenge page <N> | tip <expert|master>   挑战窗口翻到第 N 页（1 起）/ 指着难度那一行出说明框",
            });
        }



        private static string GroundCmd(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string sub = (r.P(0) ?? "").Trim().ToLowerInvariant();
            if (sub != "clear") return "ground 后面只认 clear [all=1]";
            return RunSession.DevClearGroundAll(r.Flag("all", false), out ok);
        }

        private static string BoardCmd(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string sub = (r.P(0) ?? "").Trim().ToLowerInvariant();
            if (sub != "site") return "board 后面只认 site <rat|scav|den>";
            string id = SiteId(r.P(1) ?? r.Get("site"));
            if (string.IsNullOrEmpty(id)) return "board site <rat|scav|den>";
            if (!RunSession.DevBoardSite(id)) return "选不了：" + id + "（要在目标板上、没出发；目标板上的 id 是 " + Sites.DenId + " / " + Sites.RatId + " / " + Sites.ScavId + "）";
            ok = true;
            LocationCard c = TargetBoard.Selected;
            return "目标板选着 " + (c != null ? c.Name + "（" + c.Id + "）" : id) + "（没出发，要出发用 goto site）";
        }



        private static string ChallengeCmd(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string sub = (r.P(0) ?? "").Trim().ToLowerInvariant();
            switch (sub)
            {
                case "":
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (SiteDef site in Sites.All)
                    {
                        string id = site.Id;
                        LocationCard card = TargetBoard.ById(id);
                        List<string> keys = TargetBoard.ReadChallenge(card);
                        sb.Append("site=").Append(id).Append(" 存着=").Append(keys.Count == 0 ? "（无）" : Challenge.Encode(keys))
                          .Append(" 算数=").Append(Challenge.Encode(RunSession.ChallengeKeysFor(card)))
                          .Append(" 点数=").Append(Challenge.Total(RunSession.ChallengeKeysFor(card), id, RunSession.Cfg)).Append('\n');
                    }
                    sb.Append("intro=").Append(ModHelper.GetModDataInt(NightRunMod.Id, RunSession.ChallengeIntroKey, 0) > 0 ? "弹过" : "没弹过").Append('\n');
                    sb.Append("window=").Append(!ChallengeWindow.IsOpen ? "没开" : (ChallengeWindow.IntroOpen ? "提示窗口：" : "挑战窗口：") + string.Join(" / ", ChallengeWindow.DevTexts.ToArray()));
                    return sb.ToString();
                }
                case "reset":
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.ChallengeIntroKey, 0);
                    ModHelper.SetModDataInt(NightRunMod.Id, ChallengeWindow.DifficultyIntroKey, 0);
                    return "intro=没弹过（下次点挑战再弹提示，第一次勾专家、大师再弹难度提示）";
                case "open":
                {
                    LocationCard card = TargetBoard.Selected;
                    if (card == null) { ok = false; return "目标板没开，或没选地点"; }
                    RunSession.OpenChallenge(card);
                    return ChallengeWindow.IsOpen ? (ChallengeWindow.IntroOpen ? "开了提示窗口" : "开了挑战窗口") + "：" + string.Join(" / ", ChallengeWindow.DevTexts.ToArray()) : "没开成（要在目标板上、没出发、没开库存和外观窗口）";
                }
                case "cap":
                {
                    string site = SiteId((r.P(1) ?? "").Trim().ToLowerInvariant());
                    int n;
                    if (RunSession.BossClearedKey(site) == null || !int.TryParse((r.P(2) ?? "").Trim(), out n) || n <= 0) { ok = false; return "challenge cap <地点> <点数>"; }
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.BossClearedKey(site), 1);
                    ModHelper.SetModDataInt(NightRunMod.Id, RunSession.ChallengeCapKey(site), n);
                    return "site=" + site + " 打通过，上限=" + RunSession.ChallengeCapAt(site);
                }
                case "captip":
                {
                    string t = ChallengeWindow.DevCapTip();
                    ok = t != null;
                    return ok ? t : "没出（窗口没开、是提示窗口，或没打通）";
                }
                case "toggle":
                    ok = ChallengeWindow.DevToggle((r.P(1) ?? "").Trim().ToLowerInvariant());
                    return ok ? string.Join(" / ", ChallengeWindow.DevTexts.ToArray()) : "没点成（窗口没开、是提示窗口，或这一条在这里不能选：" + r.P(1) + "）";
                case "step":
                {
                    int by;
                    if (!int.TryParse((r.P(2) ?? "").Trim(), out by) || (by != 1 && by != -1)) { ok = false; return "challenge step <键> <+1|-1>"; }
                    ok = ChallengeWindow.DevStep((r.P(1) ?? "").Trim().ToLowerInvariant(), by);
                    return ok ? string.Join(" / ", ChallengeWindow.DevTexts.ToArray()) : "没点成（窗口没开、不是分级的条件，或这一条在这里不能选）";
                }
                case "page":
                {
                    int pg;
                    if (!int.TryParse((r.P(1) ?? "").Trim(), out pg)) { ok = false; return "challenge page <N>"; }
                    int now = ChallengeWindow.DevPage(pg);
                    ok = now > 0;
                    return ok ? "page=" + now + "：" + string.Join(" / ", ChallengeWindow.DevTexts.ToArray()) : "挑战窗口没开（或开着的是提示窗口）";
                }
                case "tip":
                {
                    string t = ChallengeWindow.DevDifficultyTip((r.P(1) ?? "").Trim().ToLowerInvariant());
                    ok = t != null;
                    return ok ? t : "没出（窗口没开、是提示窗口，或不是 expert/master）";
                }
                case "ok":
                    ok = ChallengeWindow.DevConfirm();
                    return ok ? "点了确认；" + (ChallengeWindow.IsOpen ? "现在开着挑战窗口" : "窗口关了") : "窗口没开";
                case "cancel":
                    ok = ChallengeWindow.DevCancel();
                    return ok ? "点了取消" : "挑战窗口没开（提示窗口只有确认）";
                default:
                {
                    string id = SiteId(sub);
                    LocationCard card = TargetBoard.ById(id);
                    if (card == null) { ok = false; return "challenge 后面认 open/toggle/step/page/tip/cap/captip/ok/cancel/reset 或地点 den/rat/scav/cartel、地点 Id，收到 " + sub; }
                    string arg = (r.P(1) ?? "").Trim();
                    List<string> keys = arg == "" || arg.ToLowerInvariant() == "none" ? new List<string>() : Challenge.Parse(arg);
                    if (arg != "" && arg.ToLowerInvariant() != "none" && keys.Count == 0) { ok = false; return "一个认得的键都没有：" + arg; }
                    RunSession.DevSetChallenge(card, keys);
                    List<string> eff = Challenge.Effective(keys, id);
                    return "site=" + id + " 存着=" + (keys.Count == 0 ? "（无）" : Challenge.Encode(keys)) + " 这个地点能选的=" + Challenge.Encode(eff) + " 点数=" + Challenge.Total(eff, id, RunSession.Cfg);
                }
            }
        }



        private static string Look(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string sub = r.Pos.Count > 0 ? r.Pos[0].Trim().ToLowerInvariant() : "";
            switch (sub)
            {
                case "":
                {
                    LookKit k = Looks.Kit;
                    var sb = new System.Text.StringBuilder();
                    sb.Append("look=").Append(Looks.Current.ToJson()).Append('\n');
                    sb.Append("kit=").Append(k.Missing == null ? "齐了" : "不齐：" + k.Missing)
                      .Append("；款式 ").Append(string.Join("/", new NightRun.Rules.FigureBook().Looks.ConvertAll(x => x.Id).ToArray()))
                      .Append("，肤色 ").Append(k.Board.Skin.Count).Append("，发色 ").Append(k.Board.Hair.Count).Append("，衣服颜色 ").Append(k.Board.Cloth.Count)
                      .Append("，手持图 ").Append(string.Join("/", new List<string>(k.Held.Keys).ToArray())).Append('\n');
                    sb.Append("tokens=").Append(string.Join(", ", Looks.UploadFiles().ToArray())).Append('\n');
                    sb.Append("folder=").Append(Looks.TokenFolderPath()).Append('\n');
                    sb.Append("battle=").Append(BattleView.DevPlayerLook).Append('\n');
                    sb.Append("window=").Append(LookWindow.IsOpen ? string.Join(" / ", LookWindow.DevTexts.ToArray()) : "没开");
                    return sb.ToString();
                }
                case "set":
                {

                    string[] known = { "mode", "body", "hair", "outfit", "skin", "haircolor", "shirt", "pants", "file" };
                    bool any = false;
                    foreach (string kn in known) if (r.Get(kn) != null) any = true;
                    if (!any)
                    {
                        ok = false;
                        var got = new List<string>(r.Kv.Keys);
                        got.AddRange(r.Pos.GetRange(1, r.Pos.Count - 1));
                        return "look set 没给任何认得的参数，没改、没写盘。认：" + string.Join(" ", known) + "。写法 look set body=f skin=2 或 look set --body f --skin 2；收到：" + (got.Count == 0 ? "（空）" : string.Join(" ", got.ToArray()));
                    }
                    LookChoice c = Looks.Current.Clone();
                    string v;
                    if ((v = r.Get("mode")) != null) c.Mode = v == Looks.ModeUpload ? Looks.ModeUpload : Looks.ModeMade;
                    if ((v = r.Get("body")) != null) c.Body = v.Trim();
                    if ((v = r.Get("hair")) != null) c.Hair = v.Trim();
                    if ((v = r.Get("outfit")) != null) c.Outfit = v.Trim();
                    c.Skin = r.Int("skin", c.Skin);
                    c.HairColor = r.Int("haircolor", c.HairColor);
                    c.Shirt = r.Int("shirt", c.Shirt);
                    c.Pants = r.Int("pants", c.Pants);
                    if ((v = r.Get("file")) != null) { c.Upload = v.Trim(); c.Mode = Looks.ModeUpload; }
                    Looks.Save(c);
                    BattleView.DevRedrawIfOpen();
                    return "look=" + c.ToJson();
                }
                case "reset": Looks.Reset(); BattleView.DevRedrawIfOpen(); return "look=" + Looks.Current.ToJson();
                case "reload": Looks.ReloadKit(); return "kit=" + (Looks.Kit.Missing == null ? "齐了" : "不齐：" + Looks.Kit.Missing);
                case "open": RunSession.OpenLook(); return LookWindow.IsOpen ? "开了" : "没开成（要在目标板上、没开库存）";
                case "close": LookWindow.Close(true); return "关了";
                case "dump":
                {
                    string file = r.Get("file", "look_dump.png");
                    string s = Looks.DevDump(file);
                    return s + "\npath=" + ModHelper.GetModDataFolder(NightRunMod.Id) + "\\" + file.Replace('/', '\\');
                }
                default:
                    ok = false;
                    return "look 后面只认 set / reset / reload / open / close / dump，收到 " + sub;
            }
        }




        private static string Scene() { return GameCmds.GameScene(() => RunSession.Active); }


        internal static string DevStateText() { return State(); }


        private static string BatonMod(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string id = r.Get("id") ?? r.P(0);
            if (string.IsNullOrEmpty(id)) return "要物品 id：batonmod <物品id>";
            GameItem baton = null;
            foreach (GameItem it in CarriedItems()) if (it.identifier == MeleeDefs.StunBatonId) { baton = it; break; }
            if (baton == null) return "身上没有眩晕警棍";
            GameItem part = ModHelper.SpawnItem(id);
            if (part == null) return "生成不了：" + id;
            GameSlotInventory slot = null;
            if (GameBridge.IsCellItem(part)) ShockSlots.DevCellSlots.TryGetValue(baton, out slot);
            else
                for (int i = 0; KnifeSlots.DevSlot(baton, i) != null; i++)
                    if (KnifeSlots.DevSlot(baton, i).childItem == null) { slot = KnifeSlots.DevSlot(baton, i); break; }
            if (slot == null || slot.childItem != null) return "没有空着的槽";
            var may = slot.mayInventoryAddItemFunc;
            slot.mayInventoryAddItemFunc = null;
            try { slot.TryAcceptAll(part); }
            finally { slot.mayInventoryAddItemFunc = may; }
            ok = slot.childItem != null;
            return ok ? "装上了 " + id : "槽没收下 " + id;
        }

        private static string State()
        {
            var sb = new StringBuilder();
            string scene = Scene();
            sb.Append("scene=").Append(scene).Append('\n');
            sb.Append("autotest=").Append(DevAutoTest.Active ? "1" : "0").Append('\n');
            sb.Append("music=").Append(NightMusic.DevState).Append(" 出声音源=").Append(NightMusic.DevSounding).Append('\n');
            if (scene == "menu" || scene == "loading") return sb.ToString();


            GameCmds.AppendStoreState(sb, false);

            if (!RunSession.Active)
            {

                if (SummaryView.IsOpen) sb.Append("stage=summary\n");
                return sb.ToString();
            }


            sb.Append("night: ").Append(DevLayoutExport.Summary()).Append('\n');
            sb.Append("stage=").Append(RunSession.Fighting ? "battle" : SummaryView.IsOpen ? "summary" : RouteView.IsOpen ? "route" : TargetBoard.IsOpen ? "board" : "other").Append('\n');
            sb.Append(BagDock.DevState());
            if (RouteView.IsOpen) sb.Append("care=").Append(string.Join("; ", RunSession.DevCareShown.ToArray())).Append('\n');
            Battle b = RunSession.Current;
            for (int h = 0; h < 2; h++)
            {
                string hn = h == 0 ? "left" : "right";
                GameItem it = RunSession.DevHandItem(h);
                sb.Append("hand.").Append(hn).Append('=').Append(RunSession.DevHandStatus(h));
                if (it != null) sb.Append(" uid=").Append(it.uniqueId).Append(" id=").Append(it.identifier);
                HeldItem held = b != null && !b.IsOver && b.Player != null && b.Player.Hands != null ? b.Player.Hands[h] : null;
                if (held == null)
                {
                    HandOption o = RunSession.DevHandOption(h);
                    held = o != null && o.IsGun ? o.Held : null;
                }
                if (held != null && held.Weapon != null && held.Weapon.IsGun)
                    sb.Append(" loaded=").Append(held.Loaded).Append('/').Append(held.Capacity).Append(" rounds=").Append(held.Rounds).Append(" jammed=").Append(held.Jammed ? "1" : "0")
                      .Append(" caliber=").Append(held.Weapon.Caliber)
                      .Append(" mode=").Append(held.Weapon.HasModes ? FireModes.IdOf(held.Weapon.ModeNow) : "-")
                      .Append(" under=").Append(held.Weapon.CanUnder ? held.Weapon.UnderLoaded.ToString() : "-");
                sb.Append('\n');
                string line = RunSession.DevHandLine(h);
                if (!string.IsNullOrEmpty(line)) sb.Append("hand.").Append(hn).Append(".line=").Append(line.Replace("\n", " ")).Append('\n');
            }
            if (b != null && !b.IsOver && b.Player != null)
            {
                Unit p = b.Player;
                sb.Append("round=").Append(b.Round).Append(" ap=").Append(p.AP).Append('/').Append(b.Cfg.ActionPoints)
                  .Append(" hp=").Append(p.Hp).Append('/').Append(p.MaxHp).Append(" bleeding=").Append(BleedState.Now(p.States) ? "1" : "0").Append(" pos=").Append(p.Pos.X).Append(':').Append(p.Pos.Y)
                  .Append(" cleared=").Append(b.Cleared ? "1" : "0").Append(" objective=").Append(b.ObjectiveDone ? "1" : "0")

                  .Append(" aim=").Append(b.AimLayers).Append('/').Append(b.AimMaxLayers).Append(" alert=").Append(b.AlertLevel).Append('/').Append(b.Cfg.AlertBarMax).Append('\n');
                if (p.Ammo != null)
                    foreach (KeyValuePair<int, int> kv in p.Ammo)
                        sb.Append("ammo|").Append(kv.Key).Append('|').Append(GameBridge.AmmoLabel(kv.Key)).Append("|房间里记着 ").Append(kv.Value)
                          .Append(" 发|带着的原版物品 ").Append(RunSession.DevAmmoLeft(kv.Key)).Append(" 发\n");
                foreach (Unit u in b.Units)
                {
                    if (u == null || u.IsAlly) continue;
                    bool seen = b.CanSee(p.Pos, u.Pos);
                    sb.Append("unit|").Append(u.Id).Append('|').Append(u.Kind ?? "unit").Append('|').Append(u.Pest ? "pest" : u.Mood.ToString())
                      .Append('|').Append(u.Pos.X).Append(':').Append(u.Pos.Y).Append("|hp=").Append(u.Hp).Append('/').Append(u.MaxHp)
                      .Append("|down=").Append(u.Down ? "1" : "0").Append("|seen=").Append(seen ? "1" : "0")
                      .Append("|armor=").Append(Battle.ArmorDurOf(u)).Append('/').Append(Battle.ArmorMaxOf(u)).Append("|temp=").Append(Battle.TempOf(u)).Append('\n');
                }
                foreach (Container c in b.Containers)
                    sb.Append("box|").Append(c.Id).Append('|').Append(c.Pos.X).Append(':').Append(c.Pos.Y).Append("|searched=").Append(c.Searched ? "1" : "0")
                      .Append("|emptied=").Append(c.Emptied ? "1" : "0").Append("|left=").Append(RunSession.DevBoxLeft(c.Id).Count).Append('\n');
                sb.Append("battleview=").Append(BattleView.DevStateLine).Append('\n');
            }
            else if (b == null || b.IsOver)
                sb.Append("loadout=").Append(RunSession.DevLoadoutStatus().Replace("\n", "；")).Append('\n');
            return sb.ToString();
        }




        internal static List<GameItem> CarriedItems()
        {
            var seen = new HashSet<GameItem>();
            var list = new List<GameItem>();
            Action<GameItem> add = null;
            add = it =>
            {
                if (it == null || !seen.Add(it)) return;
                list.Add(it);
                foreach (GameItem c in GameBridge.Kids(it, "控制台列带着的东西")) if (c != null && c != it && seen.Add(c)) list.Add(c);
            };
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e != null)
            {
                List<GameItem> ah = null;
                try { ah = e.GetAllAfterhourOwnedItems(); } catch (Exception) { }
                if (ah != null) foreach (GameItem it in ah) add(it);
            }
            for (int i = 0; i < GearWindow.DevSlotCount; i++)
            {
                GameSlotInventory s = GearWindow.DevSlot(i);
                if (s != null) add(s.childItem);
            }
            add(TrashWindow.Item);
            foreach (GameGridInventory g in new[] { LootWindow.DevGrid, CaptureWindow.DevGrid })
                if (g != null && g.childItems != null)
                    foreach (GameItem it in new List<GameItem>(g.childItems)) add(it);
            return list;
        }

        private static List<GameItem> ShopItems()
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            return e != null ? e.GetAllOwnedItems(false, false) : new List<GameItem>();
        }

        private static string Items(ConsoleRequest r, out bool ok)
        {
            ok = true;
            string where = (r.Get("where") ?? r.P(0) ?? "carried").ToLowerInvariant();
            if (EmporiumEntry.Instance == null) { ok = false; return "不在游戏里（scene=" + Scene() + "），没有物品"; }
            var list = new List<GameItem>();
            var seen = new HashSet<GameItem>();
            if (where == "carried" || where == "all") foreach (GameItem it in CarriedItems()) if (seen.Add(it)) list.Add(it);
            if (where == "shop" || where == "all") foreach (GameItem it in ShopItems()) if (it != null && seen.Add(it)) list.Add(it);
            if (where == "shop" || where == "all") foreach (GameItem it in StoreShelf.DevItems()) if (it != null && seen.Add(it)) list.Add(it);
            if (where != "carried" && where != "shop" && where != "all") { ok = false; return "where 只认 carried / shop / all"; }
            string idPart = r.Get("id");
            int uid = r.Int("uid", 0);
            var sb = new StringBuilder();
            sb.Append("#item|uid|id|count|rounds|at|name|scale\n");
            int n = 0;
            foreach (GameItem it in list)
            {
                if (idPart != null && (it.identifier == null || it.identifier.IndexOf(idPart, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                if (uid != 0 && it.uniqueId != uid) continue;
                sb.Append(Row(it)).Append('\n');
                n++;
            }
            sb.Append("#count=").Append(n).Append(" where=").Append(where);

            if (sb.ToString().Contains("|ground|")) sb.Append("\n#at=ground：外出窗口的\"地面\"格，店里放上去的出门后在地点上还是这一格（带出门了，没进口袋、背包、装备格）");
            return sb.ToString();
        }

        internal static string Row(GameItem it)
        {
            int left, max;
            string rounds = GameBridge.RoundsLeft(it, out left, out max) ? left + "/" + max : "-";
            int ammoKey;
            if (GameBridge.AmmoKeyOf(it, out ammoKey)) rounds += "=" + GameBridge.AmmoRounds(it) + "发";
            string at;
            try { at = DevLayoutExport.ItemWhere(it); } catch (Exception) { at = "?"; }
            return "item|" + it.uniqueId + "|" + it.identifier + "|" + Math.Max(1, it.unitCount) + "|" + rounds + "|" + at + "|" + DevLayoutExport.ItemName(it).Replace("|", "/") + "|scale=" + ItemScale(it);
        }





        internal static string ItemScale(GameItem it)
        {
            GameItemElement el = it as GameItemElement;
            if (el == null || el.handler == null || el.handler.rectTransform == null) return "-";
            Vector3 s = el.handler.rectTransform.localScale;
            return Mathf.Abs(s.x - s.y) < 0.0005f ? s.x.ToString("0.####") : s.x.ToString("0.####") + "/" + s.y.ToString("0.####");
        }


        internal static GameItem FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            foreach (GameItem it in CarriedItems())
                if (it != null && it.identifier == id && InGear(it)) return it;
            foreach (GameItem it in CarriedItems()) if (it != null && it.identifier == id) return it;
            foreach (GameItem it in ShopItems()) if (it != null && it.identifier == id) return it;
            foreach (GameItem it in StoreShelf.DevItems()) if (it != null && it.identifier == id) return it;
            return null;
        }

        private static bool InGear(GameItem it)
        {
            try { string w = DevLayoutExport.ItemWhere(it); return w != null && w.StartsWith("gear."); } catch (System.Exception) { return false; }
        }

        internal static GameItem FindByUid(int uid)
        {
            if (uid == 0) return null;
            foreach (GameItem it in CarriedItems()) if (it.uniqueId == uid) return it;
            foreach (GameItem it in ShopItems()) if (it != null && it.uniqueId == uid) return it;
            foreach (GameItem it in StoreShelf.DevItems()) if (it != null && it.uniqueId == uid) return it;
            return null;
        }



        private static string Layout(ConsoleRequest r)
        {
            string text = DevLayoutExport.DevConsoleRun("console-" + _runs);
            string kinds = r.Get("kind"), grep = r.Get("grep");
            if (kinds == null && grep == null) return text;
            var want = new HashSet<string>(kinds != null ? kinds.Split(',') : new string[0]);
            var sb = new StringBuilder();
            foreach (string line in text.Split('\n'))
            {
                if (line.StartsWith("#")) { sb.Append(line).Append('\n'); continue; }
                int bar = line.IndexOf('|');
                string kind = bar > 0 ? line.Substring(0, bar) : line;
                if (want.Count > 0 && !want.Contains(kind)) continue;
                if (grep != null && line.IndexOf(grep, StringComparison.OrdinalIgnoreCase) < 0) continue;
                sb.Append(line).Append('\n');
            }
            return sb.ToString();
        }

        private static string Log(ConsoleRequest r)
        {
            int n = r.Int("n", 0);
            if (n <= 0) { int p; n = r.P(0) != null && int.TryParse(r.P(0), out p) ? p : 40; }
            return string.Join("\n", DevTail(n, r.Get("grep")).ToArray());
        }

        private static string Lists(ConsoleRequest r, out bool ok)
        {
            Battle b = RunSession.Current;
            string which = (r.P(0) ?? "").Trim().ToLowerInvariant(), all = which == "stats" ? (b != null ? b.Lines : StatLines.Now).Listing() : which == "moments" ? (b != null ? b.Moments : ModRegistry.Now.Moments).Listing() : null;
            ok = all != null;
            if (!ok) return "写 lines stats 或 lines moments";
            string grep = r.Get("grep");
            return string.Join("\n", all.Split('\n').Where(x => x != "" && (string.IsNullOrEmpty(grep) || x.Contains(grep))).ToArray());
        }

        private static List<string> DevTail(int n, string grep) { return ProbeLog.DevTail(n, grep); }



        private static string Norm(string where)
        {
            if (where == null) return null;
            string w = where.Trim().ToLowerInvariant();
            switch (w)
            {
                case "地面": case "外出地面": return "ground";
                case "背包": case "pack": return "backpack";
                case "左手": case "hand.left": case "gear.left": return "left";
                case "右手": case "hand.right": case "gear.right": return "right";
                case "辅助格1": case "辅助格 1": case "gear.util1": return "util1";
                case "辅助格2": case "辅助格 2": case "gear.util2": return "util2";
                case "护甲格1": case "护甲格 1": case "gear.armor1": return "armor1";
                case "护甲格2": case "护甲格 2": case "gear.armor2": return "armor2";
                case "口袋1": case "口袋 #1": case "口袋#1": case "左口袋": case "pocket1": return "pocket.left";
                case "口袋2": case "口袋 #2": case "口袋#2": case "右口袋": case "pocket2": return "pocket.right";
                case "柜台": case "后柜台": case "counter": return "backcounter";
                case "前柜台": return "frontcounter";
                case "库存": return "inventory";
            }
            return w;
        }

        private static string Spawn(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string id = r.Get("id") ?? r.P(0);
            if (string.IsNullOrEmpty(id)) return "要物品 id：spawn <物品id> [where=…]";
            int n = Math.Max(1, Math.Min(20, r.Int("n", 1)));
            int rounds = r.Int("rounds", -1);
            bool discard = r.Flag("discard", false);
            string where = Norm(r.Get("where") ?? r.P(1)) ?? "ground";
            var sb = new StringBuilder();
            var made = new List<GameItem>();


            string rawWhere = (r.Get("where") ?? r.P(1) ?? "").Trim().ToLowerInvariant();
            if (rawWhere == "box" || rawWhere.StartsWith("box:"))
            {
                int bi = 0;
                if (rawWhere.Length > 3 && !int.TryParse(rawWhere.Substring(4), out bi)) return "箱子编号写 box:<数字>（从 0 数），收到 " + rawWhere;
                string bwhy;
                ok = RunSession.DevBoxAdd(bi, id, n, out bwhy);
                return bwhy;
            }

            if (RunSession.Active)
            {
                int target;
                bool pocket = where == "pocket.left" || where == "pocket.right";
                switch (pocket ? "ground" : where)
                {
                    case "left": target = 0; break;
                    case "right": target = 1; break;
                    case "util1": target = 2; break;
                    case "util2": target = 3; break;
                    case "armor1": target = 4; break;
                    case "armor2": target = 5; break;
                    case "backpack": target = RunSession.DevToPack; break;
                    case "ground": target = RunSession.DevToGround; break;
                    default: return "夜行里 where 只认 left/right/util1/util2/armor1/armor2/backpack/ground/pocket.left/pocket.right，收到 " + where;
                }
                var before = new HashSet<GameItem>(CarriedItems());

                string put = RunSession.DevLoadoutPut(id, n, target, discard);
                sb.Append("put=").Append(put).Append('\n');
                foreach (GameItem it in CarriedItems()) if (!before.Contains(it) && it.identifier == id) made.Add(it);
                if (pocket)
                {
                    EmporiumEntry e = EmporiumEntry.Instance;
                    GameSlotInventory slot = where == "pocket.left" ? e.afterhourPocketSlotInvLeft : e.afterhourPocketSlotInvRight;
                    if (made.Count > 0 && slot != null && slot.childItem == null) slot.TryAcceptAll(made[0]);
                    sb.Append("pocket=").Append(made.Count > 0 && slot != null && slot.childItem == made[0] ? "放进了" : "没放进（口袋占着或没生成），留在地面").Append('\n');
                }

                string want = where == "backpack" ? "backpack.in" : where == "ground" || pocket ? where : "gear." + where;
                foreach (GameItem it in made)
                {
                    if (pocket && it != made[0]) continue;
                    string at = DevLayoutExport.ItemWhere(it);
                    if (at != want && !(want == "backpack.in" && at != null && at.StartsWith("backpack.in")))
                        return sb.Append("没放到 ").Append(where).Append("：").Append(it.identifier).Append(" 实际在 ").Append(at).Append("（东西留在那里）").ToString();
                }
            }
            else if (EmporiumEntry.Instance != null && Scene() == "shop")
            {
                for (int i = 0; i < n; i++)
                {
                    GameItem it = ModHelper.SpawnItem(id);
                    if (it == null) return "生成不了：" + id + "（SpawnItem 返回空，物品 id 不对或那个 mod 没启用）";
                    string why = PlaceInShop(it, where);
                    if (why != null) { sb.Append("没放进 ").Append(where).Append("：").Append(why).Append('\n'); continue; }
                    made.Add(it);
                }
                ProbeLog.Line("[控制台] 店里生成 " + id + " ×" + made.Count + " 放到 " + where);
            }
            else return "现在（scene=" + Scene() + "）不能生成：要在店里或夜行里";

            if (made.Count == 0) return sb.Append("没有生成出东西").ToString();
            foreach (GameItem it in made)
            {
                if (it.uniqueId == 0) it.GetUniqueID();
                if (rounds >= 0)
                {
                    int left, max;
                    if (GameBridge.RoundsLeft(it, out left, out max)) GameBridge.SetUseCountRaw(it, Math.Min(rounds, max));
                    else sb.Append("rounds 没用上：").Append(it.identifier).Append(" 不是按发计数的（没有 USE_COUNT_ITEM_TAG）\n");
                }
            }

            int dur = r.Int("dur", -1);
            if (dur >= 0)
                foreach (GameItem it in made)
                    if (it.identifier == LiningRepair.FabricId) { int fmax = DurabilityHelper.GetMaxDurability(it); DurabilityHelper.SetDurability(it, Math.Min(dur, fmax), fmax, fmax); }
                    else GameBridge.SetArmorNow(it, Math.Min(dur, GameBridge.ArmorMax(it, RunSession.Config)));

            if (dur >= 0 && RunSession.Active && !RunSession.Fighting) RunSession.RereadArmorBetweenRooms("控制台生成时指定了护甲耐久");


            string water = r.Get("water");
            if (!string.IsNullOrEmpty(water))
            {
                string bad = FillWater(made, water, sb);
                if (bad != null) return sb.Append(bad).ToString();
                if (RunSession.Active) RunSession.DevRegisterCarried(made);
            }

            string rats = r.Get("rats");
            if (!string.IsNullOrEmpty(rats))
            {
                string bad = FillRats(made, rats, sb);
                if (bad != null) return sb.Append(bad).ToString();
            }

            string fit = r.Get("fit");
            if (!string.IsNullOrEmpty(fit))
                foreach (GameItem it in made)
                    foreach (string m in fit.Split(','))
                    {
                        string fwhy;
                        bool done = GameBridge.DevFitMod(it, m.Trim(), out fwhy);
                        sb.Append("fit=").Append(m.Trim()).Append(done ? " 装上了" : " 没装上：" + fwhy).Append("，占格 ").Append(GameBridge.DevShapeText(it.modifiedShape)).Append('\n');
                    }


            string cls = (r.Get("class") ?? "").Trim().ToLowerInvariant();
            if (cls.Length > 0)
            {
                if (!Weapons.KnownClassMark(cls, RunSession.Config)) return sb.Append("class 不认识：").Append(cls).ToString();
                foreach (GameItem it in made)
                {
                    it.ModifyTag(GameBridge.GunClassTag, t => t.Enable().SetString(cls));
                    if (RunSession.Active) RunSession.RefreshGun(it);
                    sb.Append("class=").Append(cls).Append(' ').Append(it.identifier).Append('\n');
                }
            }

            string hand = (r.Get("hand") ?? "").Trim().ToLowerInvariant();
            if (hand.Length > 0)
            {
                string material = hand == "carbon" ? "CARBON_COMPOSITE" : hand == "aluminum" ? "ALUMINUM_ALLOY" : hand == "gold" ? "GOLD_PLATED" : null;
                if (material == null) return sb.Append("hand 只认 carbon / aluminum / gold，收到 ").Append(hand).ToString();
                foreach (GameItem it in made)
                {
                    it.ModifyTag("HAND_INTERFACE", t => t.Enable().SetString("NEURAL"));
                    it.ModifyTag("HAND_MATERIAL", t => t.Enable().SetString(material));
                    it.ModifyTag("HAND_CONDITION", t => t.Enable().SetString("NONE"));
                    it.ModifyTag("HAND_ADDON_ARMORED", t => t.Enable().SetString("ARMORED"));
                    it.ModifyTag("HAND_ADDON_BLADED", t => t.Enable().SetString("BLADED"));
                    it.ModifyTag(GameBridge.HandKnownTag, t => t.Enable());
                    sb.Append("hand=").Append(hand).Append(' ').Append(it.identifier).Append('\n');
                }
            }
            if (RunSession.Active) RunSession.ReopenWindow();
            sb.Append("#item|uid|id|count|rounds|at|name|scale\n");
            foreach (GameItem it in made) sb.Append(Row(it)).Append('\n');
            ok = true;
            return sb.ToString();
        }


        internal static GameItem MakeRat(float grams)
        {
            GameItem rat = PreBuiltItemHelper.CreateRat(HusbandryHelper.MALE, 5, true);
            rat.ModifyTag(HusbandryHelper.ANIMAL_WEIGHT_TAG, t => t.SetFloat(grams));
            rat.ModifyTag(HusbandryHelper.ANIMAL_HEALTH_TAG, t => t.SetFloat(100f));
            HusbandryHelper.TryChangeSprite(rat);
            GeneralHelper.SetItemOwned(rat, true);
            if (rat.uniqueId == 0) rat.GetUniqueID();
            return rat;
        }


        internal static bool IntoPack(GameItem rat, GameItem pack)
        {
            GeneralHelper.SetItemOwned(pack, true);
            RatPackItem.Belongs(rat, pack);
            GraphUtils.TryAcceptAll(pack, rat, -1);
            if (RatPackItem.PackOf(rat) == pack) return true;
            rat.Destroy();
            return false;
        }


        private static string FillRats(List<GameItem> made, string size, StringBuilder sb)
        {
            int count;
            float grams = 400f;
            switch (size.Trim().ToLowerInvariant())
            {
                case "small": case "小": count = 3; grams = 350f; break;
                case "mid": case "中": count = 6; break;
                case "big": case "大": count = 12; break;
                default: return "rats 只认 small / mid / big，收到 " + size;
            }
            foreach (GameItem pack in made)
            {
                if (!RatPackItem.Is(pack)) return "rats 只给 " + RatPackItem.Id + " 用，" + pack.identifier + " 不是鼠群";
                for (int i = 0; i < count; i++)
                    if (!IntoPack(MakeRat(grams), pack)) return "第 " + (i + 1) + " 只老鼠放不进鼠群";
                sb.Append("rats=").Append(pack.uniqueId).Append(' ').Append(count).Append(" 只，每只 ").Append(grams).Append(" 克\n");
            }
            if (RunSession.Active) AllyGear.Pull("控制台给鼠群");
            return null;
        }


        private static string FillWater(List<GameItem> made, string kind, StringBuilder sb)
        {
            Action<GameItem> fill;
            switch (kind.Trim().ToLowerInvariant())
            {
                case "pure": case "纯水": fill = WaterHelper.FillWithPureWater; break;
                case "hq": case "优质水": fill = WaterHelper.FillWithHighQualityWater; break;
                case "base": case "基础水": fill = WaterHelper.FillWithBaseWater; break;
                case "ghost": case "幽灵水": fill = WaterHelper.FillWithGhostwater; break;
                case "rust": case "铁锈水": fill = WaterHelper.FillWithRustWater; break;
                case "gutter": case "沟渠水": fill = WaterHelper.FillWithGutterflow; break;
                default: return "water 只认 pure / hq / base / ghost / rust / gutter，收到 " + kind;
            }
            foreach (GameItem it in made)
            {
                if (!it.IsTag("LIQUID_CONTAINER_TAG")) { sb.Append("water 没用上：").Append(it.identifier).Append(" 不是液体容器\n"); continue; }
                fill(it);
                sb.Append("water=").Append(it.uniqueId).Append(' ').Append(Provisions.Ml(it)).Append(" 毫升，纯度 ").Append(Provisions.Purity(it)).Append('\n');
            }
            return null;
        }


        private static string PlaceInShop(GameItem it, string where)
        {
            EmporiumEntry e = EmporiumEntry.Instance;
            switch (where)
            {
                case "ground":
                    if (!GameBridge.DevToGround(it)) { it.Destroy(); return GameBridge.DevTakeGroundFail() ?? "地面放不下"; }
                    break;
                case "backpack":
                    if (!GameBridge.DevIntoPack(it)) { it.Destroy(); return "背包槽里没有背包，或放不下"; }
                    break;
                case "pocket.left":
                case "pocket.right":
                case "packslot":
                    GameSlotInventory slot = where == "pocket.left" ? e.afterhourPocketSlotInvLeft : where == "pocket.right" ? e.afterhourPocketSlotInvRight : e.afterhourPocketSlotInvBackpack;
                    if (slot == null || slot.childItem != null) { it.Destroy(); return "这一格占着或没有"; }
                    slot.TryAcceptAll(it);
                    if (slot.childItem != it) { it.Destroy(); return "口袋不收"; }
                    break;
                case "backcounter": ModHelper.MoveItemToBackCounter(it); break;
                case "frontcounter": ModHelper.MoveItemToFrontCounter(it); break;
                case "inventory": ModHelper.MoveItemToInventory(it); break;
                default:
                    it.Destroy();
                    return "店里 where 只认 ground/backpack/packslot/pocket.left/pocket.right/backcounter/frontcounter/inventory";
            }
            if (it.parentInventory == null) { it.Destroy(); return "放不下（放完不在任何格子里）"; }
            return null;
        }



        private static int Hand(ConsoleRequest r, int fallback)
        {
            string h = (r.Get("hand") ?? "").ToLowerInvariant();
            if (h == "left" || h == "l" || h == "0" || h == "左手" || h == "左") return 0;
            if (h == "right" || h == "r" || h == "1" || h == "右手" || h == "右") return 1;
            return fallback;
        }






        private static string ModData(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string op = (r.P(0) ?? "").ToLowerInvariant();
            string mod = r.P(1);
            string key = r.P(2);
            if ((op != "get" && op != "set" && op != "getstr" && op != "setstr") || string.IsNullOrEmpty(mod) || string.IsNullOrEmpty(key))
                return "用法：moddata get|getstr <modId> <键> | moddata set <modId> <键> <整数> | moddata setstr <modId> <键> <不带空格的字符串>";
            if (!PlayerStore.HasInstance) return "没有 PlayerStore（要先读档）";

            if (op == "getstr") { ok = true; return mod + ":" + key + "=" + (ModHelper.GetModData(mod, key, "（没有这个键）") ?? "（空）"); }
            if (op == "setstr")
            {
                string sv = r.P(3) ?? r.Get("value");
                if (string.IsNullOrEmpty(sv)) return "要一个值：moddata setstr " + mod + " " + key + " <字符串>（值里带 = 的写 value=<字符串>）";
                string before = ModHelper.GetModData(mod, key, "（没有）");
                ModHelper.SetModData(mod, key, sv);
                string after = ModHelper.GetModData(mod, key, "");
                ProbeLog.Line("[控制台] mod 数据 " + mod + ":" + key + " 改成 " + after + "（原来 " + before + "）");
                ok = after == sv;
                return mod + ":" + key + " 原来=" + before + "\n现在=" + after;
            }
            int was = ModHelper.GetModDataInt(mod, key, -1);
            if (op == "get") { ok = true; return mod + ":" + key + "=" + was + (was == -1 ? "（-1 = 没有这个键）" : ""); }
            int value;
            if (!int.TryParse(r.P(3) ?? "", out value)) return "要一个整数值：moddata set " + mod + " " + key + " <n>";
            ModHelper.SetModDataInt(mod, key, value);
            int now = ModHelper.GetModDataInt(mod, key, -1);
            ProbeLog.Line("[控制台] mod 数据 " + mod + ":" + key + " " + was + " → " + now);
            ok = now == value;
            return mod + ":" + key + "=" + was + " → " + now + (ok ? "" : "（没改成 " + value + "）");
        }


        private static string SetUpper(string vs, out bool ok)
        {
            ok = false;
            string v = (vs ?? "").Trim().ToLowerInvariant();
            bool on;
            if (v == "on" || v == "1" || v == "true") on = true;
            else if (v == "off" || v == "0" || v == "false") on = false;
            else return "set upper on|off";
            if (!PlayerStore.HasInstance) return "没有 PlayerStore（还没读档）";
            NetworkUpgrade nu = ModHelper.GetNetworkUpgrade(Aftermath.UpperUpgradeId);
            if (nu == null) return "存档里还没有上层区储藏室这一条（读档后才登记）";
            if (on) NetworkUpgrade.MarkUnlockedSilently(Aftermath.UpperUpgradeId);
            else nu.state = 1;
            bool now = ModHelper.IsNetworkUpgradeUnlocked(Aftermath.UpperUpgradeId);
            ok = now == on;
            ProbeLog.Line("[控制台] 上层区储藏室 → " + (now ? "已开通" : "未开通"));
            TargetBoard.ForgetTonight();
            RunSession.DevRefreshBoard();
            return "upper=" + (now ? "on" : "off") + (ok ? "" : "（没改成）");
        }

        private static int? _insuranceStateBefore;


        private static string SetInsurance(string vs, out bool ok)
        {
            ok = false;
            string v = (vs ?? "").Trim().ToLowerInvariant();
            bool on;
            if (v == "on" || v == "1" || v == "true") on = true;
            else if (v == "off" || v == "0" || v == "false") on = false;
            else return "set insurance on|off";
            if (!PlayerStore.HasInstance) return "没有 PlayerStore（还没读档）";
            NetworkUpgrade nu = ModHelper.GetNetworkUpgrade(Aftermath.InsuranceUpgradeId);
            if (nu == null) return "存档里还没有夜行保险这一条（读档后才登记）";
            bool was = Aftermath.InsuranceUnlocked();
            int stateWas = nu.state;
            if (on)
            {

                if (stateWas != 2) _insuranceStateBefore = stateWas;
                NetworkUpgrade.MarkUnlockedSilently(Aftermath.InsuranceUpgradeId);
            }
            else
            {

                nu.state = _insuranceStateBefore ?? 1;
                _insuranceStateBefore = null;
            }
            bool now = Aftermath.InsuranceUnlocked();
            ok = now == on;
            ProbeLog.Line("[控制台] 夜行保险 " + (was ? "已开通" : "未开通") + " → " + (now ? "已开通" : "未开通") + "（state " + stateWas + " → " + nu.state + "）");

            RunSession.DevRefreshBoard();
            return "insurance=" + (was ? "on" : "off") + " → " + (now ? "on" : "off") + "（state " + stateWas + " → " + nu.state + "）" + (ok ? "" : "（没改成）");
        }






        private static string CellCmd(ConsoleRequest r, out bool ok)
        {
            ok = false;
            if (r.P(0) != "drain") return "用法：cell drain <物品id> <千焦>";
            string id = r.P(1);
            int kj;
            if (string.IsNullOrEmpty(id) || !int.TryParse(r.P(2) ?? "", out kj) || kj <= 0) return "用法：cell drain <物品id> <千焦>（千焦是正整数）";
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null) return "没有店（EmporiumEntry.Instance 是空的）";
            GameItem weapon = null;
            string where = "";

            int uidArg;
            if (int.TryParse(id, out uidArg))
            {
                GameItem byUid = FindByUid(uidArg);
                if (byUid == null) return "找不到 uid=" + uidArg + " 的物品（items 看编号）";
                weapon = byUid; where = "uid " + uidArg;
                id = byUid.identifier;
            }

            for (int h = 0; h < 2 && weapon == null; h++)
            {
                GameItem hi = RunSession.DevHandItem(h);
                if (hi != null && hi.identifier == id) { weapon = hi; where = h == 0 ? "左手" : "右手"; }
            }
            if (weapon == null)
                foreach (GameItem it in CarriedItems()) if (it != null && it.identifier == id) { weapon = it; where = "身上"; break; }
            if (weapon == null)
                foreach (GameItem it in ShopItems()) if (it != null && it.identifier == id) { weapon = it; where = "店里"; break; }
            if (weapon == null) return "手格、身上和店里都没有 " + id;
            GameItem cell = GameBridge.CellIn(weapon);
            string slotNote;
            try
            {
                GameSlotInventory bs = MachineHelper.GetBatterySlot(weapon);
                GameItem viaSlot = bs != null ? bs.childItem : null;
                slotNote = bs == null ? "GetBatterySlot 取不到槽" : viaSlot == null ? "GetBatterySlot 取到槽、槽里是空的" : viaSlot == cell ? "GetBatterySlot 取到同一块" : "GetBatterySlot 取到另一件 " + viaSlot.identifier;
            }
            catch (Exception ex) { slotNote = "GetBatterySlot 出错：" + ex.GetType().Name + ": " + ex.Message; }
            string head = where + "的 " + id + "（uniqueId " + weapon.uniqueId + "，" + (weapon.contentWindow != null ? "有内容窗口" : "没有内容窗口") + "）";
            if (cell == null) return head + "：子物品里没有能量电池（找法 FindAllChildItems）；" + slotNote;
            int before = GameBridge.Tag(cell, "power_source_item_energy"), max = GameBridge.Tag(cell, "power_source_item_max_energy");
            bool drew = PowerHelper.DrawPowerSource(cell, kj);
            int after = GameBridge.Tag(cell, "power_source_item_energy");
            ok = drew;
            string line = head + "：电池 " + cell.identifier + "（uniqueId " + cell.uniqueId + "）电量 " + before + "/" + max + " → " + after + "/" + max
                + "（DrawPowerSource 返回 " + drew + (drew ? "" : "：电不够扣时原版不扣") + "；找法 FindAllChildItems；" + slotNote + "）";
            ProbeLog.Line("[开发] cell drain " + line);
            return line;
        }


        private static string ScrapItem(string id, out bool ok)
        {
            ok = false;
            GameItem gun = null;
            foreach (GameItem it in EmporiumEntry.Instance.GetAllAfterhourOwnedItems())
                if (it != null && it.identifier == id) { gun = it; break; }
            GameItem tool = ModHelper.SpawnItem("screwdriver");
            if (gun == null || tool == null || tool.onThisTargetItemFunc == null) return "带着的东西里没有 " + id + "，或螺丝刀没生成";
            tool.onThisTargetItemFunc(tool, gun);
            tool.Destroy();
            ok = true;
            return "拆了 " + id;
        }


        private static string SetCheat(string what, string vs, out bool ok)
        {
            ok = vs == "on" || vs == "off";
            if (!ok) return "set " + what + " on|off";
            Cheats.DevForce = true;
            if (what == "god") Cheats.God = vs == "on"; else Cheats.OneShot = vs == "on";
            BattleView.DevRedraw();
            return "god=" + (Cheats.God ? "on" : "off") + " oneshot=" + (Cheats.OneShot ? "on" : "off");
        }

        private static string Set(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string what = (r.P(0) ?? r.Get("what") ?? "").ToLowerInvariant();
            int value;
            string vs = r.P(1) ?? r.Get("value");
            if (what == "scrap") return ScrapItem(vs, out ok);
            if (what == "god" || what == "oneshot") return SetCheat(what, vs, out ok);
            if (what == "hostile") return SetHostile(vs, out ok);
            if (what == "gunclass") return DevConsoleUi.GunClass(r, vs, out ok);
            if (what == "insurance") return SetInsurance(vs, out ok);
            if (what == "upper") return SetUpper(vs, out ok);
            if (what == "enemypain") return SetEnemyPain(vs, r.P(2) ?? r.Get("pain"), out ok);
            if (what == "enemyhp") return SetEnemyHp(vs, r.P(2) ?? r.Get("hp"), out ok);
            if (what == "enemystun") return SetEnemyStun(vs, out ok);
            if (what == "difficulty")
            {

                Battle db = RunSession.Current;
                if (db == null || db.IsOver) return "不在战斗里";
                RunDifficulty d;
                switch ((vs ?? "").ToLowerInvariant())
                {
                    case "normal": d = RunDifficulty.Normal; break;
                    case "expert": d = RunDifficulty.Expert; break;
                    case "master": d = RunDifficulty.Master; break;
                    default: return "set difficulty normal|expert|master";
                }
                RunDifficulty was = db.Difficulty;
                db.Difficulty = d;
                ProbeLog.Line("[控制台] 这间房的难度 " + was + " → " + d);
                ok = true;
                return "difficulty=" + was + " → " + d;
            }
            if (vs == null || !int.TryParse(vs, out value)) return "要一个整数值：set " + what + " <n>";
            Battle b = RunSession.Current;
            switch (what)
            {
                case "ap":
                    if (b == null || b.IsOver || b.Player == null) return "不在战斗里，没有行动点";
                    int before = b.Player.AP;
                    b.Player.AP = Math.Max(0, value);
                    BattleView.DevRedraw();
                    ProbeLog.Line("[控制台] 行动点 " + before + " → " + b.Player.AP);
                    ok = true;
                    return "ap=" + before + " → " + b.Player.AP;
                case "insured":
                {
                    if (value != 0 && value != 1) return "set insured 1|0";
                    string insWhy;
                    ok = RunSession.DevInsured(value == 1, out insWhy);
                    return insWhy;
                }
                case "rounds":
                {
                    int uid = r.Int("uid", 0);
                    GameItem it = FindByUid(uid);
                    if (it == null) return "找不到 uid=" + uid + " 的物品（items 看编号）";
                    int left, max;
                    if (GameBridge.RoundsLeft(it, out left, out max))
                    {
                        GameBridge.SetUseCountRaw(it, Math.Max(0, Math.Min(value, max)));
                        GameBridge.RoundsLeft(it, out int now, out max);
                        ProbeLog.Line("[控制台] " + it.identifier + "（uniqueId " + uid + "）剩 " + left + "/" + max + " → " + now + "/" + max + " 发");
                        ok = true;
                        return "rounds=" + left + "/" + max + " → " + now + "/" + max + "\n" + Row(it);
                    }
                    for (int h = 0; h < 2; h++)
                        if (RunSession.DevHandItem(h) == it) return SetLoaded(h, value, out ok);
                    return it.identifier + " 不是按发计数的子弹，也不是手上的枪";
                }
                case "loaded":
                    return SetLoaded(Hand(r, 1), value, out ok);
                case "jam":
                {

                    Battle jb = RunSession.Current;
                    HeldItem jh = jb != null && jb.Player != null ? jb.Player.Hands[Hand(r, 1)] : null;
                    if (jh == null || jh.Weapon == null || !jh.Weapon.IsGun) return "不在战斗里，或那只手上不是枪";
                    jh.Weapon.JamPermille = Math.Max(0, Math.Min(1000, value));
                    jh.Jammed = false;
                    BattleView.DevRedraw();
                    ok = true;
                    return "jam=" + jh.Weapon.JamPermille;
                }
                case "care":
                {

                    string shown;
                    ok = RunSession.DevSetCare(value, out shown);
                    return shown;
                }
                case "flusheach":

                    ProbeLog.FlushEach = value != 0;
                    ok = true;
                    return "flusheach=" + (ProbeLog.FlushEach ? 1 : 0);
                case "day":
                {

                    if (StoreStation.Instance == null || value < 1) return "set day <n>（n≥1，要在游戏里）";
                    int dayWas = StoreStation.Instance.dayCounter;
                    StoreStation.Instance.dayCounter = value;
                    TargetBoard.ForgetTonight();
                    ProbeLog.Line("[控制台] 天数 " + dayWas + " → " + value);
                    ok = true;
                    return "day=" + dayWas + " → " + value;
                }
                case "history":
                    return DevConsoleUi.History(r, value, out ok);
                case "powder":
                case "gunpowder":
                    return DevConsoleUi.Powder(r, value, out ok);
                case "hp":
                {

                    if (b == null || b.IsOver || b.Player == null) return "不在战斗里，没有生命可改";
                    int hpWas = b.Player.Hp;
                    if (!b.DevSetPlayerHp(value))
                        return b.Dummies ? "墙角靶场里你不会倒下，hp 只能设 1 到 " + b.Player.MaxHp + "；要测倒地进别的房间（goto room <slug>）" : "改不了（你已经倒下了？）";
                    BattleView.DevRedraw();
                    ProbeLog.Line("[控制台] 生命 " + hpWas + " → " + b.Player.Hp + (b.Player.Down ? "（倒下，战斗结束 " + b.Outcome + "）" : ""));
                    if (b.Player.Down) BattleView.DevReportEnd();
                    ok = true;
                    return "hp=" + hpWas + " → " + b.Player.Hp + "/" + b.Player.MaxHp + (b.Player.Down ? "\ndown=1 outcome=" + b.Outcome + "（已报结算，下一步看 state 应在结算窗口）" : (value <= 0 ? "\n没倒下（有嗅盐就自动用掉、以 1 血站起来）" : ""));
                }
                case "cash":
                {

                    if (!PlayerStore.HasInstance) return "没有 PlayerStore（不在店里或夜行里）";
                    PlayerStore ps = PlayerStore.Instance;
                    int was = ps.GetCash();
                    ps.ModCash(value - was, false);
                    int now = ps.GetCash();
                    ProbeLog.Line("[控制台] 现金 " + was + " → " + now);
                    ok = now == value;
                    return "cash=" + was + " → " + now + (ok ? "" : "（没改成 " + value + "）");
                }
                case "bleed":
                {

                    if (b == null || b.IsOver || b.Player == null) return "不在战斗里，没有流血状态可改";
                    bool want = value != 0;
                    bool wasBleed = BleedState.Now(b.Player.States);
                    if (wasBleed != want && !b.DevSetPlayerBleed(want)) return "改不了（你已经倒下了？）";
                    BattleView.DevRedraw();
                    ProbeLog.Line("[控制台] 流血 " + wasBleed + " → " + BleedState.Now(b.Player.States));
                    ok = BleedState.Now(b.Player.States) == want;
                    return "bleed=" + (wasBleed ? 1 : 0) + " → " + (BleedState.Now(b.Player.States) ? 1 : 0) + (wasBleed == want ? "（本来就是）" : "");
                }
                case "stomach":
                {

                    string res = RunSession.DevSetStomach(value != 0);
                    ok = RunSession.Active;
                    return res;
                }
                case "visits":
                {

                    if (!PlayerStore.HasInstance) return "没有 PlayerStore（不在店里或夜行里）";
                    PlayerStore ps = PlayerStore.Instance;
                    int was = ps.visitLeftTonight;
                    ps.visitLeftTonight = value;
                    ProbeLog.Line("[控制台] 今晚可外出 " + was + " → " + ps.visitLeftTonight);
                    ok = ps.visitLeftTonight == value;
                    return "visits=" + was + " → " + ps.visitLeftTonight + (ok ? "" : "（没改成 " + value + "）");
                }
                default:
                    return "set 只认 ap / hp / bleed / rounds / loaded / powder / cash / stomach / visits";
            }
        }


        private static string SetLoaded(int hand, int n, out bool ok)
        {
            ok = false;
            HandOption o = RunSession.DevHandOption(hand);
            Battle b = RunSession.Current;
            HeldItem bh = b != null && !b.IsOver && b.Player != null ? b.Player.Hands[hand] : null;
            if ((o == null || !o.IsGun) && (bh == null || bh.Weapon == null || !bh.Weapon.IsGun)) return (hand == 0 ? "左手" : "右手") + "没拿枪";
            var sb = new StringBuilder();
            if (o != null && o.IsGun)
            {
                int was = o.Held.Loaded;
                o.Held.Loaded = Math.Max(0, Math.Min(n, o.Held.Capacity));
                sb.Append("between_rooms=").Append(was).Append(" → ").Append(o.Held.Loaded).Append('/').Append(o.Held.Capacity).Append('\n');
            }
            if (bh != null && bh.Weapon != null && bh.Weapon.IsGun)
            {
                int was = bh.Loaded;
                bh.Loaded = Math.Max(0, Math.Min(n, bh.Capacity));
                sb.Append("battle=").Append(was).Append(" → ").Append(bh.Loaded).Append('/').Append(bh.Capacity).Append('\n');
                BattleView.DevRedraw();
            }
            ProbeLog.Line("[控制台] " + (hand == 0 ? "左手" : "右手") + "弹匣改发数：" + sb.ToString().Replace("\n", "；"));
            ok = true;
            return sb.ToString();
        }



        private static LayoutEntry FindRoom(string slug)
        {
            foreach (LayoutEntry e in LayoutCatalog.All()) if (e.Slug == slug) return e;
            foreach (LayoutEntry e in LayoutCatalog.Corridors()) if (e.Slug == slug) return e;
            if (slug == DevInspect.DisarmRoomEntry.Slug) return DevInspect.DisarmRoomEntry;
            if (slug == DevInspect.GrpRoom.Slug) return DevInspect.GrpRoom;
            foreach (LayoutEntry e in LayoutCatalog.Dev()) if (e.Slug == slug) return e;
            foreach (TargetRange.Entry t in TargetRange.All)
                if (t.Slug == slug)
                    return new LayoutEntry { Site = LayoutCatalog.DenSite, Name = "墙角靶场 · " + t.Name, Slug = t.Slug, Kind = RoomKind.Clear, Danger = 1, Layout = t.Layout };
            return null;
        }

        private static string SiteId(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "den": case "贼窝": return Sites.DenId;
                case "rat": case "rats": case "鼠患": return Sites.RatId;
                case "scav": case "营地": return Sites.ScavId;
                case "cartel": case "卡特尔": return Sites.CartelId;
            }
            return s;
        }

        private static string Goto(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string where = (r.P(0) ?? r.Get("to") ?? "").ToLowerInvariant();
            string arg = r.P(1);
            string scene = Scene();
            switch (where)
            {
                case "load":

                    return GameCmds.GotoLoad(r, scene, "游戏里回主菜单这次没做", Trace, out ok);
                case "reload":
                    return GameCmds.GotoReload(scene, Trace, out ok);
                case "menu":
                    return GameCmds.GotoMenu(scene, () =>
                    {
                        ProbeLog.Line("[控制台] 回主菜单（EscapeUIManager.OnMainMenu），Active=" + RunSession.Active);
                        ProbeLog.Flush();
                    }, "（暂停菜单'主菜单'按钮同一个 OnMainMenu）", out ok);
                case "night":
                    if (RunSession.Active) { ok = true; return "已经在夜行地点"; }
                    if (scene != "shop") return "要在店里才能出门（现在 scene=" + scene + "）";
                    DevPanel.ForceTravel();
                    ok = true;
                    return "已发起出门（MapUIManager.Travel，和开发面板'强行前往夜行'同一个函数）。到了 state 的 scene=night、stage=board";
                case "route":
                    if (!RunSession.Active) return "还没到夜行地点（先 goto night）";

                    if (!RunSession.DevStage("route", 0)) return "摆不出路线图（见 log）";
                    ok = true;
                    return "到了路线图";
                case "board":
                    if (!RunSession.Active)
                    {

                        if (scene != "shop") return "要在店里或夜行地点才能到目标板（现在 scene=" + scene + "）";
                        DevPanel.ForceTravel();
                        ok = true;
                        return "已发起出门（和 goto night 同一步）。到了 state 的 scene=night、stage=board";
                    }
                    if (RunSession.Fighting) return "正在战斗，回不了目标板";

                    if (!RunSession.DevStage("board", 0)) return "摆不出目标板（见 log）";
                    ok = true;
                    return "到了目标板";
                case "site":
                {
                    string id = SiteId(arg ?? r.Get("site"));
                    if (!RunSession.Active) return "还没到夜行地点（先 goto night）";
                    if (!RunSession.DevGo(id)) return "出发不了：" + id + "（要在目标板上、地点今晚开着；目标板上的 id 是 " + Sites.DenId + " / " + Sites.RatId + " / " + Sites.ScavId + "）";
                    ok = true;
                    return "已在目标板选 " + id + " 出发（和点'出发'同一个 StartRun），现在在路线图";
                }
                case "node":
                {
                    int id;
                    bool any = r.Flag("any", false);
                    if (arg == "boss")
                    {
                        RouteNode bn = RunSession.DevRoute != null ? RunSession.DevRoute.Nodes.Find(x => x.Boss) : null;
                        if (bn == null) return "路线上没有难关房（先 goto site）";
                        arg = bn.Id.ToString();
                        any = true;
                    }
                    if (arg == null || !int.TryParse(arg, out id)) return "要路线图上的编号：goto node <id|boss>";
                    bool done = any ? RunSession.DevEnterAny(id) : RunSession.DevEnterNode(id);
                    if (!done) return "进不了第 " + id + " 间（不在路线图上、走不到、或正在战斗；走不到的加 any=1）";
                    ok = true;
                    return "进了第 " + id + " 间";
                }
                case "rooms":
                {
                    var sb = new StringBuilder();
                    List<LayoutEntry> rooms = LayoutCatalog.All();
                    rooms.AddRange(LayoutCatalog.Corridors());
                    foreach (LayoutEntry e in rooms) sb.Append("room|").Append(e.Slug).Append('|').Append(e.Site).Append('|').Append(e.Name).Append('\n');
                    foreach (LayoutEntry e in LayoutCatalog.Dev()) sb.Append("room|").Append(e.Slug).Append('|').Append(e.Site).Append('|').Append(e.Name).Append('\n');
                    foreach (TargetRange.Entry t in TargetRange.All) sb.Append("room|").Append(t.Slug).Append('|').Append(LayoutCatalog.DenSite).Append("|墙角靶场 · ").Append(t.Name).Append('\n');
                    ok = true;
                    return sb.ToString();
                }
                case "room":
                {
                    LayoutEntry e = FindRoom(arg ?? r.Get("slug"));
                    if (e == null) return "没有这间房：" + (arg ?? "") + "（goto rooms 列出全部）";
                    bool arm = r.Flag("arm", true);
                    ulong? seed = null;
                    string seedText = r.Get("seed");
                    if (seedText != null)
                    {
                        ulong sv;
                        if (!ulong.TryParse(seedText, out sv)) return "seed 要写不小于 0 的整数：" + seedText;
                        seed = sv;
                    }
                    if (RunSession.Active)
                    {
                        BattleView.DevReset();
                        if (!RunSession.DevJump(e, arm, seed, null, null)) return "进不了（见 log）";
                        ok = true;
                        return "进了 " + e.Name + (arm ? "（手上拿枪和近战武器）" : "") + (seed.HasValue ? "，种子 " + seed.Value : "");
                    }
                    if (scene != "shop") return "要在店里或夜行地点（现在 scene=" + scene + "）";
                    RunSession.DevAfterArrive = () => RunSession.DevJump(e, arm, seed, null, null);
                    DevPanel.ForceTravel();
                    ok = true;
                    return "已发起出门，到了约 1 秒后直接进 " + e.Name + (seed.HasValue ? "，种子 " + seed.Value : "") + "（和开发工具窗口的房间按钮同一个 DevJump）";
                }
                case "regress":
                    if (RunSession.Active) { DevRegress.Start(); ok = true; return "已进回归房"; }
                    if (scene != "shop") return "要在店里或夜行地点（现在 scene=" + scene + "）";
                    RunSession.DevAfterArrive = DevRegress.Start;
                    DevPanel.ForceTravel();
                    ok = true;
                    return "已发起出门，到了进回归房";
                case "shop":
                    return GameCmds.GotoShop(scene, out ok);
                case "wild":
                    if (scene != "shop") return "要在店里（现在 scene=" + scene + "）";
                    return DevInspect.CalmOpen(SiteId(r.P(1) ?? "rat"), out ok);
                default:
                    return "goto 只认 load / reload / menu / night / route / board / site / node / room / rooms / regress / shop";
            }
        }



        private static string Act(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string what = (r.P(0) ?? r.Get("what") ?? "").ToLowerInvariant();
            int hand = Hand(r, 1);
            Battle b = RunSession.Current;
            bool fighting = b != null && !b.IsOver;
            if (what == "reload" && !fighting && RunSession.Active)
            {

                RunSession.DevHandReloadBtn(hand);
                ok = true;
                return "路线图上换弹（" + (hand == 0 ? "左手" : "右手") + "）\n" + "hand=" + RunSession.DevHandLine(hand);
            }
            if (what == "intro" && fighting)
            {

                BattleView.DevIntro(r.Int("skip", 0) == 1);
                ok = true;
                return "开场 " + BattleView.DevIntroLine();
            }
            if (what == "allcards" && fighting)
            {

                BattleView.DevAllCards();
                ok = true;
                return "意图卡 n=" + BattleView.DevAllCardsCount + ",overlaps=" + BattleView.DevAllCardsOverlaps + ",on=" + (BattleView.AllCardsOn ? 1 : 0);
            }
            if (what == "mode" && fighting)
            {

                BattleView.DevSwitchMode(hand);
                ok = true;
                HeldItem mh = b.Player.Hands[hand];
                return "模式按钮（" + (hand == 0 ? "左手" : "右手") + "）：" + (mh != null && mh.Weapon != null && mh.Weapon.HasModes ? FireModes.IdOf(mh.Weapon.ModeNow) : "没有模式按钮") + "；按钮上的字 " + BattleView.DevHandMode(hand);
            }
            if (!fighting) return "不在战斗里";
            int target = r.Int("target", -1);
            int x = r.Int("x", int.MinValue), y = r.Int("y", int.MinValue);
            BattleAction a;
            bool volleyClick = false, bandClick = false;
            switch (what)
            {
                case "shoot": if (target < 0) return "要 target=<人编号>（state 里 unit 行第二列）"; a = BattleAction.Shoot(hand, target); break;
                case "shootat": if (x == int.MinValue || y == int.MinValue) return "要 x= y="; a = BattleAction.ShootAt(hand, new Pos(x, y)); break;
                case "melee": if (target < 0) return "要 target="; a = BattleAction.Melee(hand, target); break;
                case "knock": if (target < 0) return "要 target="; a = BattleAction.KnockMelee(hand, target); break;
                case "power": if (target < 0) return "要 target="; a = BattleAction.PowerShock(hand, target); break;
                case "reload":
                {
                    string rk = r.Get("rounds");
                    AmmoKind kind;
                    a = rk != null && Enum.TryParse(rk, true, out kind) ? BattleAction.Reload(hand, kind) : BattleAction.Reload(hand);
                    break;
                }
                case "underload":
                {
                    string uk = r.Get("rounds");
                    AmmoKind kind;
                    a = uk != null && Enum.TryParse(uk, true, out kind) ? BattleAction.UnderReload(hand, kind) : BattleAction.UnderReload(hand);
                    break;
                }
                case "clearjam": a = BattleAction.ClearJam(hand); break;
                case "aim": a = BattleAction.Aim(hand); break;
                case "endturn": a = BattleAction.EndTurn(); break;
                case "move": if (x == int.MinValue || y == int.MinValue) return "要 x= y="; a = BattleAction.Move(new Pos(x, y)); break;
                case "opendoor": a = BattleAction.OpenDoor(target); break;
                case "search": a = BattleAction.Search(target); break;
                case "leave": a = BattleAction.Leave(); break;
                case "fixarmor": a = BattleAction.FixArmor(); break;
                case "zap": if (target < 0) return "要 target=<人编号>（state 里 unit 行第二列）"; a = BattleAction.Zap(hand, target); break;
                case "volley":

                    if (target < 0) return "要 target=<人编号>（state 里 unit 行第二列）";
                    a = BattleAction.Volley(hand, target, target); volleyClick = true; break;
                case "band":
                {

                    int x1 = r.Int("x1", int.MinValue), y1 = r.Int("y1", int.MinValue), x2 = r.Int("x2", int.MinValue), y2 = r.Int("y2", int.MinValue);
                    if (x1 == int.MinValue || y1 == int.MinValue || x2 == int.MinValue || y2 == int.MinValue) return "要 x1= y1= x2= y2=（线的两头）";
                    HeldItem bh = b.Player.Hands[hand];
                    if (bh == null || bh.Weapon == null || !bh.Weapon.IsGun) return "这只手没拿枪";
                    bh.Weapon.Mode = FireMode.Band;
                    a = BattleAction.Band(hand, new Pos(x1, y1), new Pos(x2, y2));
                    bandClick = true;
                    break;
                }
                default: return "act 只认 shoot / shootat / melee / knock / zap / volley / band / reload / clearjam / aim / endturn / move / opendoor / search / leave / fixarmor";
            }
            int apBefore = b.Player.AP;
            string failWhy = BattleView.DevFailWhy(a);
            bool done;
            if (volleyClick)
            {
                Unit vt = b.Units.Find(v => v.Id == target);
                done = false;
                if (vt != null)
                {
                    BattleView.DevReset();
                    BattleView.DevSelectHand(hand);
                    if (!BattleView.DevPickSkill("volley")) failWhy = "底栏没有齐射按钮：" + BattleView.DevSkillMenuRows;
                    else
                    {
                        BattleView.DevClick(vt.Pos.X, vt.Pos.Y, false);
                        BattleView.DevClick(vt.Pos.X, vt.Pos.Y, false);
                        BattleView.DevClick(vt.Pos.X, vt.Pos.Y, false);
                        done = b.Player.AP < apBefore || BattleView.Playing;
                    }
                }
                else failWhy = "没有编号 " + target + " 的人";
            }
            else if (bandClick)
            {
                BattleView.DevReset();
                BattleView.DevSelectHand(hand);
                BattleView.DevFanButton();
                BattleView.DevBandPoint(a.Cell, true);
                BattleView.DevBandPoint(a.Cell2, true);
                done = b.Player.AP < apBefore || BattleView.Playing;
            }
            else done = BattleView.DevDo(a);


            bool play = r.Get("play") == "1";
            if (!play) BattleView.DevSettle();
            var sb = new StringBuilder();
            sb.Append("done=").Append(done ? "1" : "0").Append(" ap=").Append(apBefore).Append(" → ").Append(b.Player != null ? b.Player.AP : -1);
            if (play) sb.Append(" playing=").Append(BattleView.Playing ? "1" : "0");
            sb.Append('\n');
            if (target >= 0 && (what == "shoot" || what == "melee" || what == "zap" || what == "volley"))
            {
                Unit tu = b.Units.Find(v => v.Id == target);
                if (tu != null) sb.Append("target|").Append(tu.Id).Append("|hp=").Append(tu.Hp).Append('/').Append(tu.MaxHp).Append("|armor=").Append(Battle.ArmorDurOf(tu)).Append('/').Append(Battle.ArmorMaxOf(tu)).Append("|down=").Append(tu.Down ? "1" : "0").Append('\n');
            }
            HeldItem held = b.Player != null && b.Player.Hands != null ? b.Player.Hands[hand] : null;
            if (held != null && held.Weapon != null && held.Weapon.IsGun)
                sb.Append("hand.").Append(hand == 0 ? "left" : "right").Append(" loaded=").Append(held.Loaded).Append('/').Append(held.Capacity).Append(" rounds=").Append(held.Rounds).Append('\n');
            if (b.Player != null && b.Player.Ammo != null)
                foreach (KeyValuePair<int, int> kv in b.Player.Ammo)
                    sb.Append("ammo|").Append(kv.Key).Append('|').Append(GameBridge.AmmoLabel(kv.Key)).Append('|').Append(kv.Value).Append('\n');
            sb.Append("battleview=").Append(BattleView.DevStateLine);
            ok = done;
            if (!done)
            {

                string reason = string.IsNullOrEmpty(failWhy) ? "规则没拒绝（可能动画没播完）" : failWhy;
                ProbeLog.Line("[控制台] act " + what + " 没做成：" + reason);
                sb.Insert(0, "动作没做成：" + reason + "\n");
            }
            return sb.ToString();
        }







        private static string DevDownNow(out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver || b.Player == null) return "不在战斗里（倒下要在房间里；这间房已经结束就没得倒）";
            if (b.Dummies) return "墙角靶场里你不会倒下；要测倒下进别的房间（goto room <slug>）";
            b.Player.States.Put(new SaltsState(true));
            b.Player.States.Drop<BleedState>();
            if (!b.DevSetPlayerHp(0)) return "改不了（你已经倒下了？）";
            BattleView.DevRedraw();
            ProbeLog.Line("[控制台] dev down：嗅盐算用过、生命设 0，战斗结束 " + b.Outcome);
            if (b.Player.Down) BattleView.DevReportEnd();
            ok = b.Player.Down;
            return "down=" + (b.Player.Down ? 1 : 0) + " outcome=" + b.Outcome + "（已报结算，下一步看 state 应在结算窗口）";
        }





        private static string DevSave(out bool ok)
        {
            ok = false;
            if (!PlayerStore.HasInstance) return "没有店（不在店里），没有可存的进度";
            return GameCmds.SaveGame(() => RunSession.Active ? "；注意：现在在夜行里，存的是出门中的内存状态" : "",
                s => ProbeLog.Line("[控制台] dev save " + s), out ok);
        }

        private static string Dev(ConsoleRequest r, out bool ok)
        {
            ok = true;
            switch ((r.P(0) ?? "").ToLowerInvariant())
            {
                case "grpbar":
                    if (r.Get("open") != null) { ok = BattleView.DevGroupPress(r.Int("open", 0)); return ok ? "点了第几个组按钮" : "没有这个组按钮"; }
                    return DevInspect.DevGroupBar(r.Int("n", 5), out ok);
                case "arm": return DevInspect.DevArm(r.Int("other", 0) != 0, out ok);
                case "keepsite": RunSession.DevKeepSite = r.P(1) != "0"; return "直进房间的路线 " + (RunSession.DevKeepSite ? "设上" : "不设") + " 地点（莽夫认地点，看板 895）";
                case "downall": return DevCmds.DownAll(false);
                case "objective": return DevCmds.DownAll(true);
                case "returner": return DevCmds.ReturnNext(r.Flag("add", false));
                case "routedone": return RunSession.DevRouteAllDone(out ok);
                case "detail": return BattleView.DevSetDetail(r.P(1) != "0");
                case "hold":
                {

                    string why;
                    if (!RunSession.DevHoldGunId(r.P(1), r.P(1), out why)) return "右手拿不上 " + r.P(1) + "：" + why;
                    return "右手拿上 " + r.P(1);
                }
                case "disarm":
                {

                    return RunSession.DevLightDisarmCmd(r.P(1), out ok);
                }
                case "panel": LayoutTicker.HidePanelForVideo = r.P(1) == "0"; return LayoutTicker.HidePanelForVideo ? "开发版'夜行'小窗藏起（同 F8）" : "开发版'夜行'小窗照常";
                case "down": return DevDownNow(out ok);
                case "roomrec": return RunSession.DevRoomRec(out ok);
                case "frames":
                {

                    if (r.P(1) == "clear") { Hitch.DevClear(); DevFrameParts.Clear(); return "帧长清零"; }
                    if (r.P(1) == "vsync") { QualitySettings.vSyncCount = r.Int("on", 1); if (QualitySettings.vSyncCount == 0) Application.targetFrameRate = -1; return "垂直同步 " + QualitySettings.vSyncCount; }
                    return "frames=" + Hitch.DevFrames + " max=" + Hitch.DevMaxFrame.ToString("0.0") + " over33=" + Hitch.DevOver33
                         + " vsync=" + QualitySettings.vSyncCount + " fps_cap=" + Application.targetFrameRate + "\n" + Hitch.DevText() + "\n" + DevFrameParts.Text();
                }
                case "bleedat": return DevCmds.BleedAt(r.Int("x", int.MinValue), r.Int("y", int.MinValue), out ok);
                case "cell": return DevCmds.CellClick(r.Int("x", int.MinValue), r.Int("y", int.MinValue), r.Int("right", 0) != 0, out ok);
                case "skill": ok = BattleView.DevPickSkill(r.P(1)); return ok ? "点了 " + r.P(1) : "没有这个按钮：" + BattleView.DevSkillMenuRows;
                case "pick": return DevCmds.MenuPick(r.Get("label") ?? r.P(1), out ok);
                case "mentor":

                    Mentor.DevVisit();
                    return PlayerStore.HasInstance
                        ? "导师排进顾客队伍：排队 " + PlayerStore.Instance.GetClientInQueueCount() + " 人，能打烊 " + PlayerStore.Instance.CanEndDay()
                        : "没有店（不在店里），导师下一个早上来";
                case "gunmod": return DevGunMod(r, out ok);
                case "fitmod":
                {
                    GameItem hand = GearWindow.ItemIn(1);
                    string why;
                    if (hand == null) return "右手格子里没有东西";
                    ok = GameBridge.DevFitMod(hand, r.P(1), out why);
                    return ok ? "给 " + hand.identifier + " 装上了 " + r.P(1) : "装不上 " + r.P(1) + "：" + why;
                }
                case "hover": return DevHoverUnit(r, out ok);
                case "alert": return DevAlert(r, out ok);
                case "stealth": return DevCmds.SetAlert(r.Int("solid", -1), r.Int("soft", 0), out ok);
                case "use": return DevUse(r, out ok);
                case "place": return DevPlace(r, out ok);
                case "save": return DevSave(out ok);
                case "heal":
                {
                    if (!PlayerStore.HasInstance || PlayerStore.Instance.healthData == null) { ok = false; return "没有店（不在店里），没有伤势可清"; }
                    int wounds = PlayerStore.Instance.healthData.woundState;
                    Aftermath.DevClearWounds();
                    return "伤势 " + wounds + " → " + PlayerStore.Instance.healthData.woundState + "（dev save 后才进存档）";
                }
                case "tip":
                case "inspect":
                {
                    bool tip = r.P(0).ToLowerInvariant() == "tip";
                    if (r.Flag("off", false))
                    {
                        if (tip) return DevInspect.DevTip(null, out ok);
                        if (InspectionUIManager.Instance != null) InspectionUIManager.Instance.CloseUI();
                        return "检查界面关了";
                    }
                    GameItem one = FindByUid(r.Int("uid", 0)) ?? FindById(r.Get("id"));
                    if (one == null) { ok = false; return "要 uid=物品编号（items 里看）或 id=物品id（找第一件），或 off=1 收起"; }
                    if (tip) return DevInspect.DevTip(one, out ok);

                    if (InspectionUIManager.Instance == null) { ok = false; return "现在没有检查界面（要在店里）"; }
                    InspectionUIManager.Instance.OnInspectItem(one);
                    return "已对 " + one.name + " 用放大镜检查（off=1 关掉）";
                }
                default: ok = false; return "dev 只认 tip uid= / inspect uid= / save / heal / downall / objective / down / returner / place <人编号或种类> <x> <y> / bleedat x= y=（x、y 不给是入口那一格）/ cell x= y= [right=1] / pick label= / mentor / gunmod [hand=] / hover id= [icon=] / alert <地点> <档数> / stealth solid= [soft=] / use <物品id片段>|uid=";
            }
        }


        private static string CardCmd(ConsoleRequest r, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver || b.Player == null) return "不在战斗里";
            string who = r.P(0) ?? r.Get("unit");
            string card = r.P(1) ?? r.Get("card");
            if (string.IsNullOrEmpty(who) || string.IsNullOrEmpty(card)) return "用法：card <人编号|种类片段|boss> <卡名> [打谁]（编号、种类看 state 的 unit 行）";
            Unit u = null;
            string w = who.Trim().ToLowerInvariant();
            if (w == "boss" || w == "头目") u = b.Units.Find(v => !v.IsAlly && !v.Down && v.LedgerBoss);
            if (u == null) u = FindEnemy(b, who);
            if (u == null) return "找不到敌人 " + who + "（state 看 unit 行的编号和种类；boss 只认账房头目）";
            string whom = r.P(2) ?? r.Get("at");
            Unit at = null;
            if (!string.IsNullOrEmpty(whom))
            {
                at = whom == "hero" || whom == "主角" ? b.Player : FindUnit(b, whom, true);
                if (at == null || at.Down) return "我方没有站着的 " + whom + "（写 hero、人编号或种类片段，看 state 的 unit 行）";
            }
            return DevCmds.Card(b, u, card, out ok, at);
        }


        private static string StealthCmd(ConsoleRequest r, out bool ok)
        {
            string sub = (r.P(0) ?? "").Trim().ToLowerInvariant();
            if (sub == "") return DevCmds.StealthFix(null, out ok);
            if (sub != "fix") { ok = false; return "stealth 后面只认 fix seen|unseen|off（不带参数是看现在的）；警觉条摆格数用 dev stealth solid="; }
            string mode = r.P(1) ?? r.Get("mode");
            if (string.IsNullOrEmpty(mode)) return DevCmds.StealthFix(null, out ok);
            return DevCmds.StealthFix(mode, out ok);
        }

        internal static Unit FindEnemy(Battle b, string who) { return FindUnit(b, who, false); }


        private static Unit FindUnit(Battle b, string who, bool ally)
        {
            int uid;
            if (int.TryParse(who, out uid)) return b.Units.Find(v => v.Id == uid && v.IsAlly == ally);
            foreach (Unit v in b.Units)
                if (v.IsAlly == ally && !v.Down && v.Kind != null && v.Kind.IndexOf(who, StringComparison.OrdinalIgnoreCase) >= 0) return v;
            return null;
        }

        private static string SetEnemyPain(string who, string ns, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver || b.Player == null) return "不在战斗里";
            int n;
            if (string.IsNullOrEmpty(who) || ns == null || !int.TryParse(ns, out n)) return "用法：set enemypain <敌人编号或种类片段> <n>";
            Unit u = FindEnemy(b, who);
            if (u == null || u.Down) return "找不到站着的敌人 " + who;
            u.Pain = Math.Max(0, Math.Min(n, b.Cfg.PainMax));
            BattleView.DevRedraw();
            ok = u.Pain == n;
            return "人 " + u.Id + " pain=" + u.Pain + "/" + b.Cfg.PainMax;
        }


        private static string SetEnemyStun(string who, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver || b.Player == null) return "不在战斗里";
            if (string.IsNullOrEmpty(who)) return "用法：set enemystun <敌人编号或种类片段>";
            Unit u = FindEnemy(b, who);
            if (u == null || u.Down) return "找不到站着的敌人 " + who;
            u.StunTurns = 1;
            u.Intent = new Intent { Kind = IntentKind.Stunned };
            BattleView.DevRedraw();
            ok = true;
            return "人 " + u.Id + " 晕 1 回合";
        }


        private static string SetEnemyHp(string who, string ns, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver || b.Player == null) return "不在战斗里";
            int n;
            if (string.IsNullOrEmpty(who) || ns == null || !int.TryParse(ns, out n)) return "用法：set enemyhp <敌人编号或种类片段> <n>（编号、种类看 state 的 unit 行）";
            Unit u = FindEnemy(b, who);
            if (u == null) return "找不到敌人 " + who + "（state 看 unit 行的编号和种类）";
            if (u.Down) return "人 " + u.Id + " 已经倒下";
            int was = u.Hp;
            u.Hp = Math.Max(1, Math.Min(n, u.MaxHp));
            BattleView.DevRedraw();
            ProbeLog.Line("[控制台] 敌人 " + u.Id + " 生命 " + was + " → " + u.Hp + "/" + u.MaxHp);
            ok = u.Hp == n;
            return "人 " + u.Id + "（" + (u.Kind ?? "unit") + "）hp=" + was + " → " + u.Hp + "/" + u.MaxHp + (ok ? "" : "（只能 1 到 " + u.MaxHp + "）");
        }


        private static string SetHostile(string who, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver || b.Player == null) return "不在战斗里";
            if (string.IsNullOrEmpty(who)) return "用法：set hostile <敌人编号或种类片段>（编号、种类看 state 的 unit 行）";
            Unit u = FindEnemy(b, who);
            if (u == null) return "找不到敌人 " + who + "（state 看 unit 行的编号和种类）";
            string was = u.Mood + "/" + u.Attitude;
            string why = b.DevSetHostile(u);
            if (why != null) return "没改成：" + why;
            BattleView.DevRedraw();
            ProbeLog.Line("[控制台] 敌对 " + u.Id + " " + was + " → " + u.Mood + "/" + u.Attitude);
            ok = u.Mood == Mood.Hostile;
            return "人 " + u.Id + "（" + (u.Kind ?? "unit") + "）mood/attitude " + was + " → " + u.Mood + "/" + u.Attitude + "，朝向 " + u.Facing;
        }


        private static string DevPlace(ConsoleRequest r, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver || b.Player == null) return "不在战斗里";
            string who = r.P(1) ?? r.Get("id");
            int x = r.P(2) != null ? ParseIntOr(r.P(2)) : r.Int("x", int.MinValue);
            int y = r.P(3) != null ? ParseIntOr(r.P(3)) : r.Int("y", int.MinValue);
            if (string.IsNullOrEmpty(who) || x == int.MinValue || y == int.MinValue) return "用法：dev place <人编号或种类片段> <x> <y>（编号、种类看 state 的 unit 行）";
            Unit u = FindEnemy(b, who);
            if (u == null) return "找不到敌人 " + who + "（state 看 unit 行的编号和种类）";
            Pos from = u.Pos;
            string why = b.DevPlaceUnit(u, new Pos(x, y));
            if (why != null) return "没摆成：" + why;
            BattleView.DevRedraw();
            ProbeLog.Line("[控制台] 摆人 " + u.Id + " " + from + " → " + u.Pos);
            ok = true;
            return "摆好了：人 " + u.Id + "（" + (u.Kind ?? "unit") + "）从 " + from + " 到 " + u.Pos + "；你在 " + b.Player.Pos;
        }

        private static int ParseIntOr(string s) { int v; return int.TryParse(s, out v) ? v : int.MinValue; }


        private static string DevGunMod(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string h = (r.Get("hand") ?? "right").ToLowerInvariant();
            GameItem gun = GearWindow.ItemIn(h == "left" ? 0 : 1);
            if (gun == null) return h + "手格子里没有东西（先 spawn 一把枪到 where=" + h + "）";
            if (gun.contentWindow == null) return gun.identifier + " 没有改枪窗口";
            gun.contentWindow.Show();
            gun.contentWindow.ToFront();
            GunPanel.DevScanNow();
            if (r.Get("class") != null)
            {
                string tip = GunPanel.DevHoverClass();
                ok = tip != null;
                return ok ? "指着类别标签：" + tip.Replace("\n", " / ") : "面板没出，指不了类别标签";
            }
            ok = true;
            return "已打开 " + gun.name + "（" + gun.identifier + "）的改枪窗口；枪械属性面板 " + (GunPanel.DevOpen ? "已出" : "没出（默认不弹出：点窗口下面的按钮，或 modcfg gunpanel 1）");
        }


        private static string DevHoverUnit(ConsoleRequest r, out bool ok)
        {
            ok = false;
            Battle b = RunSession.Current;
            if (b == null || b.IsOver) return "不在战斗里";
            int id = r.Int("id", int.MinValue);
            Unit u = null;
            foreach (Unit x in b.Units) if (x.Id == id) u = x;
            if (u == null) return "没有编号 " + id + " 的人（state 里看场上的人）";
            int icon = r.Int("icon", -1);
            if (icon >= 0)
            {
                string tip = BattleView.DevHeadStatusHover(u, icon);
                if (tip == null) return "他头顶没有第 " + icon + " 个图标（头顶：" + BattleView.DevHeadNames(u) + "）";
                ok = true;
                return "停在 " + id + " 头顶第 " + icon + " 个图标上，说明框：" + tip;
            }
            BattleView.DevHover(u.Pos.X, u.Pos.Y);
            ok = true;
            return "停在 " + id + " 那一格 (" + u.Pos.X + "," + u.Pos.Y + ") 上；头顶：" + BattleView.DevHeadNames(u) + "。说明框看 layout 或截图";
        }


        private static string DevAlert(ConsoleRequest r, out bool ok)
        {
            ok = false;
            string id = SiteId(r.P(1) ?? r.Get("site"));
            int n;
            if (r.P(2) == null || !int.TryParse(r.P(2), out n)) n = r.Int("n", int.MinValue);
            if (string.IsNullOrEmpty(id) || n == int.MinValue) return "要 dev alert <den|rat|scav|地点id> <档数>";
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            ModHelper.SetModDataInt(NightRunMod.Id, id + ".alert", n);
            ModHelper.SetModDataInt(NightRunMod.Id, id + ".alert_day", day);
            WildCalm.SyncAll();
            ok = true;
            return id + " 的戒备记成 " + n + " 档（第 " + day + " 天）；目标板上 goto board 重开后才看得到。会写进存档";
        }


        private static string DevUse(ConsoleRequest r, out bool ok)
        {
            ok = false;
            GameItem it = null;
            int uid = r.Int("uid", 0);
            string frag = r.P(1);
            if (uid != 0) it = FindByUid(uid);
            else if (!string.IsNullOrEmpty(frag))
            {
                foreach (GameItem x in CarriedItems())
                    if (x != null && x.identifier != null && x.identifier.IndexOf(frag, StringComparison.OrdinalIgnoreCase) >= 0 && x.onActivateSlotItemFunc != null) { it = x; break; }
                if (it == null) foreach (GameItem x in CarriedItems())
                    if (x != null && x.identifier != null && x.identifier.IndexOf(frag, StringComparison.OrdinalIgnoreCase) >= 0) { it = x; break; }
            }
            else return "要 dev use <物品id片段> 或 dev use uid=<编号>";
            if (it == null) return "带着的东西里没有这件（items where=carried 看）";
            if (it.onActivateSlotItemFunc == null) return it.identifier + " 身上没有使用回调（原版也不能双击的就是这样）";
            ProbeLog.Line("[控制台] 双击使用 " + it.identifier + "（uid " + it.uniqueId + "，走原版物品的使用回调）");
            it.onActivateSlotItemFunc(it, null, null);
            ok = true;

            return "已双击 " + it.identifier + "（uid " + it.uniqueId + "）；用没用上看 state、log（不启用饱食水分的地点，吃的喝的双击是给予）";
        }
    }
}
#endif
