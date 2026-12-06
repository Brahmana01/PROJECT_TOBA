using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U18_OfflineCacheQueueTests {
[Test] public void CacheRoundTrip(){const int id=1987654321; T.WithPrefs(new[]{"cache_loc_"+id,"cache_loc_"+id+"_t"},()=>{T.Static("CacheManager","CacheLocationQuiz",id,"{}"); Assert.That(T.Static("CacheManager","GetCachedLocationQuiz",id),Is.EqualTo("{}")); T.Static("CacheManager","ClearLocationQuizCache",id); Assert.That(T.Static("CacheManager","GetCachedLocationQuiz",id),Is.Null);});}
[Test] public void EmptyEndpointRejected()=>Assert.That(T.Static("MainApp","QueueOfflineSubmission","","{}"),Is.False);
[Test] public void EmptyPayloadRejected()=>Assert.That(T.Static("MainApp","QueueOfflineSubmission","/locations/submit",""),Is.False);
}
