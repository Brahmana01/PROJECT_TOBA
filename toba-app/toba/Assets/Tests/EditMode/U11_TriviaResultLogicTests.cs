using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U11_TriviaResultLogicTests {
[TestCase(0,0,0)] [TestCase(10,10,3)] [TestCase(8,10,2)] [TestCase(6,10,1)] [TestCase(5,10,0)] public void Stars(int correct,int total,int expected){var s=T.Raw("TriviaResultScreen"); T.Set(s,"correctCount",correct); T.Set(s,"totalQuestions",total); Assert.That(T.Call(s,"CalculateStars"),Is.EqualTo(expected));}
}
