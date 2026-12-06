using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U10_TriviaQuizLogicTests {
[TestCase(false)] [TestCase(true)] public void MissingScreenDoesNotChangeAnswer(bool initial){var s=T.Raw("TriviaQuizScreen"); T.Set(s,"isAnswered",initial); T.Call(s,"OnAnswerSelected",T.Parse("QuizOptionData","{}"),0,T.Parse("QuizQuestionData","{}")); Assert.That(T.Get(s,"isAnswered"),Is.EqualTo(initial));}
}
