using System;
using System.IO;
using System.Text;
using Photon.Hive.Plugin;

namespace TestPlugins
{
    /// <summary>
    /// class that demonstrates simple worker class that helps organize activity in parallel with rooms activity
    /// </summary>
    public class PluginWorker : PluginWorkerBase
    {
        private long timerOffset;
        public delegate void OnGlobalTimerCallback(long offset);

        public OnGlobalTimerCallback OnGlobalTimer;
        protected override void SetupInstance()
        {
            this.logger = this.Host.CreateLogger("PluginWorker");

            this.OnGlobalTimer = offset => { };

            // starting of timer
            var interval = 5000;
            this.Host.CreateTimer(() =>
            {
                this.timerOffset += interval;
                this.OnGlobalTimer(this.timerOffset);
            }, interval, interval);
        }

        public void SendHttp(string url, object stats, Action<IHttpResponse, object> callback)
        {
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(stats);
            var bytes = Encoding.UTF8.GetBytes(json);
            var ms = new MemoryStream(bytes);

            var r = new HttpRequest
            {
                Url = url,
                Method = "POST",
                DataStream = ms,
                Callback = ((response, state) => this.OnHttpCallResults(response, state, callback))
            };
            this.Host.HttpRequest(r);
        }

        private void OnHttpCallResults(IHttpResponse response, object userstate, Action<IHttpResponse, object> callback)
        {
            //logging, response processing here same as in plugins code

            callback(response, userstate);
        }
    }
}
