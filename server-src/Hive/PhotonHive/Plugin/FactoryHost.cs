using System;
using ExitGames.Concurrency.Fibers;
using ExitGames.Threading;
using Photon.Common.Configuration;
using Photon.Plugins.Common;

namespace Photon.Hive.Plugin
{
    public class FactoryHost : IFactoryHost
    {
        private readonly IPluginLogMessagesCounter logMessagesCounter;
        private readonly HttpQueueSettings httpQueueSettings;
        private readonly IExtendedExecutor executor;

        public FactoryHost(IPluginLogMessagesCounter logMessagesCounter, HttpQueueSettings httpQueueSettings, IExtendedExecutor executor)
        {
            this.logMessagesCounter = logMessagesCounter;
            this.httpQueueSettings = httpQueueSettings;
            this.executor = executor;
        }

        public IPluginFiber CreateFiber()
        {
            var fiber = new ExtendedPoolFiber(this.executor ?? new ExtendedFailSafeExecutor());
            fiber.Start();
            return new PluginFiber(fiber);
        }

        public IPluginLogger CreateLogger(string loggerName)
        {
            return new PluginLogger(loggerName, this.logMessagesCounter);
        }

        public IPluginWorkerHost CreateWorkerHost(IPluginWorker worker)
        {
            if (worker == null)
            {
                throw new ArgumentNullException(nameof(worker));
            }

            var fiber = new ExtendedPoolFiber(this.executor ??
                                              new ExtendedFailSafeExecutor((e) =>
                                                                               worker
                                                                                   .ReportError(Plugins.Common.ErrorCodes.UnhandledException,
                                                                                    e, null)));
            fiber.Start();
            var res = new PluginWorkerHost(fiber, worker, this.httpQueueSettings, this.logMessagesCounter);

            //we set it here because now hosts construction is complete. and it is safe to assign it
            worker.SetupInstance(res);

            return res;
        }
    }
}
