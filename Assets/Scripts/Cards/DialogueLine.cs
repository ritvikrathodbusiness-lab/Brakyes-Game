using System;
using UnityEngine;

/// <summary>A single line of dialogue that a character can say.</summary>
[Serializable]
public class DialogueLine
{
    [TextArea] public string text;
}
