using System;
using System.Net;

using ExitGames.Concurrency.Fibers;
using ExitGames.Logging;
using Photon.Common.Configuration;
using Photon.Common.Plugins;
using Photon.Plugins.Common;
using Photon.SocketServer.Net;

namespace Photon.Hive.Plugin
{
    public class PluginWorkerHost : IPluginWorkerHost, IPluginHttpUtilClient
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private readonly ExtendedPoolFiber executionFiber;
        private readonly IPluginWorker worker;
        private readonly IPluginLogMessagesCounter logMessagesCounter;


        public PluginWorkerHost(ExtendedPoolFiber executionFiber, IPluginWorker worker, HttpQueueSettings httpQueueSettings, IPluginLogMessagesCounter logMessagesCounter)
        {
            this.executionFiber = executionFiber;
            this.worker = worker;
            this.logMessagesCounter = logMessagesCounter;
            this.HttpRequestQueue = new HttpRequestQueue();

            this.HttpRequestQueue.MaxErrorRequests = httpQueueSettings.MaxErrorRequests;
            this.HttpRequestQueue.MaxTimedOutRequests = httpQueueSettings.MaxTimedOutRequests;
            this.HttpRequestQueue.ReconnectInterval = TimeSpan.FromMilliseconds(httpQueueSettings.ReconnectInterval);
            this.HttpRequestQueue.QueueTimeout = TimeSpan.FromMilliseconds(httpQueueSettings.QueueTimeout);
            this.HttpRequestQueue.MaxQueuedRequests = httpQueueSettings.MaxQueuedRequests;
            this.HttpRequestQueue.MaxBackoffInMilliseconds = httpQueueSettings.MaxBackoffTime;
            this.HttpRequestQueue.MaxConcurrentRequests = httpQueueSettings.MaxConcurrentRequests;
            this.HttpRequestQueue.ResponseMaxSizeLimit = httpQueueSettings.LimitHttpResponseMaxSize;

            this.HttpQueueRequestTimeout = httpQueueSettings.HttpRequestTimeout;
        }

        public IPluginLogger CreateLogger(string name)
        {
            return new PluginLogger("Worker." + name, this.logMessagesCounter);
        }

        public int Enqueue(Action action)
        {
            this.executionFiber.Enqueue(action);
            return EnqueueStatus.Success;
        }

        public object CreateTimer(Action action, int firstInMs, int regularInMs) =>
            this.executionFiber.ScheduleOnInterval(action, firstInMs, regularInMs);

        public object CreateOneTimeTimer(Action action, int firstInMs) => this.executionFiber.Schedule(action, firstInMs);

        public void StopTimer(object timer)
        {
            if (timer is IDisposable d)
            {
                d.Dispose();
            }
        }

        public void HttpRequest(HttpRequest request)
        {
            HttpRequest(this, request);
        }

        #region IPluginHttpUtilClient

        public IExtendedFiber ExecutionFiber => this.executionFiber;
        public ILogger Log => log;
        public HttpRequestQueue HttpRequestQueue { get; }

        public int HttpQueueRequestTimeout { get; }

        public void ResumeClient(Action resumeAction)
        {
            this.executionFiber.Resume(resumeAction);
        }

        public void SuspendClient(int timeout, Action timeoutAction)
        {
            this.executionFiber.Pause(timeout, timeoutAction);
        }

        public void PluginReportError(short errorCode, Exception ex, object state)
        {
            this.worker.ReportError(errorCode, ex, state);
        }

        #endregion    


        #region .methods

