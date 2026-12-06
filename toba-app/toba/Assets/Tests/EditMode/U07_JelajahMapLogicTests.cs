using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U07_JelajahMapLogicTests {
[TestCase(1,0,true)] [TestCase(2,1,true)] [TestCase(3,2,false)] public void Unlock(int id,int index,bool expected){var map=T.Raw("MapScreen"); T.Set(map,"progressList",T.Get(T.Parse("PlayerProgressResponse","{\"progress\":[{\"location_id\":2,\"is_unlocked\":true}]}"),"progress")); Assert.That(T.Call(map,"IsUnlocked",id,index),Is.EqualTo(expected));}
[TestCase(2,true)] [TestCase(3,false)] public void Complete(int id,bool expected){var map=T.Raw("MapScreen"); T.Set(map,"progressList",T.Get(T.Parse("PlayerProgressResponse","{\"progress\":[{\"location_id\":2,\"is_completed\":true}]}"),"progress")); Assert.That(T.Call(map,"IsCompleted",id),Is.EqualTo(expected));}
}
