using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GestirnDev
{
// Sample testing: feed a program its input, compare what it prints with the expected output.
internal static class SampleTest
{
    public sealed class Case { public string Input = "", Expected = ""; }

    public sealed class Set
    {
        public double Seconds = 3;
        public readonly List<Case> Cases = new List<Case>();
    }

    public enum Verdict { Passed, Ran, WrongAnswer, RuntimeError, TimeLimit, OutputLimit }

    public sealed class Result
    {
        public Verdict Verdict;
        public string Output = "", Error = "";
        public int ExitCode;
        public double Seconds;
        public int Line;                          // first line that differs, counted from 1
        public string ExpectedLine, ActualLine;   // null: that side has no such line
    }

    private const int OutputCap = 1 << 20;

    // ------------------------------------------------------------------ comparing

    // Spaces at the end of a line and empty lines at the end don't count, as on most judges.
    public static List<string> Lines(string text)
    {
        var lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Select(l => l.TrimEnd(' ', '\t')).ToList();
        while (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
        return lines;
    }

    public static void Judge(Result r, string expected)
    {
        var want = Lines(expected);
        var got = Lines(r.Output);
        // system("pause") prints its own prompt; it is not part of the answer
        if (got.Count > 0)
        {
            string last = got[got.Count - 1];
            int at = last.IndexOf("请按任意键继续", StringComparison.Ordinal);
            if (at < 0) at = last.IndexOf("Press any key to continue", StringComparison.Ordinal);
            if (at >= 0 && !want.Any(l => l.Contains("请按任意键继续") || l.Contains("Press any key")))
            {
                got[got.Count - 1] = last.Substring(0, at).TrimEnd(' ', '\t');
                r.Output = string.Join("\n", got);
                got = Lines(r.Output);
            }
        }
        if (want.Count == 0) { r.Verdict = Verdict.Ran; return; }
        for (int i = 0; i < Math.Max(want.Count, got.Count); i++)
        {
            string w = i < want.Count ? want[i] : null, g = i < got.Count ? got[i] : null;
            if (w == g) continue;
            r.Verdict = Verdict.WrongAnswer;
            r.Line = i + 1;
            r.ExpectedLine = w;
            r.ActualLine = g;
            return;
        }
        r.Verdict = Verdict.Passed;
    }

    public static string Explain(int code)
    {
        switch (unchecked((uint)code))
        {
            case 0xC0000005: return L.T("accessed memory it must not (array out of range or a bad pointer)", "访问了不该访问的内存（多半是数组越界或指针错误）");
            case 0xC0000094: return L.T("divided an integer by zero", "整数除以了 0");
            case 0xC00000FD: return L.T("stack overflow (recursion too deep or a very large local array)", "栈溢出（递归太深，或局部数组太大）");
            case 0xC0000374: return L.T("damaged the heap (writing past the end of an array from new or malloc)", "破坏了堆内存（new / malloc 出来的数组写越界）");
            case 3: return L.T("aborted (an assert or an uncaught exception)", "异常终止（assert 失败或异常没有捕获）");
            default: return null;
        }
    }

    // ------------------------------------------------------------------ running

    [DllImport("kernel32.dll")]
    private static extern uint SetErrorMode(uint mode);

    public static Task<Result> Run(string exe, string args, string workDir, string input, string expected, double seconds, Encoding encoding, CancellationToken cancel)
    {
        return Task.Run(() => RunNow(exe, args, workDir, input, expected, seconds, encoding, cancel));
    }

    private static Result RunNow(string exe, string args, string workDir, string input, string expected, double seconds, Encoding encoding, CancellationToken cancel)
    {
        var psi = new ProcessStartInfo(exe, args ?? "")
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = workDir,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        psi.EnvironmentVariables["PATH"] = Environment.GetEnvironmentVariable("PATH") + ";" + Path.Combine(CompilerBundle.Folder, "bin");
        var result = new Result();
        var output = new MemoryStream();
        var error = new MemoryStream();
        bool tooMuch = false;

        using (var process = new Process { StartInfo = psi })
        {
            // a crashing program must report its exit code, not wait behind a system error window
            uint mode = SetErrorMode(3);
            try { process.Start(); }
            finally { SetErrorMode(mode); }
            var clock = Stopwatch.StartNew();

            var readOut = Pump(process.StandardOutput.BaseStream, output, () => tooMuch = true);
            var readErr = Pump(process.StandardError.BaseStream, error, () => tooMuch = true);
            var write = Task.Run(() =>
            {
                try
                {
                    string text = (input ?? "").Replace("\r\n", "\n");
                    if (text.Length > 0 && !text.EndsWith("\n")) text += "\n";
                    byte[] bytes = encoding.GetBytes(text.Replace("\n", "\r\n"));
                    process.StandardInput.BaseStream.Write(bytes, 0, bytes.Length);
                    process.StandardInput.Close();
                }
                catch (IOException) { }                 // the program ended without reading everything
                catch (ObjectDisposedException) { }
                catch (InvalidOperationException) { }
            });

            bool timedOut = false;
            while (!process.WaitForExit(20))
            {
                if (cancel.IsCancellationRequested || tooMuch) break;
                if (clock.Elapsed.TotalSeconds > seconds) { timedOut = true; break; }
            }
            if (!process.HasExited)
            {
                Toolchain.KillTree(process);
                process.WaitForExit(2000);
            }
            clock.Stop();
            Task.WaitAll(new[] { readOut, readErr }, 1000);

            result.Seconds = clock.Elapsed.TotalSeconds;
            result.ExitCode = process.HasExited ? process.ExitCode : -1;
            lock (output) result.Output = Decode(output.ToArray(), encoding);
            lock (error) result.Error = Decode(error.ToArray(), encoding);

            if (tooMuch) result.Verdict = Verdict.OutputLimit;
            else if (timedOut) result.Verdict = Verdict.TimeLimit;
            // a non-zero return from main is only a failure when Windows itself ended the program
            else if (Explain(result.ExitCode) != null && (result.ExitCode != 3 || result.Error.Length > 0) || result.ExitCode < 0)
                result.Verdict = Verdict.RuntimeError;
            else Judge(result, expected);
        }
        return result;
    }

    private static Task Pump(Stream from, MemoryStream to, Action overflow)
    {
        return Task.Run(() =>
        {
            var buffer = new byte[4096];
            try
            {
                int n;
                while ((n = from.Read(buffer, 0, buffer.Length)) > 0)
                {
                    lock (to)
                    {
                        if (to.Length + n > OutputCap) { overflow(); return; }
                        to.Write(buffer, 0, n);
                    }
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        });
    }

    private static string Decode(byte[] bytes, Encoding fallback)
    {
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { return fallback.GetString(bytes); }
    }

    // ------------------------------------------------------------------ saving (one file per program)

    private static string PathFor(string key)
    {
        using (var md5 = MD5.Create())
        {
            var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(key.ToLowerInvariant()));
            return Path.Combine(AppSettings.Folder, "samples", BitConverter.ToString(hash).Replace("-", "") + ".txt");
        }
    }

    public static Set Load(string key)
    {
        var set = new Set();
        try
        {
            string file = PathFor(key);
            if (File.Exists(file))
                foreach (var line in File.ReadAllLines(file))
                {
                    if (line.StartsWith("limit="))
                    {
                        double s;
                        if (double.TryParse(line.Substring(6), NumberStyles.Float, CultureInfo.InvariantCulture, out s) && s >= 0.1 && s <= 60) set.Seconds = s;
                    }
                    else if (line.StartsWith("case="))
                    {
                        var parts = line.Substring(5).Split('|');
                        if (parts.Length == 2) set.Cases.Add(new Case { Input = Unpack(parts[0]), Expected = Unpack(parts[1]) });
                    }
                }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (FormatException) { }
        if (set.Cases.Count == 0) set.Cases.Add(new Case());
        return set;
    }

    public static void Save(string key, Set set)
    {
        try
        {
            string file = PathFor(key);
            var cases = set.Cases.Where(c => c.Input.Length > 0 || c.Expected.Length > 0).ToList();
            if (cases.Count == 0) { File.Delete(file); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var lines = new List<string> { "path=" + key, "limit=" + set.Seconds.ToString(CultureInfo.InvariantCulture) };
            lines.AddRange(cases.Select(c => "case=" + Pack(c.Input) + "|" + Pack(c.Expected)));
            File.WriteAllLines(file, lines);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static string Pack(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)); }
    private static string Unpack(string s) { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }
}
}
