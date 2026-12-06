using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U13_BattleWebSocketMessageParserTests {
[TestCase("START")] [TestCase("DISCONNECT")] [TestCase("ANSWER")] [TestCase("SCORE_UPDATE")] [TestCase("FINISH")] public void EnvelopeType(string type)=>T.Field("WSMessageData","{\"type\":\""+type+"\"}","type",type);
[Test] public void MissingType()=>T.Field("WSMessageData","{}","type",null);
}
