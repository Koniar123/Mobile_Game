#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

// Dopisuje do AndroidManifest uprawnienia, których Unity samo nie doda:
//  - ACTIVITY_RECOGNITION: krokomierz na wyprawach (Android 10+),
//  - VIBRATE: delikatne wibracje przy akcjach w grze.
// Działa automatycznie przy każdym buildzie na Androida.
public class AndroidPermissions : IPostGenerateGradleAndroidProject
{
    const string AndroidNs = "http://schemas.android.com/apk/res/android";

    static readonly string[] Permissions =
    {
        "android.permission.ACTIVITY_RECOGNITION",
        "android.permission.VIBRATE",
    };

    public int callbackOrder => 100;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        if (!File.Exists(manifestPath))
        {
            Debug.LogWarning("AndroidPermissions: manifest not found at " + manifestPath);
            return;
        }

        var doc = new XmlDocument();
        doc.Load(manifestPath);
        var manifest = doc.DocumentElement;
        if (manifest == null) return;

        bool changed = false;
        foreach (string permission in Permissions)
        {
            if (HasPermission(manifest, permission)) continue;
            var element = doc.CreateElement("uses-permission");
            var attribute = doc.CreateAttribute("android", "name", AndroidNs);
            attribute.Value = permission;
            element.Attributes.Append(attribute);
            manifest.PrependChild(element);
            changed = true;
        }
        if (changed) doc.Save(manifestPath);
    }

    static bool HasPermission(XmlElement manifest, string permission)
    {
        foreach (XmlNode node in manifest.ChildNodes)
        {
            if (node is XmlElement e && e.Name == "uses-permission" &&
                e.GetAttribute("name", AndroidNs) == permission)
                return true;
        }
        return false;
    }
}
#endif
