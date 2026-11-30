using System;

namespace Photon.Hive.Plugin
{
    public abstract class PluginWorkerBase : IPluginWorker
    {
        /// <summary>
        /// can be recreated later using better name
        /// </summary>
        protected IPluginLogger logger;

        public IPluginWorkerHost Host { get; private set; }

        void IPluginWorker.ReportError(short errorCode, Exception ex, object state)
        {
            this.logger.ErrorFormat("Error reported by worker host. code:{0}, state:'{1}', ex:{3}", errorCode, state, ex);

            this.ReportError(errorCode, ex, state);
        }

        void IPluginWorker.SetupInstance(IPluginWorkerHost host)
        {
            this.Host = host;
            this.logger = this.Host.CreateLogger(this.GetType().Name);

            this.SetupInstance();
        }

        protected abstract void SetupInstance();

        protected virtual void ReportError(short errorCode, Exception ex, object state)
        {

        }
    }
}
