using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U17_GalleryDisplayTests {
[Test] public void Owned() => T.Field("PlayerGalleryCardData","{\"is_owned\":true}","is_owned",true);
[Test] public void Locked() => T.Field("PlayerGalleryCardData","{\"is_owned\":false}","is_owned",false);
[Test] public void NestedCard(){var o=T.Parse("PlayerGalleryCardData","{\"card\":{\"title\":\"Ulos\"}}"); Assert.That(T.Get(T.Get(o,"card"),"title"),Is.EqualTo("Ulos"));}
}
