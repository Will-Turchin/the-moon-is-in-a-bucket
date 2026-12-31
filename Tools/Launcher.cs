// Entry point of the released player: version details and the crash log.
// The tests compile Desktop without this file.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;

[assembly:AssemblyTitle("The Moon Is In A Bucket")]
[assembly:AssemblyProduct("The Moon Is In A Bucket")]
[assembly:AssemblyCompany("Pond Magic")]
// Package.ps1 requires this to match bundleVersion in the Unity project.
[assembly:AssemblyVersion("0.1.0.0")]
[assembly:AssemblyFileVersion("0.1.0.0")]
[assembly:AssemblyInformationalVersion("0.1.0")]

partial class Desktop
{
    static class Launcher
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Trace(int level,IntPtr format,IntPtr args);
        [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void SetTraceLogCallback(Trace trace);
#if LINUX || MACOS
#if LINUX
        const string C="libc.so.6";
#else
        const string C="/usr/lib/libSystem.dylib";
#endif
        [DllImport(C,EntryPoint="vsnprintf")] static extern int _vsnprintf(byte[] text,UIntPtr size,IntPtr format,IntPtr args);
        [DllImport(C)] static extern void _exit(int code);
#else
        [DllImport("msvcrt.dll",CallingConvention=CallingConvention.Cdecl)] static extern int _vsnprintf(byte[] text,UIntPtr size,IntPtr format,IntPtr args);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int MessageBoxW(IntPtr owner,string text,string title,uint type);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr process,uint code);
#endif

        const int Opening=60,Recent=40;                 // Opening lines name the graphics card and driver.
        static readonly List<string> lines=new List<string>();
        static readonly Trace trace=Note;               // Held here so the native callback is never collected.
        static string[] args;
        static int crashed;

        static void Main(string[] a){
            args=a;
            AppDomain.CurrentDomain.UnhandledException+=Crash;
            SetTraceLogCallback(trace);
            Desktop.Main(a);
        }
        static void Note(int level,IntPtr format,IntPtr values){
            var text=new byte[1024];
            _vsnprintf(text,(UIntPtr)(text.Length-1),format,values);
            string line=Encoding.UTF8.GetString(text,0,Array.IndexOf(text,(byte)0));
            lock(lines){
                lines.Add((level>=5?"ERROR ":level==4?"WARN  ":"      ")+line);
                if(lines.Count>Opening+Recent)lines.RemoveAt(Opening);
            }
            // raylib leaves ending the process after a fatal message to the callback.
            if(level==6)Report(new Exception("raylib: "+line));
#if LINUX || MACOS
            // Without a window raylib only warns, then faults where .NET here cannot catch it. Stop here instead.
            if(line=="GLFW: Failed to initialize GLFW" || line=="GLFW: Failed to initialize Window")Report(new Exception("raylib: "+line));
#endif
#if MACOS
            // On a Mac raylib asks a window it failed to open where it is, and aborts. This is the last message before that.
            if(line.StartsWith("GLFW: Error") && line.Contains("NSGL: "))Report(new Exception("raylib: "+line));
#endif
        }
#if !(LINUX || MACOS)
        // Without these attributes .NET skips the handler for access violations inside raylib.
        [HandleProcessCorruptedStateExceptions,SecurityCritical]
#endif
        static void Crash(object sender,UnhandledExceptionEventArgs e)=>Report(e.ExceptionObject);

        static void Report(object error){
            bool first=Interlocked.Exchange(ref crashed,1)==0;
            string path=null,report=null;
            try{report=Describe(error);path=Save(report);}catch(Exception x){report=report??error+"\r\n"+x;}
            try{Console.Error.WriteLine(report);}catch{}
            if(!first)Thread.Sleep(Timeout.Infinite);    // The first crash ends the process.
            // Scripted runs pass arguments and must not wait on a dialog.
            if(args.Length==0)Show(Advice(error)+
                (path==null?"\n\nThe crash log could not be saved.":"\n\nDetails were saved to:\n"+path),"The Moon Is In A Bucket");
            Quit();
        }
#if LINUX || MACOS
        static void Quit()=>_exit(1);
        // Whichever of these the system has. The report is already on the terminal.
        static void Show(string text,string title){
            string[][] tools={
#if MACOS
                new[]{"osascript","-e","on run argv","-e",
                    "display dialog (item 1 of argv) with title (item 2 of argv) buttons {\"OK\"} default button 1 with icon stop","-e","end run",text,title}};
#else
                new[]{"zenity","--error","--no-markup","--title",title,"--text",text},
                new[]{"kdialog","--title",title,"--error",text},new[]{"xmessage","-center",text}};
#endif
            foreach(string[] tool in tools)try{
                using(var box=System.Diagnostics.Process.Start(tool[0],tool[1..]))box.WaitForExit();
                return;
            }catch(System.ComponentModel.Win32Exception){}
        }
        static string Machine()=>RuntimeInformation.OSDescription;
        const string Game="MoonBucket",HomeMark="~";
#else
        static void Quit()=>TerminateProcess(GetCurrentProcess(),1);
        static void Show(string text,string title)=>MessageBoxW(IntPtr.Zero,text,title,0x10u|0x10000u|0x40000u);
        static string Machine(){
            string windows="unknown";
            try{windows=""+Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","unknown");}catch{}
            return "Windows build "+windows;
        }
        const string Game="MoonBucket.exe",HomeMark="%USERPROFILE%";
#endif
        static string Advice(object error){
            if(error is DllNotFoundException||error is BadImageFormatException||error is FileNotFoundException||error is DirectoryNotFoundException)
                return "Some game files are missing or damaged. Extract the whole download into a folder, then run "+Game+" from there.";
            // raylib carries on without a graphics context and then faults, so look for the line it logs on success.
            lock(lines)if(lines.Exists(l=>l.Contains("Initializing raylib"))&&!lines.Exists(l=>l.Contains("PLATFORM:")&&l.Contains("Initialized successfully")))
                return "The game could not start graphics. It needs OpenGL 3.3. Update your graphics driver and try again.";
            return "The game stopped because of an error.";
        }
        static string Describe(object error){
            var b=new StringBuilder();
            b.AppendLine("==== "+DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")+" UTC")
                .AppendLine("Version "+typeof(Launcher).Assembly.GetName().Version+", "+Machine()+", .NET "+Environment.Version)
                .AppendLine("Arguments: "+string.Join(" ",args)).AppendLine().AppendLine(""+error).AppendLine().AppendLine("raylib log:");
            lock(lines)foreach(string l in lines)b.AppendLine(l);
            // Players send this file on, so keep their account name out of it.
            string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if(home!="")b.Replace(home,HomeMark);
            return b.AppendLine().ToString();
        }
        static string Save(string report){
            string[] folders={Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,Environment.SpecialFolderOption.DoNotVerify),"MoonBucket"),
                AppDomain.CurrentDomain.BaseDirectory,Path.GetTempPath()};
            foreach(string folder in folders)try{
                Directory.CreateDirectory(folder);
                string path=Path.Combine(folder,"crash.log");
                if(File.Exists(path)&&new FileInfo(path).Length>256*1024)File.Delete(path);
                File.AppendAllText(path,report);
                return path;
            }catch{}
            return null;
        }
    }
}
