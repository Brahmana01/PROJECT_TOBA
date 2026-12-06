using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U08_JelajahQuizLogicTests {
[TestCase(false)] [TestCase(true)] public void MissingScreenDoesNotChangeAnswer(bool initial){var s=T.Raw("QuizScreen"); T.Set(s,"isAnswered",initial); T.Call(s,"OnAnswerSelected",T.Parse("QuizOptionData","{}"),0,T.Parse("QuizQuestionData","{}")); Assert.That(T.Get(s,"isAnswered"),Is.EqualTo(initial));}
}
