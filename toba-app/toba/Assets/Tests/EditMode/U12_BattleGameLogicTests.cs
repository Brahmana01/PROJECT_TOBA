using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U12_BattleGameLogicTests {
[Test] public void HostScore() => T.Field("BattleRoomStatusResponse","{\"host_score\":25}","host_score",25);
[Test] public void GuestScore() => T.Field("BattleRoomStatusResponse","{\"guest_score\":15}","guest_score",15);
[Test] public void Winner() => T.Field("BattleRoomStatusResponse","{\"winner_id\":7}","winner_id",7);
[Test] public void MissingScreenRejectsAnswer(){var s=T.Raw("BattleQuizScreen"); T.Set(s,"pendingSelectedOptionID",-1); T.Call(s,"OnAnswerSelected",T.Parse("BattleOptionData","{}"),0,T.Parse("BattleQuestionData","{}")); Assert.That(T.Get(s,"pendingSelectedOptionID"),Is.EqualTo(-1));}
}
