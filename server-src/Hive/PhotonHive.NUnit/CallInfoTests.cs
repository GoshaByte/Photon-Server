using System;
using System.Collections;
using System.Collections.Generic;

using NUnit.Framework;
using Photon.Hive.Operations;
using Photon.Hive.Plugin;
using Photon.SocketServer;

namespace Photon.Hive.Tests
{
    [TestFixture]
    public class CallInfoTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DeferredCallCheckBeforeJoinTest(int @case)
        {
            var opRequest = new OperationRequest
            {
                OperationCode = (byte)OperationCode.Join,

                Parameters = new Dictionary<byte, object>
                {
                    {(byte)ParameterKey.GameId, "test"}
                }
            };

            var request = new JoinGameRequest(Protocol.GpBinaryV18, opRequest, "Player1");
            var callCounter = new CallCounter();
            var callEnv = new CallEnv(null, "test");

            BeforeJoinGameCallInfo call = new BeforeJoinGameCallInfo(callCounter, callEnv);

            call.Request = request;
            call.Handler = () => true;

            call.Defer();

            Assert.That(callCounter.HasLostDeferredCalls, Is.True);

            Assert.That(callCounter.GetListOfLostDeferredCalls(), Does.StartWith(nameof(BeforeJoinGameCallInfo)));

            switch (@case)
            {
                case 0:
                    call.Continue();
                    break;
                case 1:
                    call.Fail();
                    break;
                case 2:
                    call.Cancel();
                    break;
                default:
                    throw new NotImplementedException($"this case is not handled {@case}");
            }

            Assert.That(callCounter.HasLostDeferredCalls, Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DeferredCallCheckBeforeSetPropertiesTest(int @case)
        {
            var opRequest = new OperationRequest
            {
                OperationCode = (byte)OperationCode.SetProperties,

                Parameters = new Dictionary<byte, object>
                {
                    {(byte)ParameterKey.Properties, new Hashtable()}
                }
            };

            var request = new SetPropertiesRequest(Protocol.GpBinaryV18, opRequest);
            var callCounter = new CallCounter();
            var callEnv = new CallEnv(null, "test");

            BeforeSetPropertiesCallInfo call = new BeforeSetPropertiesCallInfo(callCounter, callEnv);

            call.Request = request;
            call.Handler = () => true;

            call.Defer();

            Assert.That(callCounter.HasLostDeferredCalls, Is.True);

            Assert.That(callCounter.GetListOfLostDeferredCalls(), Does.StartWith(nameof(BeforeSetPropertiesCallInfo)));

            switch (@case)
            {
                case 0:
                    call.Continue();
                    break;
                case 1:
                    call.Fail();
                    break;
                case 2:
                    call.Cancel();
                    break;
                default:
                    throw new NotImplementedException($"this case is not handled {@case}");
            }

            Assert.That(callCounter.HasLostDeferredCalls, Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void DeferredCallCheckRaiseEventTest(int @case)
        {
            var opRequest = new OperationRequest
            {
                OperationCode = (byte)OperationCode.RaiseEvent,

                Parameters = new Dictionary<byte, object>
                {
                    {(byte)ParameterKey.Code, (byte)9}
                }
            };

            var request = new RaiseEventRequest(Protocol.GpBinaryV18, opRequest);
            var callCounter = new CallCounter();
            var callEnv = new CallEnv(null, "test");

            RaiseEventCallInfo call = new RaiseEventCallInfo(callCounter, callEnv);

            call.Request = request;
            call.Handler = () => true;

            call.Defer();

            Assert.That(callCounter.HasLostDeferredCalls, Is.True);

            Assert.That(callCounter.GetListOfLostDeferredCalls(), Does.StartWith(nameof(RaiseEventCallInfo)));

            switch (@case)
            {
                case 0:
                    call.Continue();
                    break;
                case 1:
                    call.Fail();
                    break;
                case 2:
                    call.Cancel();
                    break;
                default:
                    throw new NotImplementedException($"this case is not handled {@case}");
            }

            Assert.That(callCounter.HasLostDeferredCalls, Is.False);
        }
    }
}
