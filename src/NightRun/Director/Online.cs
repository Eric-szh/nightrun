using System;

namespace NightRunRatDirector
{
    // A transport never receives a Battle or a mutable game object. All orders
    // pass through the same legality and replay checks as offline recordings.
    public interface ICommandReply : IDisposable
    {
        bool Done { get; }
        long Code { get; }
        bool Success { get; }
        string Text { get; }
    }

    public interface ICommandTransport
    {
        ICommandReply Send(byte[] body, string probeKey, Action<string> progress);
        void AcceptProbe();
        void Reset();
    }

    public static class Online
    {
        internal static ICommandTransport Provider { get; private set; }
        public static void Attach(ICommandTransport provider)
        {
            if (provider == null) throw new ArgumentNullException(nameof(provider));
            if (provider.GetType().Assembly.GetName().Name != "NightRun.DirectorOnline")
                throw new InvalidOperationException("Expected the NightRun online extension");
            if (DirectorHost.UseLegacy) return;
            if (Provider != null && Provider != provider) throw new InvalidOperationException("Director already registered");
            Provider = provider;
        }
        public static void Detach(ICommandTransport provider)
        {
            if (provider == null || provider != Provider) return;
            try { ChallengeBridge.Active?.StopOnline(); }
            finally { Provider = null; provider.Reset(); }
        }
    }

    public sealed partial class Director
    {
        private void Disconnect()
        {
            connected = false;
            Online.Provider?.Reset();
        }

        internal void StopOnline()
        {
            liveHive = liveCards = liveLedger = false;
            CancelProbe();
            CancelCardRequest();
            ClosePanel();
            Disconnect();
        }
    }
}
