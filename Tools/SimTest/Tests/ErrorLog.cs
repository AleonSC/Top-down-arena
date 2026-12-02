using System.Linq;
using Arena;

// The F1 dock's error log (Core/ErrorLog.cs, Game/ErrorLogUi.cs): repeats fold, the newest are kept, counts and text.
static partial class Program
{
    static void ErrorLogTest()
    {
        ErrorLog.Clear();
        ErrorLog.Add(ErrorLog.Kind.Error, "boom", "at A", 1f);
        ErrorLog.Add(ErrorLog.Kind.Warning, "careful", "", 2f);
        ErrorLog.Add(ErrorLog.Kind.Error, "boom", "at A", 5f);
        ErrorLog.Add(ErrorLog.Kind.Exception, "NullReferenceException", "at B", 6f);
        var errs = ErrorLog.Snapshot(false);
        Check(errs.Count == 2 && errs[0].Kind == ErrorLog.Kind.Exception, "warnings left out, newest first");
        var boom = errs.First(e => e.Message == "boom");
        Check(boom.Count == 2 && boom.First == 1f && boom.Last == 5f, "the same error folds into one entry with a count");
        Check(ErrorLog.Snapshot(true).Count == 3, "warnings shown when asked");
        Check(ErrorLog.Errors == 3 && ErrorLog.Warnings == 1 && ErrorLog.Unseen == 3, "counts: errors " + ErrorLog.Errors + ", warnings " + ErrorLog.Warnings + ", unseen " + ErrorLog.Unseen);
        ErrorLog.MarkSeen();
        Check(ErrorLog.Unseen == 0, "seen clears the key's red");
        ErrorLog.Add(ErrorLog.Kind.Warning, "careful", "", 7f);
        Check(ErrorLog.Unseen == 0, "a warning doesn't turn the key red");
        string text = ErrorLog.Text(errs);
        Check(text.Contains("[ERROR] x2") && text.Contains("at B") && text.Contains("[EXCEPTION]"), "the copied text has kind, count and stack");
        for (int i = 0; i < ErrorLog.Kept + 20; i++)
            ErrorLog.Add(ErrorLog.Kind.Error, "e" + i, "", i);
        var all = ErrorLog.Snapshot(true);
        Check(all.Count == ErrorLog.Kept && all[0].Message == "e" + (ErrorLog.Kept + 19), "only the newest " + ErrorLog.Kept + " kept");
        ErrorLog.Clear();
        Check(ErrorLog.Snapshot(true).Count == 0 && ErrorLog.Errors == 0, "clear empties it");
    }
}
