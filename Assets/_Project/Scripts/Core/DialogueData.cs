using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DialogueLine
{
    [TextArea(2, 4)]
    public string text;
}

[CreateAssetMenu(menuName = "BipRPG/Dialogue")]
public class DialogueData : ScriptableObject
{
    [Header("Diálogo")]
    public string speakerName = "Arcano Lumen";
    public List<DialogueLine> lines = new List<DialogueLine>();
    public bool unlocksLightPulse;
}
