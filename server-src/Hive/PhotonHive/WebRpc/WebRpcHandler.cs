// --------------------------------------------------------------------------------------------------------------------
// <copyright file="WebRpcHandler.cs" company="Exit Games GmbH">
//   Copyright (c) Exit Games GmbH.  All rights reserved.
// </copyright>
// <summary>
//   Defines the RpcHandler type.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Text;

using ExitGames.Logging;

using Photon.Common;
using Photon.Hive.Operations;
using Photon.Hive.Plugin;
using Photon.SocketServer;
using Photon.SocketServer.Diagnostics;
using Photon.SocketServer.Net;
using Newtonsoft.Json;

using SendParameters = Photon.SocketServer.SendParameters;

#if NETSTANDARD2_0 || NETCOREAPP
#else
using System.Web.Script.Serialization;
#endif

namespace Photon.Hive.WebRpc
{
    public interface IRpcHandlerAppCounters
    {
        void IncrementWebHooksHttpSuccessCount();

        void IncrementWebHooksHttpErrorsCount();

        void IncrementWebHooksHttpTimeoutCount();

        void IncrementWebHooksQueueSuccessCount();

        void IncrementWebHooksQueueErrorsCount();

        void IncrementWebHooksHttpRequestExecTime(uint milliseconds);
    }

    public class WebRpcHandler:  IHttpRequestQueueCounters
    {
        #region Fields

        private static readonly ILogger Log = LogManager.GetCurrentClassLogger();

        private readonly HttpRequestQueue httpRequestQueue;

        private readonly Dictionary<string, object> environment;

        private readonly string baseUrl;

        private static readonly IHttpQueueCountersInstance _Total = HttpQueuePerformanceCounters.GetInstance("_Total");

        private static readonly IHttpQueueCountersInstance countersInstance =
            HttpQueuePerformanceCounters.GetInstance(ApplicationBase.Instance.PhotonInstanceName + "_rpc");

        private static readonly IRpcHandlerAppCounters nullAppCounters = new NullAppCounters();
        private readonly IRpcHandlerAppCounters rpcAppCounters;
        private readonly int httpRequestTimeout;

        #endregion//Fields

        public WebRpcHandler(string baseUrl, Dictionary<string, object> environment, HttpRequestQueue queue, 
            int httpQueueRequestTimeout, IRpcHandlerAppCounters rpcAppCounters = null)
        {
            this.rpcAppCounters = rpcAppCounters ?? nullAppCounters;
            this.baseUrl = baseUrl;
            this.environment = environment;

            this.httpRequestQueue = queue;
            this.httpRequestQueue.SetCounters(this);
            this.httpRequestTimeout = httpQueueRequestTimeout;
        }

        #region Public Methods

        public bool HandleCall(PeerBase peer, string userId, OperationRequest request, object authResultsSecure, SendParameters sp)
        {
            var rpcRequest = new WebRpcRequest(peer.Protocol, request);
            if (!rpcRequest.IsValid)
            {
                var msg = $"Invalid WebRpc request format: {rpcRequest.GetErrorMessage()}";
                Log.Error(msg);
                this.SendErrorResponse(peer, request.OperationCode, sp, (short)ErrorCode.OperationInvalid, msg);
                return false;
            }

            try
            {
                var data = this.SerializeRequest(rpcRequest, userId, authResultsSecure);

                var uri = this.MakeRequestUri(rpcRequest);

                return this.SendHttpRequest(peer, uri, data, rpcRequest);
            }
            catch (Exception e)
            {
                var msg = $"Exception during WebRpc request handling. Exception Msg:{e.Message}";
                Log.Error(msg, e);
                this.SendErrorResponse(peer, request.OperationCode, sp, msg: msg);
            }

            return true;
        }
#endregion //Public Methods

        #region Private Methods

        private bool SendHttpRequest(PeerBase peer, string uri, string data, WebRpcRequest rpcRequest)
        {
            var binData = Encoding.UTF8.GetBytes(data);

            HttpRequestQueueCallback callback =
                (result, request, state) => this.HandleHttpResponse(peer, rpcRequest.OperationRequest.OperationCode, result, rpcRequest, request, uri);


            var webRequest = (HttpWebRequest)WebRequest.Create(uri);
            webRequest.Proxy = null;
            webRequest.Method = "POST";
            webRequest.ContentType = "application/json";
            webRequest.Accept = "application/json";
            webRequest.Timeout = this.httpRequestTimeout;

            if (Log.IsDebugEnabled)
            {
                Log.DebugFormat("WebRpc request {0}:{1}", uri, data);
            }

            this.httpRequestQueue.Enqueue(webRequest, binData, callback, null);

            return true;
        }

