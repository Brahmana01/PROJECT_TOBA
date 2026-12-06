using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U16_AchievementDisplayTests {
[Test] public void Claimed() => T.Field("PlayerAchievementData","{\"claimed\":true}","claimed",true);
[Test] public void Unclaimed() => T.Field("PlayerAchievementData","{\"claimed\":false}","claimed",false);
[Test] public void NestedAchievement(){var o=T.Parse("PlayerAchievementData","{\"achievement\":{\"name\":\"A\"}}"); Assert.That(T.Get(T.Get(o,"achievement"),"name"),Is.EqualTo("A"));}
}
