using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Arena;

// The protocol guard (suite `protocol`): Golden/protocol.txt keeps Session.ProtocolVersion and a hash of every line in
// Core that writes or reads the wire, in order:
//   - straight to the stream: `w.Write(...)`, `r.ReadSingle()`, ...;
//   - a NetSync field (`s.Byte(ref n)`, `q.Vec(ref at)`, ...): any public NetSync method with a ref argument;
//   - a call to (or the signature of) a method that takes a NetSync, a BinaryWriter or a BinaryReader (`SyncLiveChain(s, p)`,
//     `WriteFogCells(w)`), so their order counts too; not the handlers of a whole message (`OnDodge`) or `Proto.End(w)`.
// The last two lists are read from the built code, so a new NetSync method or helper is covered by itself. With them go the
// lines that decide which of them run, and how deep each line is nested (Gates):
//   - the `if`, `else`, `case` and loop lines around them, and the early ways out before them (`if (!has) return;`);
//   - the value of each `const` those name (`k < Upgrades.SlotCount`, `bits & EnSigil`).
// Not what decides whether a whole message is sent or handled: that isn't its layout. And not followed: what a local or a
// property in a condition was worked out from, and the length of an array (`i < p.Hand.Length`), so bump for those yourself.
// The suite fails when:
//   - the wire lines changed but ProtocolVersion didn't: bump it (Docs/ProtocolHistory.md);
//   - ProtocolVersion has no line in Docs/ProtocolHistory.md;
//   - two builds with different ids or cards would get the same Session.IdsHash (it must cover every enum and card).
// New ids and cards need no bump: the ids are kept in name order (Tools/Ids/ids.py), so their numbers move, and
// Session.IdsHash, sent with Hello, tells builds with different ones apart. After a bump, or after a change that sends
// nothing new (a refactor, a save-only field), `PROTOCOL=update run.sh 1 1 protocol` rewrites the golden copy;
// `PROTOCOL=show` prints the hashed lines, to compare two versions when it isn't clear what changed.
static partial class Program
{
    const string ProtocolFile = "Golden/protocol.txt";
    const string CoreDir = "../../Assets/Scripts/Core";

    static readonly Regex WireLine = new Regex(@"\b(?!SaveStore\b)\w+\??\.(Write\(|Read(Byte|SByte|Single|Double|Boolean|String|Bytes|Char|Int16|UInt16|Int32|UInt32|Int64|UInt64)\()");

    // What takes a whole message: its order among the others isn't on the wire.
    static readonly Regex WholeMessage = new Regex(@"^(On|Handle)[A-Z]|^(End|Finish)$");

    const System.Reflection.BindingFlags AnyMember = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
        | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly;

    static IEnumerable<Type> CoreTypes() => typeof(NetSync).Assembly.GetTypes().Where(t => t.Namespace == typeof(NetSync).Namespace);

    // The lines that go through NetSync or a helper: a NetSync field (`s.Byte(ref n)`; the `ref` tells it from `rng.Int(4)`),
    // or a method that takes a NetSync, a writer or a reader: called, passed on (`SyncList(s, list, SyncCage)`) or declared.
    static Regex HelperLine()
    {
        var wire = new[] { typeof(NetSync), typeof(BinaryWriter), typeof(BinaryReader) };
        var fields = typeof(NetSync).GetMethods().Where(m => m.GetParameters().Any(a => a.ParameterType.IsByRef)).Select(m => m.Name);
        var helpers = CoreTypes().SelectMany(t => t.GetMethods(AnyMember))
            .Where(m => m.GetParameters().Any(a => wire.Contains(a.ParameterType)) && !m.Name.Contains("<") && !WholeMessage.IsMatch(m.Name))  // (`<`: a lambda's made-up name)
            // (a plain `Read` or `Write` is a common name: only with its class, `Difficulty.Read(r)`; WireLine has `x.Write(`)
            .Select(m => m.Name == "Read" || m.Name == "Write" ? m.DeclaringType.Name + @"\." + m.Name : m.Name);
        return new Regex(@"\.(" + string.Join("|", fields.Distinct()) + @")\(\s*(ref\b|$)|\b(" + string.Join("|", helpers.Distinct()) + @")\b");
    }

    static readonly Regex GateLine = new Regex(@"^(if|else|for|foreach|while|do|switch|case|default)\b"), LoopLine = new Regex(@"^(for|foreach|while|do)\b"),
        ExitLine = new Regex(@"\b(return|continue|break)\b"), TypeLine = new Regex(@"\b(?:class|struct|interface)\s+(\w+)");

    // One Core file's lines, nested by their indentation: Up is the line each one sits in (-1: none).
    sealed class WireFile
    {
        public string[] Text;  // without comments and the spaces around
        public int[] Up, Begun;  // Begun: the last line up to this one that starts a message (-1: none)
        readonly int[] indent;