        public static void HttpRequest(IPluginHttpUtilClient client, HttpRequest request)
        {
            if (request.Callback == null)
            {
                var url = request.Url;
                client.Log.Debug("HttpRequest Callback is not set. Using default to log in case of error. " + url);

                request.Callback = (response, state) =>
                {
                    if (response.Status != HttpRequestQueueResult.Success)
                    {
                        client.Log.Warn($"PluginHost: Request to '{url}' failed. reason={response.Reason}, httpcode={response.HttpCode}, webstatus={response.WebStatus}, HttpQueueResult={response.Status}.");
                    }
                };
            }


            const int RequestRetryCount = 3;
            var requestTimeout = request.Timeout ?? client.HttpQueueRequestTimeout;
            if (requestTimeout == 0 || requestTimeout > client.HttpQueueRequestTimeout)
            {
                requestTimeout = client.HttpQueueRequestTimeout;
            }

            if (!request.Async)
            {
                var timeout = (int)client.HttpRequestQueue.QueueTimeout.TotalMilliseconds +
                    (RequestRetryCount + 1) * requestTimeout + 5000;

                void TimeoutAction()
                {
                    client.Log.ErrorFormat(
                           "Game: no resume after {0} ms. http call to {1}. Headers: {2}, CustomHeaders:{3}, " + "Accept:{4}, ContentType:{5}, Method:{6}",
                           timeout, request.Url,
                           request.Headers != null
                               ? Newtonsoft.Json.JsonConvert.SerializeObject(request.Headers)
                               : "<null>",
                           request.CustomHeaders != null
                               ? Newtonsoft.Json.JsonConvert.SerializeObject(request.CustomHeaders)
                               : "<null>", request.Accept, request.ContentType, request.Method);

                    var response = new HiveHostGame.HttpResponseImpl(request, null, HttpRequestQueueResultCode.RequestTimeout, string.Empty, (int)WebExceptionStatus.Timeout);
                    request.Callback(response, request.UserState);
                }

                client.SuspendClient(timeout, TimeoutAction);
            }

            try
            {
                var webRequest = (HttpWebRequest)WebRequest.Create(request.Url);
                webRequest.Proxy = ProxyHelper.GetProxyIfPresent();
                webRequest.Method = request.Method ?? "GET";
                webRequest.ContentType = request.ContentType;
                webRequest.Accept = request.Accept;
                webRequest.Timeout = requestTimeout;

                if (request.CustomHeaders != null)
                {
                    AddCustomHttpHeaders(client, request, webRequest);
                }

                if (request.Headers != null)
                {
                    AddPredefinedHttpHeaders(client, request, webRequest);
                }

                void Callback(HttpRequestQueueResultCode result, AsyncHttpRequest httpRequest, object state)
                {
                    if (client.Log.IsDebugEnabled)
                    {
                        client.Log.DebugFormat("callback for request is called.url:{0}.IsAsync:{1}", httpRequest.WebRequest.RequestUri, request.Async);
                    }

                    if (request.Async)
                    {
                        client.ExecutionFiber.Enqueue(() => HttpRequestCallback(client, request, result, httpRequest, state));
                    }
                    else
                    {
                        client.ResumeClient(() => HttpRequestCallback(client, request, result, httpRequest, state));
                    }
                }

                EnqueueWebRequest(client.HttpRequestQueue, request, RequestRetryCount, webRequest, Callback);
            }
            catch (WebException e)
            {
                client.Log.Error($"Exception calling Url:{request.Url}", e);
                var response = new HiveHostGame.HttpResponseImpl(request, null, HttpRequestQueueResultCode.Error, e.Message, (int)e.Status);
                request.Callback(response, request.UserState);
            }
            catch (Exception ex)
            {
                client.ExecutionFiber.Resume();

                client.Log.Error($"Exception calling Url:{request.Url}", ex);
                var response = new HiveHostGame.HttpResponseImpl(
                                                                 request,
                                                                 null,
                                                                 HttpRequestQueueResultCode.Error,
                                                                 ex.Message,
                                                                 (int)WebExceptionStatus.UnknownError);
                request.Callback(response, request.UserState);
            }
        }

        private static void EnqueueWebRequest(HttpRequestQueue queue, HttpRequest request, int RequestRetryCount, HttpWebRequest webRequest, HttpRequestQueueCallback callback)
        {
            switch (webRequest.Method)
            {
                case "GET":
                case "TRACE":
                case "HEAD":
                    queue.Enqueue(webRequest, callback, request.UserState, RequestRetryCount);
                    return;
            }
            if (request.DataStream != null)
            {
                queue.Enqueue(webRequest, request.DataStream.ToArray(), callback, request.UserState, RequestRetryCount);
            }
            else
            {
                queue.Enqueue(webRequest, callback, request.UserState, RequestRetryCount);
            }
        }

        private static void AddPredefinedHttpHeaders(IPluginHttpUtilClient client, HttpRequest request, HttpWebRequest webRequest)
        {
            foreach (var kv in request.Headers)
            {
                try
                {
                    if (!ApplyRestrictedHeader(client, kv.Key, kv.Value, webRequest))
                    {
                        webRequest.Headers.Add(kv.Key, kv.Value);
                    }
                }
                catch (Exception e)
                {
                    client.Log.Warn($"PluginWorkerHost: Header add exception. k'{kv.Key}', v:'{kv.Value}'. Game:{client}. Exception Msg:{e.Message}", e);
                }
            }
        }

