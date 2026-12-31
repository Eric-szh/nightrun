using System;
using System.Collections.Generic;

namespace NightRunBuiltIn
{
    using Row = Dictionary<string, object>;





    internal static class OwnTonight
    {

        private static readonly string[] TrashMaterials = { "nuts_metal", "wire", "printer_plastic" };

        private static readonly string[] ReliefGoods = { "toilet_paper", "paper_towel", "shampoo" };
        private const string Crowd = "config:TonightCrowd", Armed = "config:TonightArmed", Dark = "config:DarkVisionLoss";

        public static void Register(string source, Func<string, object> lookup)
        {
            var reg = (Action<string, string, Row>)lookup("register_tonight");
            Action<string, object, object[]> add = (name, nums, more) =>
            {
                var row = new Row { { "name", "nightrun.board.tonight_" + name + "_name" }, { "desc", "nightrun.board.tonight_" + name + "_desc" }, { "desc_nums", nums } };
                reg(source, name, row.And(more));
            };
            add("crowded", Crowd, new object[] { "more", Crowd });
            add("sparse", Crowd, new object[] { "fewer", Crowd, "empty_box", true });
            add("armed", Armed, new object[] { "sites", "listed", "to_gun", Armed });
            add("blackout", Dark, new object[] { "news", "stationWideBlackout", "dark", true });



            add("lower_blackout", Dark, new object[] { "sites", "listed", "news", "powerShortage", "dark", true });
            add("mob_justice", "config:TonightLynched", new object[] { "sites", "listed", "news", "lower_level_mob_justice", "fewer", "config:TonightLynched", "fewer_who", "thieves", "wary", true });
            add("new_guns", Armed, new object[] { "sites", "listed", "news", "bm_illegal_weapon_shipment", "to_gun", Armed });
            add("gun_buyers", "config:TonightGunsSold", new object[] { "sites", "listed", "news", "rev_mobilization_secret", "to_pipe", "config:TonightGunsSold" });
            add("pickpockets", "config:TonightOut", new object[] { "sites", "listed", "news", "cruiseShipDocked", "fewer", "config:TonightOut", "fewer_who", "thieves", "come_back", true });
            add("barter", "config:TonightTraders", new object[] { "sites", "listed", "news", new[] { "badNutrifruitHarvest", "seedShortage", "water_treatment_breakdown", "scheduled_treatment_maintenance" },
                "more", "config:TonightTraders", "barter", true });
            add("relief", "config:TonightReliefPeople", new object[] { "sites", "listed", "news", new[] { "ul_household_relief", "storeroom_excavated" }, "more", "config:TonightReliefPeople", "goods", ReliefGoods });

            add("fresh_trash", "config:TonightRats", new object[] { "sites", "listed", "news", "fresh_dump", "more", "config:TonightRats", "goods", TrashMaterials });

            add("packed", "config:TonightPackedGuards", new object[] { "sites", "listed", "news", "medicalSuppliesShortage", "door_guards", "config:TonightPackedGuards", "pack_goods", true });
            add("testing", new object[] { "config:TonightHighVisionLoss", "config:TonightHighHp" }, new object[] { "sites", "listed", "news", "oxymoreWave", "high", true });
        }
    }
}
