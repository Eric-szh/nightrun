using System;
using System.Collections.Generic;

namespace NightRun.Rules
{




    public sealed class JobReceipt
    {

        [ThreadStatic] internal static JobReceipt Writing;

        public readonly string Source;
        public readonly AllyText Job;

        public readonly List<string> Got = new List<string>();

        public readonly List<AllyText> Lines = new List<AllyText>();

        public int Money { get; internal set; }

        internal JobReceipt(string source, AllyText job) { Source = source; Job = job; }
    }


    public sealed class ReceiptDef : TalkDef
    {
        public readonly JobReceipt Receipt;
        internal ReceiptDef(JobReceipt r) : base(r.Source) { Receipt = r; }
        internal override Action<Dictionary<string, object>>[] Acts { get { return new Action<Dictionary<string, object>>[0]; } }
    }
}
