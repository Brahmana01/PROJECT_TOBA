using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U03_DataModelsTests {
[TestCase("{\"id\":7}",7)] [TestCase("{\"data\":{\"id\":9}}",9)] [TestCase("{}",0)] public void AuthId(string json,int expected) => Assert.That(T.Call(T.Parse("AuthResponse",json),"GetValidID"),Is.EqualTo(expected));
[TestCase("{}","Pemain")] [TestCase("{\"name\":\"Ari\"}","Ari")] public void AuthName(string json,string expected) => Assert.That(T.Call(T.Parse("AuthResponse",json),"GetValidName"),Is.EqualTo(expected));
}
