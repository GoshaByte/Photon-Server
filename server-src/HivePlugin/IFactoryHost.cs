using System;

namespace Photon.Hive.Plugin
{
    public interface IFactoryHost
    {
        [Obsolete]
        IPluginFiber CreateFiber();

        IPluginLogger CreateLogger(string loggerName);

        IPluginWorkerHost CreateWorkerHost(IPluginWorker worker);
    }
}
