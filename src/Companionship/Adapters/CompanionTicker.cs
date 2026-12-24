using System;
using System.Collections.Generic;
using UnityEngine;

namespace Companionship.Adapters;

/// <summary>
/// The Unity object that hands frames to the session. It runs every frame because keys and the page's messages have
/// no event the mod can hook: Unity only answers when asked, and the messages wait in a queue the web view's thread
/// fills. While nothing happens, each frame is a few cheap checks. Each distinct failure is logged once, never rethrown
/// into the game; a failure that repeats every frame would otherwise flood the log.
/// </summary>
public sealed class CompanionTicker : MonoBehaviour
{
    private const int MaxReportedFailures = 20;

    internal static CompanionSession? Session;
    internal static Action<string> Log = _ => { };
    private static readonly HashSet<string> ReportedFailures = new();

    public CompanionTicker(IntPtr pointer) : base(pointer)
    {
    }

    private void Update()
    {
        try
        {
            Session?.Update();
        }
        catch (Exception ex)
        {
            ReportFailure(ex);
        }
    }

    private static void ReportFailure(Exception ex)
    {
        if (ReportedFailures.Count >= MaxReportedFailures || !ReportedFailures.Add(ex.GetType().FullName + ": " + ex.Message)) return;

        Log("update failed (each distinct failure reported once): " + ex);

        if (ReportedFailures.Count == MaxReportedFailures) Log($"{MaxReportedFailures} distinct update failures reported; further ones are not logged");
    }
}