        public WireFile(string[] raw, Regex begin)
        {
            int n = raw.Length;
            Text = new string[n]; Up = new int[n]; Begun = new int[n]; indent = new int[n];
            var open = new Stack<int>();
            for (int i = 0; i < n; i++)
            {
                string line = raw[i];
                int c = line.IndexOf("//", StringComparison.Ordinal);
                if (c >= 0) line = line.Substring(0, c);
                line = line.Replace("\t", "    ").TrimEnd();
                Text[i] = line.TrimStart();
                indent[i] = line.Length - Text[i].Length;
                Begun[i] = begin.IsMatch(Text[i]) ? i : i > 0 ? Begun[i - 1] : -1;
                Up[i] = -1;
                if (Text[i].Length == 0 || Text[i][0] == '#' || Text[i].All(ch => "{});".IndexOf(ch) >= 0)) continue;
                while (open.Count > 0 && indent[open.Peek()] >= indent[i]) open.Pop();
                if (open.Count > 0) Up[i] = open.Peek();
                open.Push(i);
            }
        }

        public IEnumerable<int> Above(int i)
        {
            for (i = Up[i]; i >= 0; i = Up[i]) yield return i;
        }

        // The line of the method (or other member) that line i is in.
        public int Member(int i)
        {
            foreach (int a in Above(i))
            {
                if (TypeLine.IsMatch(Text[a])) break;
                i = a;
            }
            return i;
        }

        // The gates round line i, inside its message: each with the `if`s its `else` follows, the labels stacked on its
        // `case`, the end of its `do` and the rest of a condition that runs over several lines.
        public IEnumerable<int> Gates(int i)
        {
            int begun = Begun[i];
            foreach (int a in Above(i).TakeWhile(a => a > begun && !Text[a].StartsWith("case Msg.")).Where(a => GateLine.IsMatch(Text[a])))
            {
                int k = a;
                yield return a;
                while ((Text[k].StartsWith("else") || Text[k].StartsWith("case ") || Text[k].StartsWith("default")) && (k = Before(k, Text[k].StartsWith("else"))) >= 0)
                    yield return k;
                if (Regex.IsMatch(Text[a], @"^do\b"))
                    for (k = a + 1; k < Text.Length && (indent[k] > indent[a] || Text[k].Length < 2); k++) { }
                else
                    k = a;
                if (k != a && k < Text.Length) yield return k;
                for (int deep = Depth(Text[a]), b = a + 1; deep > 0 && b < Text.Length; deep += Depth(Text[b++])) yield return b;
            }
        }

        static int Depth(string line) => line.Count(ch => ch == '(') - line.Count(ch => ch == ')');

        // The `if` or `else if` before an `else`, or the label right above a `case`; -1: none.
        int Before(int k, bool isElse)
        {
            for (int b = k - 1; b >= 0; b--)
            {
                if (Text[b].Length < 2 || isElse && indent[b] > indent[k]) continue;
                return indent[b] == indent[k] && Regex.IsMatch(Text[b], isElse ? @"^(else )?if\b" : @"^(case\b.*|default):$") ? b : -1;
            }
            return -1;
        }
    }

    // The lines of a file that the hash takes: the wire's, and the gates and early ways out that decide which of them run.
    static SortedSet<int> WireLines(WireFile f, Regex helper)
    {
        var wire = Enumerable.Range(0, f.Text.Length).Where(i => WireLine.IsMatch(f.Text[i]) || helper.IsMatch(f.Text[i])).ToList();
        var take = new SortedSet<int>(wire);
        if (wire.Count == 0) return take;
        foreach (int i in wire) take.UnionWith(f.Gates(i));
        var wireIn = wire.GroupBy(f.Member).ToDictionary(g => g.Key, g => g.ToList());
        for (int i = 0; i < f.Text.Length; i++)
        {
            var exit = ExitLine.Match(f.Text[i]);
            List<int> mine;
            int member = exit.Success ? f.Member(i) : -1;
            if (!exit.Success || take.Contains(i) && !GateLine.IsMatch(f.Text[i]) || !wireIn.TryGetValue(member, out mine)) continue;
            if (WholeMessage.IsMatch(Regex.Match(f.Text[member], @"(\w+)(<\w+>)?\(").Groups[1].Value)) continue;
            if (exit.Value == "return")
            {
                int next = mine.FirstOrDefault(w => w > i);  // (0: none)
                if (next == 0 || f.Begun[next] > i) continue;
            }
            else
            {
                // The loop it leaves (a switch's `break` leaves none), when that reads or writes part of one message.
                int loop = f.Above(i).Concat(new[] { -1 }).First(a => a < 0 || LoopLine.IsMatch(f.Text[a]) || exit.Value == "break" && f.Text[a].StartsWith("switch"));
                if (loop < 0 || !LoopLine.IsMatch(f.Text[loop]) || !mine.Any(w => f.Begun[w] < loop && f.Above(w).Contains(loop))) continue;
            }
            take.Add(i);
            take.UnionWith(f.Gates(i));
        }
        return take;
    }

