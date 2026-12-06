using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U04_APIResponseHandlingTests {
[TestCase("{\"message\":\" gagal \"}","gagal")] [TestCase("{}",null)] [TestCase("invalid",null)] [TestCase("",null)] public void ErrorMessage(string json,string expected) { var go=new GameObject("test"); go.SetActive(false); try {var api=go.AddComponent(T.TypeOf("APIManager")); Assert.That(T.Call(api,"ExtractServerMessage",json),Is.EqualTo(expected));} finally {UnityEngine.Object.DestroyImmediate(go);} }
}
