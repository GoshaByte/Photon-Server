using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using ExitGames.Logging;
using Newtonsoft.Json;

namespace Photon.LoadBalancing.UnitTests.UnifiedServer.HttpListeners
{
    public class CustomAuthHttpListener : IDisposable
    {
        private readonly HttpListener listener;

        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private class CustomAuthResponse
        {
            public Dictionary<string, object> QueryString;
            public object PostData;
        }

        private readonly CustomAuthResponse authCheckResponse = new CustomAuthResponse();


        public bool IsRunning { get; private set; }

        public bool IsDisposed { get; private set; }

        public Uri Url { get; }

        public CustomAuthHttpListener(bool start = true)
        {
            var uri = $"http://localhost:{55533}";
            this.Url = new Uri(uri);

            this.listener = new HttpListener();
            this.listener.Prefixes.Add(this.Url.ToString());

            if (start)
            {
                this.Start();
            }
        }

        public CustomAuthHttpListener(Uri uriPrefix)
        {
            this.Url = uriPrefix;
            this.listener = new HttpListener();
            this.listener.Prefixes.Add(uriPrefix.ToString());
        }

        public void Start()
        {
            lock (this.listener)
            {
                if (this.IsDisposed)
                {
                    throw new ObjectDisposedException(nameof(CustomAuthHttpListener));
                }

                if (log.IsDebugEnabled)
                {
                    log.Debug("Starting Http Listener ....");
                }

                if (this.IsRunning)
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug("Http Listener is running. return");
                    }

                    return;
                }

                this.listener.Start();
                this.IsRunning = true;
                this.listener.GetContextAsync().ContinueWith(this.HandleRequest);

                if (log.IsDebugEnabled)
                {
                    log.Debug("Http Listener started");
                }

            }
        }

        public void Stop()
        {
            if (log.IsDebugEnabled)
            {
                log.Debug("Http Listener stopping");
            }
            lock (this.listener)
            {
                if (this.IsDisposed)
                {
                    throw new ObjectDisposedException(nameof(CustomAuthHttpListener));
                }
                this.listener.Stop();
                this.IsRunning = false;
            }
        }

        public void Dispose()
        {
            if (log.IsDebugEnabled)
            {
                log.Debug("Http Listener disposing");
            }
            lock (this.listener)
            {
                if (this.IsDisposed)
                {
                    return;
                }

                this.Stop();
                this.IsDisposed = true;

                this.listener.Abort();
            }
        }

        private async void HandleRequest(Task<HttpListenerContext> contextTask)
        {
            if (contextTask.IsCanceled)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug("Task canceled");
                }
                return;
            }

            if (contextTask.IsFaulted && contextTask.Exception?.InnerException is ObjectDisposedException)
            {
                log.Debug("Task faulted with ObjectDisposedException");
                return;
            }

            try
            {
                _ = this.listener.GetContextAsync().ContinueWith(this.HandleRequest, TaskContinuationOptions.OnlyOnRanToCompletion);
            }
            catch (ObjectDisposedException) { }

            if (!contextTask.IsFaulted)
            {
                await this.HandleRequest(contextTask.Result);
            }
        }

        private async Task HandleRequest(HttpListenerContext context)
        {
            try
            {
                if (log.IsDebugEnabled)
                {
                    log.DebugFormat("Handling of the request, request:{0}", context.Request.RawUrl);
                }


                byte[] data = Array.Empty<byte>();

                var request = context.Request;
                if (request.RawUrl.Contains("dev/auth-check"))
                {
                    data = this.HandleDevAuthCheck(context);
                }
                else if (request.RawUrl.Contains("dev/auth"))
                {
                    data = this.HandleDevAuth(context);
                }
                else
                {
                    var userNameParam = request.QueryString["username"];

                    if (string.IsNullOrEmpty(userNameParam))
                    {
                        if (log.IsDebugEnabled)
                        {
                            log.Debug("user name is not set. Reject");
                        }

                        data = Encoding.UTF8.GetBytes("{ \"ResultCode\": 3, \"Message\": \"UserId is not set.\" }");
                    }
                    else
                    {
                        if (userNameParam == "testUserName" || userNameParam == "yes")
                        {
                            if (log.IsDebugEnabled)
                            {
                                log.Debug("Custom Auth passed");
                            }
                            // success
                            data = Encoding.UTF8.GetBytes($"{{ \"ResultCode\": 1, \"UserId\": \"{userNameParam}\", \"Nickname\": \"nick\", \"AuthCookie\": {{ \"Param1\": 1, \"Param2\": \"2\" }}}}");
                        }
                        else
                        {
                            if (log.IsDebugEnabled)
                            {
                                log.Debug($"Custom Auth wrong user name {userNameParam}. Reject");
                            }
                            data = Encoding.UTF8.GetBytes("{ \"ResultCode\": 2, \"Message\": \"Authentication failed. Wrong credentials.\" }");
                        }
                    }

                }
                await context.Response.OutputStream.WriteAsync(data, 0, data.Length);
                await context.Response.OutputStream.FlushAsync();
                context.Response.Close();
            }
            catch (Exception e)
            {
                log.Error(e);

                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.StatusDescription = e.Message;
                context.Response.Close();
            }
        }

        /// <summary>
        /// logic in this method and HandleDevAuth is just to simulate what we had on webscript.io.
        /// I believe that those sources were lost when service were closed
        /// all we need to check that server got correct parameters. so, we collect them during auth request
        /// and return them during auth-check request that done one after the other.
        /// no more external services.
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        private byte[] HandleDevAuthCheck(HttpListenerContext context)
        {
            if (this.authCheckResponse.PostData == null && this.authCheckResponse.QueryString == null)
            {
                return Encoding.UTF8.GetBytes("{}");
            }

            var resultStr = JsonConvert.SerializeObject(this.authCheckResponse);

            this.authCheckResponse.PostData = null;
            this.authCheckResponse.QueryString = null;

            return Encoding.UTF8.GetBytes(resultStr);
        }

        private byte[] HandleDevAuth(HttpListenerContext context)
        {
            var request = context.Request;

            this.authCheckResponse.QueryString = new Dictionary<string, object>();

            this.authCheckResponse.QueryString.Clear();

            foreach (string s in request.QueryString.AllKeys)
            {
                this.authCheckResponse.QueryString.Add(s, request.QueryString.Get(s));
            }

            var buff = new byte[request.ContentLength64];
            request.InputStream.Read(buff, 0, buff.Length);

            var str = Encoding.UTF8.GetString(buff);

            try
            {
                this.authCheckResponse.PostData = Newtonsoft.Json.JsonConvert.DeserializeObject(str);
            }
            catch(Exception)
            {
                this.authCheckResponse.PostData = str;
            }

            return Encoding.UTF8.GetBytes($"{{ \"ResultCode\": 1, \"UserId\": \"Player1\", \"Nickname\": \"nick\", \"AuthCookie\": {{ \"Param1\": 1, \"Param2\": \"2\" }}}}");
        }
    }
}
