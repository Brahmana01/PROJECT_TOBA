using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U14_WeeklyChallengeLogicTests {
[Test] public void MatchingPayload() {var o=T.Parse("MatchingSubmissionData","{\"pairs\":[{}]}"); Assert.That(((IList)T.Get(o,"pairs")).Count,Is.EqualTo(1));}
[Test] public void GuessImagePayload() {var o=T.Parse("ChallengeGuessImageSubmission","{\"answers\":[{}]}"); Assert.That(((IList)T.Get(o,"answers")).Count,Is.EqualTo(1));}
[Test] public void WordArrangePayload() {var o=T.Parse("ChallengeWordArrangeSubmission","{\"answers\":[{}]}"); Assert.That(((IList)T.Get(o,"answers")).Count,Is.EqualTo(1));}
[Test] public void MemoryCardPayload() {var o=T.Parse("ChallengeMemoryCardSubmission","{\"matches\":[{}]}"); Assert.That(((IList)T.Get(o,"matches")).Count,Is.EqualTo(1));}
[Test] public void OrderPayload() {var o=T.Parse("ChallengeOrderSubmission","{\"ordered_items\":[\"A\"]}"); Assert.That(((IList)T.Get(o,"ordered_items")).Count,Is.EqualTo(1));}
[Test] public void CategorizePayload() {var o=T.Parse("ChallengeCategorizeSubmission","{\"assignments\":[{}]}"); Assert.That(((IList)T.Get(o,"assignments")).Count,Is.EqualTo(1));}
}