        private static bool ApplyRestrictedHeader(IPluginHttpUtilClient client, HttpRequestHeader key, string value, HttpWebRequest webRequest)
        {
            switch (key)
            {
                case HttpRequestHeader.Accept:
                    webRequest.Accept = value;
                    break;
                case HttpRequestHeader.ContentType:
                    webRequest.ContentType = value;
                    break;
                case HttpRequestHeader.Date:
                    webRequest.Date = DateTime.Parse(value);
                    break;
                case HttpRequestHeader.Expect:
                    webRequest.Expect = value;
                    break;
                case HttpRequestHeader.IfModifiedSince:
                    webRequest.IfModifiedSince = DateTime.Parse(value);
                    break;
                case HttpRequestHeader.Referer:
                    webRequest.Referer = value;
                    break;
                case HttpRequestHeader.UserAgent:
                    webRequest.UserAgent = value;
                    break;
                case HttpRequestHeader.TransferEncoding:
                    webRequest.SendChunked = true;
                    webRequest.TransferEncoding = value;
                    break;
                case HttpRequestHeader.Host:
                case HttpRequestHeader.Range:
                case HttpRequestHeader.Connection:
                case HttpRequestHeader.ContentLength:
                    // "Proxy-Connection" is restricted but does not have enum value
                    client.Log.WarnFormat("PluginWorkerHost: Usage of restricted http header. k:'{0}', v:'{1}'. Context:{2}. ", key, value, client);
                    return true;
                default:
                    return false;
            }
            return true;
        }

        private static bool ApplyRestrictedHeader(IPluginHttpUtilClient client, string key, string value, HttpWebRequest webRequest)
        {
            switch (key)
            {
                case "Accept":
                    webRequest.Accept = value;
                    break;
                case "Date":
                    webRequest.Date = DateTime.Parse(value);
                    break;
                case "Expect":
                    webRequest.Expect = value;
                    break;
                case "Referer":
                    webRequest.Referer = value;
                    break;
                case "If-Modified-Since":
                    webRequest.IfModifiedSince = DateTime.Parse(value);
                    break;
                case "Content-Type":
                    webRequest.ContentType = value;
                    break;
                case "User-Agent":
                    webRequest.UserAgent = value;
                    break;
                case "Transfer-Encoding":
                    webRequest.SendChunked = true;
                    webRequest.TransferEncoding = value;
                    break;
                //case "Host":
                //case "Range":
                //case "Connection":
                //case "Content-Length":
                //case "Proxy-Connection":
                default:
                    if (WebHeaderCollection.IsRestricted(key))
                    {
                        client.Log.WarnFormat("PluginWorkerHost: Usage of restricted http header :'{0}' with value '{1}'. Context:{2}. ", key, value, client);
                        break;
                    }
                    return false;
            }
            return true;
        }

        private static void AddCustomHttpHeaders(IPluginHttpUtilClient client, HttpRequest request, HttpWebRequest webRequest)
        {
            foreach (var kv in request.CustomHeaders)
            {
                try
                {
                    if (!ApplyRestrictedHeader(client, kv.Key, kv.Value, webRequest))
                    {
                        webRequest.Headers.Add(kv.Key, kv.Value);
                    }
                }
                catch (Exception e)
                {
                    client.Log.Warn($"PluginWorkerHost: Custom header add exception. k:'{kv.Key}', v:'{kv.Value}'. Game:{client}. Exception Msg:{e.Message}", e);
                }
            }
        }

        private static void HttpRequestCallback(IPluginHttpUtilClient client, HttpRequest request, HttpRequestQueueResultCode result, AsyncHttpRequest httpRequest, object state)
        {

            var response = HiveHostGame.HttpResponseImpl.CreateHttpResponse(request, null, result, httpRequest, false);

            client.Log.Debug("Got HttpResponse - executing callback.");

            try
            {
                request.Callback(response, state);
            }
            catch (Exception ex)
            {
                client.Log.Error(ex);
                client.PluginReportError(ErrorCodes.AsyncCallbackException, ex, state);
            }
        }

        #endregion

    }
}
