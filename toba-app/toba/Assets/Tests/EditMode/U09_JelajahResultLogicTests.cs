using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U09_JelajahResultLogicTests {
[TestCase(0,0,0)] [TestCase(10,10,3)] [TestCase(6,10,2)] [TestCase(4,10,1)] [TestCase(3,10,0)] public void Stars(int correct,int total,int expected){var s=T.Raw("QuizResultScreen"); T.Set(s,"correctCount",correct); T.Set(s,"totalQuestions",total); Assert.That(T.Call(s,"CalculateStars"),Is.EqualTo(expected));}
}
