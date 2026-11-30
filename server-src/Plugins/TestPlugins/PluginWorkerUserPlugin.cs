using System;
using System.Collections.Generic;
using Photon.Hive.Plugin;

namespace TestPlugins
{
    internal class PluginWorkerUserPlugin : TestPluginBase
    {
        private readonly PluginWorker pluginWorker;
        private readonly Uri listenerUrl;

        public PluginWorkerUserPlugin(PluginWorker pluginWorker, Uri listenerUrl)
        {
            this.pluginWorker = pluginWorker;
            this.listenerUrl = listenerUrl;
        }
        public override void OnRaiseEvent(IRaiseEventCallInfo info)
        {
            base.OnRaiseEvent(info);

            if (info.Request.EvCode == 0)
            {
                // we just send request and once get response broadcast event

                this.pluginWorker.SendHttp(this.listenerUrl.OriginalString, "some stuff here", this.OnGetHttpResponse);

            }
            else if (info.Request.EvCode == 1)
            {
                //we create timer and also broadcast event once we get callback
                this.pluginWorker.Host.CreateOneTimeTimer(this.OnTimer, 100);
            }
        }

        private void OnTimer()
        {
            // IMPORTANT - we enqueue because timer callback is called from different fiber
            this.PluginHost.Enqueue(()=>this.BroadcastEvent(123, new Dictionary<byte, object>()));
        }

        private void OnGetHttpResponse(IHttpResponse arg1, object arg2)
        {
            // IMPORTANT - we enqueue because http callback is called from different fiber
            this.PluginHost.Enqueue(()=>this.BroadcastEvent(124, new Dictionary<byte, object>()));
        }
    }
}
