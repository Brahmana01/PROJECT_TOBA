using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U05_PlayerAuthenticationUITests {
[TestCase("012345",true)] [TestCase("12345",false)] [TestCase("1234567",false)] [TestCase("12A456",false)] [TestCase("",false)] public void Pin(string pin,bool expected) { var r=T.Static("ValidationHelper","ValidatePin",pin); Assert.That(T.Get(r,"Item1"),Is.EqualTo(expected)); }
[Test] public void PinMismatch(){var r=T.Static("ValidationHelper","ValidatePinMatch","012345","012346"); Assert.That(T.Get(r,"Item1"),Is.False); Assert.That(T.Get(r,"Item2"),Is.EqualTo("Konfirmasi PIN tidak cocok."));}
[TestCase("A",false)] [TestCase("Ari",true)] [TestCase("Ari1",false)] public void Name(string name,bool expected)=>Assert.That(T.Get(T.Static("ValidationHelper","ValidateName",name),"Item1"),Is.EqualTo(expected));
}
