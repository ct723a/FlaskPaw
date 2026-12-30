using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace FlaskPaw {
    enum Activity { Waiting, Running, Notes, Ended, Error, Missing, Coffee, Lunch, Stretch, Tired, Pat }
    sealed class Reading {
        public readonly Activity Kind;
        public readonly string Detail;
        public Reading(Activity kind, string detail) { Kind=kind; Detail=detail; }
    }

    // Owned by a single background worker. Always open read-only and release after each poll.
    class LogReader {
        const int Limit=65536;
        public readonly string Path;
        readonly byte[] buf=new byte[Limit];
        long offset=-1;
        DateTime born,lastStamp,lastStep;
        string carry="";
        bool terminal;
        Reading result=new Reading(Activity.Waiting, "等待新输出");
        static readonly Regex fatal=new Regex(@"VERY BAD NEWS|ZBRENT:\s*fatal|ERROR FEXCP|BRMIX:\s*very serious|EDDDAV:\s*Call to ZHEGV failed|^\s*(?:FATAL(?: ERROR)?|ERROR\s*:|MPI_ABORT|segmentation fault|forrtl:\s*severe)|BAD TERMINATION OF ONE OF YOUR APPLICATION PROCESSES|I REFUSE TO CONTINUE",RegexOptions.IgnoreCase);
        static readonly Regex iter=new Regex(@"^\s*(?:DAV|RMM|CG|DMP|RMM-DIIS|SDA|DIA)\s*:\s*(\d+)\s+[-+.0-9]|^\s*-*\s*Iteration\s+(\d+)\s*\(\s*(\d+)\s*\)",RegexOptions.IgnoreCase);
        static readonly Regex ion=new Regex(@"^\s*(\d+)\s+(?:F|T)\s*=\s*[-+.0-9]");
        static readonly Regex end=new Regex(@"^\s*General timing and accounting informations? for this job",RegexOptions.IgnoreCase);
        public LogReader(string path) {Path=path;}
        void Reset() {
            terminal=false;carry="";lastStep=DateTime.MinValue;
            result=new Reading(Activity.Waiting,"等待新输出");
        }
        void Parse(string line,DateTime stamp) {
            if(line.Length>3000) return;
            if(line.TrimStart().StartsWith("vasp.",StringComparison.OrdinalIgnoreCase)) Reset();
            if(fatal.IsMatch(line)) {
                terminal=true; result=new Reading(Activity.Error,"检测到错误");return;
            }
            if(result.Kind==Activity.Error) return;
            if(end.IsMatch(line)) {
                terminal=true;result=new Reading(Activity.Ended,"运行结束");return;
            }
            if(terminal) return;
            Match m=ion.Match(line);
            if(m.Success) {
                result=new Reading(Activity.Notes,"离子步 "+m.Groups[1].Value);
                lastStep=stamp;return;
            }
            m=iter.Match(line);
            if(m.Success) {
                result=new Reading(Activity.Running,"电子步 "+(m.Groups[1].Success?m.Groups[1].Value:m.Groups[3].Value));
                lastStep=stamp;return;
            }
            if(line.IndexOf("reached required accuracy",StringComparison.OrdinalIgnoreCase)>=0) {
                result=new Reading(Activity.Notes,"达到精度");lastStep=stamp;
            }
        }
        public virtual Reading Poll() {
            try {
                var f=new FileInfo(Path);
                if(!f.Exists) {offset=-1;return new Reading(Activity.Missing,"日志未找到");}
                DateTime now=DateTime.UtcNow, stamp=f.LastWriteTimeUtc;
                long len=f.Length;
                bool reset=offset<0 || len<offset || (len==offset && lastStamp!=stamp) || born!=f.CreationTimeUtc;
                if(reset || len!=offset) {
                    if(reset || len-offset>Limit) { Reset();offset=Math.Max(0,len-Limit); }
                    long start=offset;
                    var expected=(int)(len-start);
                    int n=0;
                    using(var stream=new FileStream(Path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,4096,FileOptions.SequentialScan)) {
                        stream.Seek(start,SeekOrigin.Begin);
                        while(n<expected) {
                            int k=stream.Read(buf,n,expected-n); if(k==0) break;n+=k;
                        }
                    }
                    born=f.CreationTimeUtc;lastStamp=stamp;offset=start+n;
                    string all=carry+Encoding.UTF8.GetString(buf,0,n);
                    int pos=0;
                    if(start>0 && expected==Limit && carry.Length==0) {
                        int cut=all.IndexOf('\n'); if(cut>=0) pos=cut+1;
                    }
                    int nl;
                    while((nl=all.IndexOf('\n',pos))>=0) {
                        Parse(all.Substring(pos,nl-pos).TrimEnd('\r'),stamp);
                        pos=nl+1;
                    }
                    carry=all.Length-pos<3000?all.Substring(pos):"";
                    // An unterminated final line may already contain a complete end marker.
                    if(end.IsMatch(carry)||fatal.IsMatch(carry)) Parse(carry,stamp);
                }
                if(!terminal && (now-lastStep).TotalSeconds>180) return new Reading(Activity.Waiting,"等待新输出");
                return result;
            } catch(Exception e) {
                if(!(e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException || e is ArgumentException || e is NotSupportedException)) throw;
                offset=-1;return new Reading(Activity.Missing,"日志暂不可读");
            }
        }
    }
}
