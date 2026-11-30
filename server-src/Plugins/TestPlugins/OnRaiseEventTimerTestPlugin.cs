using Photon.Hive.Plugin;

namespace TestPlugins
{
    class OnRaiseEventTimerTestPlugin : TestPluginBase
    {
        private readonly HttpPluginsTestListener listener;
        private const string ConfigKey = "config";
        private HttpRequest request;

        private bool noCallback;

        public OnRaiseEventTimerTestPlugin(HttpPluginsTestListener listener)
        {
            this.listener = listener;
        }

        private void SetupPlugin(ICreateGameCallInfo info)
        {
            var config = (string)info.Request.GameProperties[ConfigKey];
            this.PluginHost.LogDebug("Got next config '" + config + "' for game:" + info.Request.GameId);

            this.noCallback = config.Contains("NoCallback");
            request = new HttpRequest
            {
                Async = config.Contains("Async"),
                Url = this.listener.GetWebHooks12GameEventUrl(),
            };

        }

        public override void OnCreateGame(ICreateGameCallInfo info)
        {
            this.SetupPlugin(info);
            base.OnCreateGame(info);
        }

        public override void OnRaiseEvent(IRaiseEventCallInfo info)
        {
            this.DoHttpCall(info, (response, state) =>
            {
                this.PluginHost.LogDebug("Executing http callback for OnRaiseEvent");
                this.PluginHost.CreateOneTimeTimer(info, () =>
                {
                    this.PluginHost.LogDebug("Executing timer callback for OnRaiseEvent");
                    if (!this.noCallback)
                    {
                        info.Continue();
                    }
                    this.BroadcastEvent(123, null);
                }, 1000);
            });
        }

        private void DoHttpCall(ICallInfo info, HttpRequestCallback callback)
        {
            request.Callback = callback;

            this.PluginHost.HttpRequest(request, info);
        }
    }
}