    // The value of each `const` a gate names: its own class's (`EnSigil`) or another's (`Upgrades.SlotCount`).
    static string ConstValues(WireFile f, int i, ILookup<string, Type> types)
    {
        var sb = new System.Text.StringBuilder();
        var own = f.Above(i).Select(a => TypeLine.Match(f.Text[a])).Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
        foreach (Match m in Regex.Matches(f.Text[i], @"(?<![\w.])(?:(\w+)\.)*([A-Z]\w*)\b(?!\s*\()"))
        {
            var from = m.Groups[1].Success ? new List<string> { m.Groups[1].Captures[m.Groups[1].Captures.Count - 1].Value } : own;
            var c = from.SelectMany(n => types[n]).Select(t => t.GetField(m.Groups[2].Value, AnyMember)).FirstOrDefault(x => x != null && x.IsLiteral);
            if (c != null)
                sb.Append('[').Append(m.Value).Append('=').Append(Convert.ToString(c.GetRawConstantValue(), System.Globalization.CultureInfo.InvariantCulture)).Append(']');
        }
        return sb.ToString();
    }

    // A hash of every wire line in Core (WireLines; comments and spacing ignored), file by file in name order.
    static string WireFormatHash(out int lines)
    {
        var sb = new System.Text.StringBuilder();
        lines = 0;
        var helper = HelperLine();
        var core = CoreTypes().ToList();
        var types = core.Where(t => !t.IsEnum).ToLookup(t => t.Name);
        // What starts a message: a method that hands out a writer (`Proto.Begin(Msg.Pick)`).
        var begin = new Regex(@"\b(" + string.Join("|", core.SelectMany(t => t.GetMethods(AnyMember)).Where(m => m.ReturnType == typeof(BinaryWriter) && !m.Name.Contains("<"))
            .Select(m => m.Name).Distinct()) + @")\(|\bnew BinaryWriter\(");
        foreach (var path in Directory.GetFiles(CoreDir, "*.cs", SearchOption.AllDirectories).OrderBy(p => Path.GetFileName(p), StringComparer.Ordinal))
        {
            var f = new WireFile(File.ReadAllLines(path), begin);
            var take = WireLines(f, helper);
            foreach (int i in take)
                sb.Append(f.Above(i).Count(take.Contains)).Append(' ').Append(Regex.Replace(f.Text[i], @"\s+", ""))
                  .Append(GateLine.IsMatch(f.Text[i]) ? ConstValues(f, i, types) : "").Append('\n');
            lines += take.Count;
        }
        if (Environment.GetEnvironmentVariable("PROTOCOL") == "show") Console.Write(sb);
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(sb.ToString()))).Replace("-", "").Substring(0, 16).ToLowerInvariant();
    }

    static void ProtocolGuardTest()
    {
        int lines;
        string format = WireFormatHash(out lines);
        var now = new List<string> { "version " + Session.ProtocolVersion, "format " + format + " (" + lines + " wire lines)" };
        if (Environment.GetEnvironmentVariable("PROTOCOL") == "update" || !File.Exists(ProtocolFile))
        {
            File.WriteAllLines(ProtocolFile, now);
            Console.WriteLine("  wrote " + ProtocolFile + ": version " + Session.ProtocolVersion + ", " + lines + " wire lines");
        }
        var golden = File.ReadAllLines(ProtocolFile).ToList();
        int goldenVersion = int.Parse(golden[0].Substring("version ".Length));
        const string fix = " (PROTOCOL=update run.sh 1 1 protocol rewrites Golden/protocol.txt)";

        // Same version: the same wire lines.
        if (goldenVersion == Session.ProtocolVersion)
            Check(golden.Count > 1 && golden[1] == now[1], "the wire format matches protocol version " + Session.ProtocolVersion
                  + (golden.Count > 1 && golden[1] == now[1] ? "" : ": the wire lines changed (" + (golden.Count > 1 ? golden[1] : "none") + " -> " + now[1]
                     + "). Bump Session.ProtocolVersion and add its line to Docs/ProtocolHistory.md, then" + fix
                     + "; if nothing sent changed (a refactor, a save-only change), just run that"));
        else
            Check(false, "Golden/protocol.txt records version " + goldenVersion + " but Session.ProtocolVersion is " + Session.ProtocolVersion + fix);

        // The history has the version's line.
        string history = "../../Docs/ProtocolHistory.md";
        Check(File.Exists(history) && File.ReadAllLines(history).Any(l => l.StartsWith("- " + Session.ProtocolVersion + ":")),
            "Docs/ProtocolHistory.md has a line for version " + Session.ProtocolVersion);

        // The ids fingerprint covers the ids and the cards: renaming, adding or renumbering any changes it.
        int ids = Session.IdsHash;
        Check(ids != 0 && Session.VersionText.StartsWith("Version " + Session.ProtocolVersion + "."), "Session.IdsHash is worked out (" + Session.VersionText + ")");
        var field = typeof(Session).GetField("idsHash", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var card = Upgrades.All[0]; string name = card.Name;
        card.Name = name + " (renamed)"; field.SetValue(null, 0);
        int renamed = Session.IdsHash;
        card.Name = name; field.SetValue(null, 0);
        Check(renamed != ids && Session.IdsHash == ids, "renaming a card changes Session.IdsHash, and it's the same again after");
    }
}
