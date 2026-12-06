using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U06_CharacterSelectionTests {
[TestCase("{\"character_id\":1}",1,1)] [TestCase("{\"character_id\":2}",1,2)] [TestCase("{\"data\":{\"character_id\":2}}",1,2)] [TestCase("{}",2,2)] [TestCase("{}",99,1)] public void CharacterId(string json,int fallback,int expected)=>Assert.That(T.Call(T.Parse("AuthResponse",json),"GetValidCharacterID",fallback),Is.EqualTo(expected));
}
