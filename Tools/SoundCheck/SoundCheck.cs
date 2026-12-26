using System;
using System.IO;
using Arena;

// Renders the synthesized sound effects to WAV files so they can be heard without Unity:
//   [TAKES=1: every take, _2.wav on] Tools/SoundCheck/render.sh [prefix]   (default prefix "Boss": the bosses' sounds) -> Tools/SoundCheck/out/*.wav
static class SoundCheck
{
    static void Main(string[] args)
    {
        string prefix = args.Length > 0 ? args[0] : "Boss";
        var bank = new SoundBank(new UnityEngine.GameObject("sound"));
        string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "out");
        Directory.CreateDirectory(dir);
        int written = 0;
        foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
        {
            var takes = s.ToString().StartsWith(prefix) ? bank.TakesOf(s) : null;
            if (takes == null)
                continue;
            var data = takes[0];
            Write(Path.Combine(dir, s + ".wav"), data, 44100);
            for (int k = 1; k < takes.Length && Environment.GetEnvironmentVariable("TAKES") == "1"; k++)
                Write(Path.Combine(dir, s + "_" + (k + 1) + ".wav"), takes[k], 44100);
            Console.WriteLine("  {0,-14} {1:0.00} s", s, data.Length / 44100f);
            written++;
        }
        Console.WriteLine("{0} sounds -> {1}", written, dir);
    }

    static void Write(string path, float[] data, int rate)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write("RIFF".ToCharArray()); w.Write(36 + data.Length * 2); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(data.Length * 2);
            foreach (float v in data)
                w.Write((short)(Math.Max(-1f, Math.Min(1f, v)) * 32767));
        }
    }
}
