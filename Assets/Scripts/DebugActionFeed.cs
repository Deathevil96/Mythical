using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// On-screen scrolling feed of recent player actions — proof-of-life for every
/// input without needing to watch the Console. Any script calls
/// DebugActionFeed.Log("...") from anywhere; this is the only place that
/// touches the feed's UI Text.
///
/// SETUP: One instance in the scene (on the HUD Canvas), feedText assigned.
/// </summary>
public class DebugActionFeed : MonoBehaviour
{
    public static DebugActionFeed Instance { get; private set; }

    [SerializeField] private Text feedText;
    [SerializeField] private int  maxLines = 8;

    private readonly List<string> lines = new List<string>();

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Append a line to the on-screen feed. Safe to call even if no feed exists in the scene.</summary>
    public static void Log(string message)
    {
        if (Instance == null) return;
        Instance.AddLine(message);
    }

    private void AddLine(string message)
    {
        lines.Add($"[{Time.time:0.00}] {message}");
        if (lines.Count > maxLines) lines.RemoveAt(0);
        if (feedText != null) feedText.text = string.Join("\n", lines);
    }
}
