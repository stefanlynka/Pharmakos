using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The statue that stands for each god in the devotion area (Resources/Content/GodStatues). Statue prefabs are one unit
/// tall, stand on their own origin and face -Z, towards the camera; size and place them here, not in code.
/// </summary>
[CreateAssetMenu(menuName = "Hecatomb/God Statues")]
public class GodStatues : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("The god's name as Ritual.God gives it: the ritual's class name without Minor or Major.")]
        public string God;
        [Tooltip("What's painted on the shrine's step.")]
        public string Title;
        public GameObject Statue;
        [Tooltip("Height in the area's units.")]
        public float Height = 17f;
        public Vector3 Offset;
        [Tooltip("Degrees round the upright axis.")]
        public float Turn;
    }

    public List<Entry> Statues = new List<Entry>();

    public Entry For(string god) => Statues.Find(entry => entry.God == god);
}
