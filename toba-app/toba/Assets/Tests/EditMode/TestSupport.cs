using System;
using System.Reflection;
using System.Runtime.Serialization;
using UnityEngine;
using NUnit.Framework;
using System.Collections;
internal static class T {
 const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
 public static Type TypeOf(string n) { foreach(var a in AppDomain.CurrentDomain.GetAssemblies()) { var t=a.GetType(n); if(t!=null)return t; } throw new Exception("Missing game type: "+n); }
 public static object Raw(string n) => FormatterServices.GetUninitializedObject(TypeOf(n));
 public static object Parse(string n,string json) => JsonUtility.FromJson(json,TypeOf(n));
 public static object Get(object o,string n) => o.GetType().GetField(n,F).GetValue(o);
 public static void Set(object o,string n,object v) => o.GetType().GetField(n,F).SetValue(o,v);
 public static object Call(object o,string n,params object[] args) => o.GetType().GetMethod(n,F).Invoke(o,args);
 public static object Static(string t,string n,params object[] args) => TypeOf(t).GetMethod(n,F).Invoke(null,args);
 public static void Field(string t,string json,string field,object expected) => Assert.That(Get(Parse(t,json),field),Is.EqualTo(expected));
 public static void WithPrefs(string[] keys,Action action) { var vals=new string[keys.Length]; var exists=new bool[keys.Length]; for(int i=0;i<keys.Length;i++){exists[i]=PlayerPrefs.HasKey(keys[i]); vals[i]=PlayerPrefs.GetString(keys[i],"");} try {action();} finally {for(int i=0;i<keys.Length;i++){if(exists[i])PlayerPrefs.SetString(keys[i],vals[i]);else PlayerPrefs.DeleteKey(keys[i]);} PlayerPrefs.Save();} }
}
