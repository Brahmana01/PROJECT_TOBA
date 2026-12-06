using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U01_ApplicationInitializationTests {
[Test] public void MissingCanvasRejected() { var go=new GameObject("test"); go.SetActive(false); try { var app=go.AddComponent(T.TypeOf("MainApp")); UnityEngine.TestTools.LogAssert.Expect(LogType.Error,"[MainApp] MainCanvas gagal dibuat."); Assert.That(T.Call(app,"ValidateStartup"),Is.False); } finally { UnityEngine.Object.DestroyImmediate(go); } }
}