        private string MakeRequestUri(WebRpcRequest rpcRequest)
        {
            var urlbase = this.baseUrl;
            var urltail = string.Empty;

            if (this.baseUrl.Contains("?"))
            {
                var split = this.baseUrl.Split('?');
                if (split.Length > 1)
                {
                    urlbase = split[0];
                    urltail = split[1];
                }
            }

            var url = urlbase + "/" + rpcRequest.UriPath + (rpcRequest.UriPath.Contains("?") ? "&" : "?") + urltail;
            url = url.Replace("{AppId}", ((string)this.environment["AppId"]).Trim().Replace(" ", string.Empty));
            url = url.Replace("{AppVersion}", ((string)this.environment["AppVersion"]).Trim().Replace(" ", string.Empty));
            url = url.Replace("{Region}", ((string)this.environment["Region"]).Trim().Replace(" ", string.Empty));
            url = url.Replace("{Cloud}", ((string)this.environment["Cloud"]).Trim().Replace(" ", string.Empty));

            return url;
        }

        private string SerializeRequest(WebRpcRequest request, string userId, object authResultsSecure)
        {
            if (request.RpcParams != null && typeof(Dictionary<string, object>) == request.RpcParams.GetType())
            {
                var rpcParams = (Dictionary<string, object>)request.RpcParams;

                rpcParams["AppId"] = this.environment == null ? null : this.environment["AppId"];
                rpcParams["AppVersion"] = this.environment == null ? null : this.environment["AppVersion"];
                rpcParams["Region"] = this.environment == null ? null : this.environment["Region"];
                rpcParams["UserId"] = userId;
                if (WebFlags.ShouldSendAuthCookie(request.WebFlags))
                {
                    rpcParams["AuthCookie"] = authResultsSecure;
                }

                return JsonConvert.SerializeObject(rpcParams);
            }
            else
            {
                var rpcParams = new Dictionary<string, object>();

                rpcParams["AppId"] = this.environment == null ? null : this.environment["AppId"];
                rpcParams["AppVersion"] = this.environment == null ? null : this.environment["AppVersion"];
                rpcParams["Region"] = this.environment == null ? null : this.environment["Region"];
                rpcParams["UserId"] = userId;
                if (WebFlags.ShouldSendAuthCookie(request.WebFlags))
                {
                    rpcParams["AuthCookie"] = authResultsSecure;
                }
                if (request.RpcParams != null)
                {
                    rpcParams["RpcParams"] = request.RpcParams;
                }

                return JsonConvert.SerializeObject(rpcParams);
            }
        }

        private void SendErrorResponse(PeerBase peer, byte opCode, SendParameters sp, short retCode = (short)ErrorCode.ExternalHttpCallFailed, string msg = "", Dictionary<byte, object> parameters = null)
        {
            var response = new OperationResponse(opCode)
                               {
                                   DebugMessage = msg,
                                   ReturnCode = retCode,
                                   Parameters = parameters
                               };

            peer.SendOperationResponse(response, sp);
        }

        private void HandleHttpResponse(PeerBase peer, byte operationCode, HttpRequestQueueResultCode result, WebRpcRequest rpcRequest, AsyncHttpRequest request, string requestUri)
        {
            if (result == HttpRequestQueueResultCode.Success)
            {
                this.HandleSuccessHttpResponse(peer, operationCode, rpcRequest, request);
            }
            else
            {
                this.HandleErrorHttpResponse(peer, operationCode, result, request, requestUri);
            }
        }

        private void HandleErrorHttpResponse(PeerBase peer, byte operationCode, HttpRequestQueueResultCode result, AsyncHttpRequest request, string requestUri)
        {
            string msg; 
            if (request != null)
            {
                msg = string.Format(
                "WebRpc request to address '{0}' failed. HttpQueueResult:{3}, WebStatus:{1}, Exception :{2}",
                requestUri,
                request.WebStatus,
                request.Exception == null ? "(null)" : request.Exception.Message, result);
            }
            else
            {
                msg = $"WebRpc request to address '{requestUri}' failed. HttpQueueResult:{result}";
            }

            this.SendErrorResponse(peer, operationCode, new SendParameters(), msg: msg);

            if (result == HttpRequestQueueResultCode.QueueFull)
            {
                Log.Debug(msg);
            }
            else
            {
                // TODO use client bug logger
                Log.Debug(msg, request != null ? request.Exception : null);
            }
        }

        private static readonly char[] trimBomAndZeroWidth = { '\uFEFF', '\u200B' };
#if NETSTANDARD2_0 || NETCOREAPP

        /// <summary>
        /// class that helps to get almost same result as JavaScriptSerializer produces
        /// </summary>
        public class JavaScriptJsonConverter : JsonConverter
        {
            public override bool CanConvert(Type objectType)
            {
                if (objectType == typeof(object))
                {
                    return true;
                }
                return false;
            }

