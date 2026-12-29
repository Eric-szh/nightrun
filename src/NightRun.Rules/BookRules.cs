namespace NightRun.Rules
{

    public sealed class CellRule
    {
        public readonly string Word;
        public readonly bool Copy;

        public readonly bool HandShots;

        public readonly bool Away;
        public CellRule(string word, bool copy, bool handShots, bool away) { Word = word; Copy = copy; HandShots = handShots; Away = away; }
    }

    public static class CellRules
    {
        private const bool Copy = true, Keep = false, Hands = true, NoHands = false, Away = true, Stay = false;

        public static readonly CellRule AtDoor = new CellRule("出发时", Keep, NoHands, Stay);
        public static readonly CellRule RoomIn = new CellRule("进房间前", Keep, NoHands, Stay);
        public static readonly CellRule RouteSlot = new CellRule("路线图上槽里的电池变了后", Keep, NoHands, Stay);
        public static readonly CellRule OutsideRoom = new CellRule("库存、缴获拿放后", Keep, NoHands, Stay);
        public static readonly CellRule RoomOut = new CellRule("出房间后", Keep, NoHands, Stay);
        public static readonly CellRule IntoBox = new CellRule("电池放进箱子", Copy, NoHands, Away);
        public static readonly CellRule OutOfBox = new CellRule("电池从箱子拿回", Copy, NoHands, Stay);
        public static readonly CellRule GroundStashed = new CellRule("地面存进房间", Keep, NoHands, Stay);
        public static readonly CellRule GroundBack = new CellRule("地面放回", Keep, NoHands, Stay);
        public static readonly CellRule Trash = new CellRule("销毁格子动了电池", Copy, NoHands, Stay);

        public static readonly CellRule HandKnown = new CellRule("登记能量枪、电击武器后", Keep, NoHands, Stay);
        public static readonly CellRule AuthorUsed = new CellRule("作者的函数用掉电池后", Copy, NoHands, Stay);

        public static readonly CellRule HandTaken = new CellRule("战斗中拿起后", Keep, NoHands, Stay);
        public static readonly CellRule SlotChanged = new CellRule("战斗中槽里的电池变了后", Keep, NoHands, Stay);
        public static readonly CellRule DevKit = new CellRule("开发配装", Keep, Hands, Stay);
        public static readonly CellRule Dev = new CellRule("开发", Copy, Hands, Stay);
    }




    public sealed class BookRule
    {
        public readonly string Name;
        public readonly bool Tree;
        public readonly bool Room;
        public readonly PlaceRule Place;
        public readonly bool AmmoOnly;
        public readonly CellRule Cells;
        public readonly string Log;
        public readonly string Basis;

        public BookRule(string name, bool tree, bool room, PlaceRule place, bool ammoOnly, CellRule cells, string log, string basis)
        {
            Name = name; Tree = tree; Room = room; Place = place; AmmoOnly = ammoOnly; Cells = cells; Log = log; Basis = basis;
        }

#if !NR_RELEASE

        public BookRule DevWith(string column, object value)
        {
            return new BookRule(Name, column == "Tree" ? (bool)value : Tree, column == "Room" ? (bool)value : Room, column == "Place" ? (PlaceRule)value : Place,
                column == "AmmoOnly" ? (bool)value : AmmoOnly, column == "Cells" ? (CellRule)value : Cells, column == "Log" ? (string)value : Log, Basis);
        }
#endif
    }


    public static class BookRules
    {
        private const bool Tree = true, One = false, Room = true, NoRoom = false, All = false, Ammo = true;


        public static readonly BookRule BoxTaken = new BookRule("BoxTaken", One, Room, PlaceRules.FoundNow, All, null, null, "搜到的当场登记");
        public static readonly BookRule OwnFromBox = new BookRule("OwnFromBox", Tree, Room, PlaceRules.FoundNow, All, CellRules.OutOfBox, "从箱子拿回", "看板 099");
        public static readonly BookRule CaptureTaken = new BookRule("CaptureTaken", One, Room, PlaceRules.FoundNow, All, CellRules.OutsideRoom, null, "缴获窗口拿的");
        public static readonly BookRule CaptureLeft = new BookRule("CaptureLeft", One, Room, PlaceRules.FoundNow, All, CellRules.OutsideRoom, null, "关缴获窗口，整件落到地上");

        public static readonly BookRule CaptureMerged = new BookRule("CaptureMerged", One, NoRoom, null, All, null, null, "关缴获窗口，并进一叠");

        public static readonly BookRule StackOut = new BookRule("StackOut", One, Room, null, All, null, null, "看板 1083：直接叠上去的也是拿走");
        public static readonly BookRule Bartered = new BookRule("Bartered", One, Room, PlaceRules.FoundNow, All, null, null, "以物易物换来的");
        public static readonly BookRule AirDropped = new BookRule("AirDropped", One, Room, PlaceRules.FoundNow, All, null, null, "作者的按钮投下的");
        public static readonly BookRule ExitGoods = new BookRule("ExitGoods", One, Room, PlaceRules.FoundNow, All, null, null, "撤离点给的");

        public static readonly BookRule GroundBack = new BookRule("GroundBack", One, Room, PlaceRules.FoundNow, All, null, null, "地面一间一份");
        public static readonly BookRule ShelfTaken = new BookRule("ShelfTaken", One, Room, PlaceRules.FoundNow, All, CellRules.OutsideRoom, null, "库存窗口拿的");
        public static readonly BookRule Loose = new BookRule("Loose", One, Room, PlaceRules.FoundNow, All, null, null, "看板 026，半秒补登");

        public static readonly BookRule TrashBack = new BookRule("TrashBack", One, Room, PlaceRules.FoundNow, All, null, null, "从销毁格拿回");

        public static readonly BookRule UtilityEat = new BookRule("UtilityEat", One, Room, PlaceRules.NotLocked, All, null, null, "手册 7.11");

        public static readonly BookRule UtilityOut = new BookRule("UtilityOut", One, Room, PlaceRules.FoundNow, All, null, null, "手册 7.11");
        public static readonly BookRule DevKit = new BookRule("DevKit", One, Room, PlaceRules.FoundNow, All, null, null, "开发配装");


        public static readonly BookRule BoxBack = new BookRule("BoxBack", Tree, Room, null, All, CellRules.IntoBox, "放回箱子", "手册 2575：拿不到的不算备弹");

        public static readonly BookRule StackIn = new BookRule("StackIn", One, Room, null, All, null, "并进箱子里的一叠", "手册 2575：拿不到的不算备弹");
        public static readonly BookRule OwnToBox = new BookRule("OwnToBox", Tree, Room, null, All, CellRules.IntoBox, "放进箱子", "看板 099");

        public static readonly BookRule CaptureBack = new BookRule("CaptureBack", Tree, NoRoom, null, All, CellRules.OutsideRoom, "放回箱子", "手册 2575：拿不到的不算备弹");

        public static readonly BookRule GroundStash = new BookRule("GroundStash", One, Room, null, All, null, "留在地面上", "地面一间一份");

        public static readonly BookRule ShelfBack = new BookRule("ShelfBack", One, NoRoom, null, All, CellRules.OutsideRoom, "放回箱子", "放回库存窗口、清扫送回店里");

        public static readonly BookRule TrashIn = new BookRule("TrashIn", One, Room, null, All, null, "放进销毁格子", "销毁格");
        public static readonly BookRule DevGone = new BookRule("DevGone", One, Room, null, All, null, "开发收走", "开发配装");
        public static readonly BookRule UtilityAmmo = new BookRule("UtilityAmmo", One, Room, null, Ammo, null, null, "手册 7.11，辅助格里的不算备弹");

        public static readonly BookRule AuthorUsed = new BookRule("AuthorUsed", One, NoRoom, null, All, null, "作者的函数用掉", "看板 1441");
        public static readonly BookRule PouredRation = new BookRule("PouredRation", One, Room, null, All, null, "倒进容器了", "看板 461");
    }
}
