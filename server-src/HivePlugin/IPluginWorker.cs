using System;

namespace Photon.Hive.Plugin
{
    public interface IPluginWorker
    {
        void ReportError(short errorCode, Exception ex, object state);

        void SetupInstance(IPluginWorkerHost host);
    }
}