            public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
            {
                if (objectType == typeof(object))
                {
                    switch (reader.TokenType)
                    {
                        case JsonToken.StartObject:
                            return serializer.Deserialize(reader, typeof(Dictionary<string, object>));
                        default:
                            return serializer.Deserialize(reader, reader.ValueType);
                    }
                }

                throw new NotSupportedException($"Type {objectType} unexpected.");
            }

            public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
            {
                throw new NotImplementedException();
            }
        }

        private static readonly JsonSerializerSettings jsonParserSettings = new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None,
            Converters = { new JavaScriptJsonConverter()}
        };
#endif
        private void HandleSuccessHttpResponse(PeerBase peer, byte operationCode, WebRpcRequest rpcRequest, AsyncHttpRequest request)
        {
            var responseAsText = string.Empty;
            try
            {
                responseAsText = Encoding.UTF8.GetString(request.Response).Trim(trimBomAndZeroWidth);
                if (string.IsNullOrEmpty(responseAsText))
                {
                    var msg = $"WebRpc response for request to address {request.WebRequest.RequestUri} is empty";
                    if (Log.IsDebugEnabled)
                    {
                        Log.DebugFormat(msg);
                    }

                    this.SendErrorResponse(peer, operationCode, new SendParameters(), msg: msg);
                    return;
                }
                WebRpcResponse rpcResponse;
                try
                {
#if NETSTANDARD2_0 || NETCOREAPP
                    // I set none to behave as JavaScriptSerializer and to not break existing user functionality
                    rpcResponse = JsonConvert.DeserializeObject<WebRpcResponse>(responseAsText, jsonParserSettings);
#else
                    //TODO: JavaScriptSerializer vs. JsonConvert
                    var serializer = new JavaScriptSerializer();
                    rpcResponse = serializer.Deserialize<WebRpcResponse>(responseAsText);
#endif
                }
                catch (Exception ex)
                {
                    // TODO use client bug logger
                    if (Log.IsDebugEnabled)
                    {
                        Log.DebugFormat("WebRpc failed to deserialize response. Uri={0} response={1} error={2}",
                            request.WebRequest.RequestUri, responseAsText, ex.Message);
                    }

                    var msg =
                        $"WebRpc failed to deserialize response. Uri={request.WebRequest.RequestUri} response={responseAsText.Substring(0, Math.Min(200, responseAsText.Length))} error={ex.Message}";

                    this.SendErrorResponse(peer, operationCode, new SendParameters(), msg: msg);
                    return;
                }

                if (rpcResponse == null)
                {
                    // TODO use client bug logger
                    if (Log.IsDebugEnabled)
                    {
                        Log.DebugFormat("WebRpc response for request to address {0} has wrong format: {1}",
                            request.WebRequest.RequestUri, responseAsText);
                    }

                    var msg =
                        $"WebRpc response for request to address {request.WebRequest.RequestUri} has wrong format: {responseAsText.Substring(0, Math.Min(200, responseAsText.Length))}";

                    this.SendErrorResponse(peer, operationCode, new SendParameters(), msg: msg);
                    return;
                }

                var data = rpcResponse.Data as IEnumerable;
                var hasData = data != null && data.GetEnumerator().MoveNext();
                if (Log.IsDebugEnabled)
                {
                    Log.DebugFormat("WebRpc response {0} for request to address {1}: {2}", rpcResponse, request.WebRequest.RequestUri, responseAsText);
                }

                var path = rpcRequest.UriPath.Contains("?") ? rpcRequest.UriPath.Substring(0, rpcRequest.UriPath.IndexOf("?")) : rpcRequest.UriPath;
                var response = new OperationResponse
                {
                    OperationCode = operationCode,
                    ReturnCode = 0,
                    DebugMessage = hasData ? JsonConvert.SerializeObject(rpcResponse.Data) : "",
                    Parameters = 
                        hasData 
                        ?
                        new Dictionary<byte, object>
                            {
                                { (byte)ParameterKey.RpcCallRetCode, rpcResponse.ResultCode },
                                { (byte)ParameterKey.RpcCallRetMessage, rpcResponse.Message },
                                { (byte)ParameterKey.UriPath, path },
                                { (byte)ParameterKey.RpcCallParams, rpcResponse.Data },
                            }
                        :
                        new Dictionary<byte, object>
                            {
                                { (byte)ParameterKey.RpcCallRetCode, rpcResponse.ResultCode },
                                { (byte)ParameterKey.RpcCallRetMessage, rpcResponse.Message },
                                { (byte)ParameterKey.UriPath, path },
                            }
                };

                peer.SendOperationResponse(response, new SendParameters());
            }
            catch (Exception e)
            {
                var msg = $"Handling of successful response failed with exception. look for data in server side logs. Exception Msg:{e.Message}";
                this.SendErrorResponse(peer, operationCode, new SendParameters(), msg: msg);

                Log.Error(msg, e);
                Log.InfoFormat("Data caused WebRpc exception: {0}", responseAsText);
            }
        }
        #endregion//Private methods

