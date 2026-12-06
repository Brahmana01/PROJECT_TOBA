using NUnit.Framework;
using UnityEngine;
using System;
using System.Collections;
public class U15_PlayerProgressDisplayTests {
[Test] public void XP() => T.Field("ProfileResponse","{\"xp\":120}","xp",120);
[Test] public void Level() => T.Field("ProfileResponse","{\"level\":3}","level",3);
[Test] public void Stars() => T.Field("ProfileResponse","{\"stars\":5}","stars",5);
[Test] public void Title() => T.Field("ProfileResponse","{\"title_name\":\"Pemula\"}","title_name","Pemula");
}
