using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U02_ScreenNavigationTests {
[Test] public void NullScreenRejected() { var go=new GameObject("test"); go.SetActive(false); try { var m=go.AddComponent(T.TypeOf("ScreenManager")); UnityEngine.TestTools.LogAssert.Expect(LogType.Warning,"[ScreenManager] Screen baru null. Perpindahan dibatalkan."); T.Call(m,"ChangeScreen",new object[]{null}); Assert.That(T.Call(m,"IsCurrentScreen",new object[]{null}),Is.False); } finally { UnityEngine.Object.DestroyImmediate(go); } }
}
