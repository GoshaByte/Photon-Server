using System;

using Photon.Hive.Plugin;

namespace TestPlugins
{
    class BeforeJoinAsyncCallPlugin : TestPluginBase
    {
        private readonly Uri listenerUrl;

        public BeforeJoinAsyncCallPlugin(Uri listenerUrl)
        {
            this.listenerUrl = listenerUrl;
        }

        public override void BeforeJoin(IBeforeJoinGameCallInfo info)
        {
            var httpReq = new HttpRequest
            {
                Async = true,
                Callback = this.HttpCallback,
                Url = this.listenerUrl.OriginalString + "/BeforeJoin"
            };

            this.PluginHost.HttpRequest(httpReq, info);
        }

        private void HttpCallback(IHttpResponse response, object userstate)
        {
            response.CallInfo.Continue();
        }

        protected override void ReportError(short errorCode, Exception exception, object state)
        {
            base.ReportError(errorCode, exception, state);
            this.PluginHost.BroadcastErrorInfoEvent($"got error report {errorCode}, exception:{exception.Message}");
        }
    }
}