        #region Counter methods

        public void HttpQueueRequestsIncrement()
        {
            _Total.IncrementQueueRequests();
            countersInstance.IncrementQueueRequests();
        }

        public void HttpQueueResponsesIncrement()
        {
            _Total.IncrementQueueResponses();
            countersInstance.IncrementQueueResponses();
        }

        public void HttpQueueSuccessIncrement()
        {
            _Total.IncrementQueueSuccesses();
            countersInstance.IncrementQueueSuccesses();
            this.rpcAppCounters.IncrementWebHooksQueueSuccessCount();
        }

        public void HttpQueueTimeoutIncrement()
        {
            _Total.IncrementQueueQueueTimeouts();
            countersInstance.IncrementQueueQueueTimeouts();
        }

        public void HttpQueueErrorsIncrement()
        {
            _Total.IncrementQueueErrors();
            countersInstance.IncrementQueueErrors();
            this.rpcAppCounters.IncrementWebHooksQueueErrorsCount();
        }

        public void HttpQueueOfflineResponsesIncrement()
        {
            _Total.IncrementQueueOfflineResponses();
            countersInstance.IncrementQueueOfflineResponses();
        }

        public void HttpQueueConcurrentRequestsIncrement()
        {
            _Total.IncrementQueueConcurrentRequests();
            countersInstance.IncrementQueueConcurrentRequests();
        }

        public void HttpQueueConcurrentRequestsDecrement()
        {
            _Total.DecrementQueueConcurrentRequests();
            countersInstance.DecrementQueueConcurrentRequests();
        }

        public void HttpQueueQueuedRequestsIncrement()
        {
            _Total.IncrementQueueQueuedRequests();
            countersInstance.IncrementQueueQueuedRequests();
        }

        public void HttpQueueQueuedRequestsDecrement()
        {
            _Total.DecrementQueueQueuedRequests();
            countersInstance.DecrementQueueQueuedRequests();
        }

        public void HttpRequestExecuteTimeIncrement(long ticks)
        {
            _Total.IncrementHttpRequestExecutionTime(ticks);
            countersInstance.IncrementHttpRequestExecutionTime(ticks);
            this.rpcAppCounters.IncrementWebHooksHttpRequestExecTime((uint) (ticks/Stopwatch.Frequency) * 1000);
        }

        public void HttpQueueOnlineQueueCounterIncrement()
        {
            _Total.IncrementQueueOnlineQueue();
            countersInstance.IncrementQueueOnlineQueue();
        }

        public void HttpQueueOnlineQueueCounterDecrement()
        {
            _Total.DecrementQueueOnlineQueue();
            countersInstance.DecrementQueueOnlineQueue();
        }

        public void HttpQueueBackedoffRequestsIncrement()
        {
            _Total.IncrementBackedOffRequests();
            countersInstance.IncrementBackedOffRequests();
        }

        public void HttpQueueBackedoffRequestsDecrement()
        {
            _Total.DecrementBackedOffRequests();
            countersInstance.DecrementBackedOffRequests();
        }

        public void HttpRequestIncrement()
        {
            _Total.IncrementHttpRequests();
            countersInstance.IncrementHttpRequests();
        }

        public void HttpResponseIncrement()
        {
            _Total.IncrementHttpResponses();
            countersInstance.IncrementHttpResponses();
        }

        public void HttpSuccessIncrement()
        {
            _Total.IncrementHttpSuccesses();
            countersInstance.IncrementHttpSuccesses();
            this.rpcAppCounters.IncrementWebHooksHttpSuccessCount();
        }

        public void HttpTimeoutIncrement()
        {
            _Total.IncrementHttpRequestTimeouts();
            countersInstance.IncrementHttpRequestTimeouts();
            this.rpcAppCounters.IncrementWebHooksHttpTimeoutCount();
        }

        public void HttpErrorsIncrement()
        {
            _Total.IncrementHttpErrors();
            countersInstance.IncrementHttpErrors();
            this.rpcAppCounters.IncrementWebHooksHttpErrorsCount();
        }

        private class NullAppCounters : IRpcHandlerAppCounters
        {
            public void IncrementWebHooksHttpSuccessCount()
            {
            }

            public void IncrementWebHooksHttpErrorsCount()
            {
            }

            public void IncrementWebHooksHttpTimeoutCount()
            {
            }

            public void IncrementWebHooksQueueSuccessCount()
            {
            }

            public void IncrementWebHooksQueueErrorsCount()
            {
            }

            public void IncrementWebHooksHttpRequestExecTime(uint milliseconds)
            {
            }
        }

        #endregion
    }
}
