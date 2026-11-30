using System;

namespace Photon.Hive.Plugin
{
    public interface IPluginWorkerHost
    {
        IPluginLogger CreateLogger(string name);

        int Enqueue(Action action);
        object CreateTimer(Action action, int firstInMs, int regularInMs);
        object CreateOneTimeTimer(Action action, int firstInMs);
        void StopTimer(object timer);

        void HttpRequest(HttpRequest request);

    }
}
