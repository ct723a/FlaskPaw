using System;
using System.IO;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace FlaskPaw {
    sealed class Signals : LogReader {
        public static string DefaultFile() {
            return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FlaskPaw","activity.tsv");
        }
        static readonly Reading Idle=new Reading(Activity.Waiting,null);
        static readonly Regex Metric = new Regex(@"^-?\d{1,6}(\.\d{1,7})?([eE][+-]?\d{1,3})?$");
        readonly DateTime began=DateTime.UtcNow.AddSeconds(-1);
        DateTime accepted=DateTime.MinValue;
        public Signals(string file):base(file){}
        public static Reading Decode(string payload,double seconds) {
            if(seconds < -5 || seconds>1800 || payload.Length>120)return Idle;
            var a=payload.Trim().Split('\t');
            if(a.Length!=5 || a[0]!="paw2")return Idle;
            switch(a[1]){
                case "start":return new Reading(Activity.Running,"Python 运行中");
                case "cell":return new Reading(Activity.Running,"单元格运行中");
                case "progress":
                    int i,n;
                    if(!int.TryParse(a[2],out i)||!int.TryParse(a[3],out n)||i<0||n<0)return Idle;
                    string tag=i+(n>0?"/"+n:" 轮");
                    if(tag.Length<10 && a[4].Length<=11 && Metric.IsMatch(a[4]))tag+=" · L "+a[4];
                    return new Reading(Activity.Notes,tag);
                case "plot":return seconds>6?Idle:new Reading(Activity.Notes,"图已导出");
                case "done":return seconds>10?Idle:new Reading(Activity.Ended,"任务完成");
                case "cell_done":return seconds>7?Idle:new Reading(Activity.Ended,"单元格完成");
                case "cell_error":return seconds>25?Idle:new Reading(Activity.Error,"单元格出错");
                case "error":return seconds>25?Idle:new Reading(Activity.Error,"任务异常");
                case "stopped":return seconds>8?Idle:new Reading(Activity.Waiting,"已中断");
                default:return Idle;
            }
        }
        public override Reading Poll() {
            var f=new FileInfo(Path);
            if(!f.Exists||f.Length>120)return Idle;
            var time=f.LastWriteTimeUtc;
            if(time<began && accepted==DateTime.MinValue && (DateTime.UtcNow-time).TotalSeconds>30)return Idle;
            string payload;
            using(var fs=new FileStream(Path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var s=new StreamReader(fs,Encoding.ASCII)){
                if(fs.Length>120)return Idle;
                payload=s.ReadToEnd();
            }
            var info=Decode(payload,(DateTime.UtcNow-time).TotalSeconds);
            if(time<began && accepted==DateTime.MinValue && info.Kind==Activity.Ended)return Idle;
            accepted=time;return info;
        }
        public static void Export(IWin32Window parent){
            using(var p=new SaveFileDialog{FileName="flaskpaw.py",Title="保存到 Python 脚本或笔记本所在目录",Filter="Python 模块|*.py",OverwritePrompt=true}){
                if(p.ShowDialog(parent)!=DialogResult.OK)return;
                try{
                    using(var src=typeof(Signals).Assembly.GetManifestResourceStream("bridge"))
                    using(var dest=new FileStream(p.FileName,FileMode.Create,FileAccess.Write))src.CopyTo(dest);
                }catch(Exception e){MessageBox.Show(parent,e.Message,"未能导出");}
            }
        }
    }
    sealed class Figures : IDisposable {
        FileSystemWatcher fs;
        string recent;
        DateTime changed;
        bool interrupted;
        readonly object gate=new object();
        public Figures(string dir) {
            fs=new FileSystemWatcher(dir);
            fs.NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size;
            fs.IncludeSubdirectories=false;
            fs.Created+=NewFile;fs.Changed+=NewFile;fs.Renamed+=(s,e)=>NewFile(s,e);
            fs.Error+=(s,e)=>{lock(gate)interrupted=true;};
            fs.EnableRaisingEvents=true;
        }
        void NewFile(object sender,FileSystemEventArgs e){
            if(e.Name==null||e.Name.StartsWith("."))return;
            string ext=System.IO.Path.GetExtension(e.Name).ToLowerInvariant();
            if(!Regex.IsMatch(ext,@"^\.(png|svg|jpg|jpeg|pdf|tif|tiff|eps|webp)$"))return;
            lock(gate){recent=e.FullPath;changed=DateTime.UtcNow;}
        }
        public Reading Poll(){
            string candidate;DateTime stamp;
            lock(gate){
                if(interrupted)return new Reading(Activity.Missing,"请重新选择图目录");
                stamp=changed;candidate=recent;
            }
            double age=(DateTime.UtcNow-stamp).TotalSeconds;
            if(candidate==null || age<.6 || age>5.6)return null;
            var f=new FileInfo(candidate);
            if(!f.Exists||f.Length==0)return null;
            return new Reading(Activity.Notes,"新图 · "+f.Extension.TrimStart('.').ToUpperInvariant());
        }
        public void Dispose(){fs.Dispose();}
    }
    sealed class EpochCsv : LogReader {
        public EpochCsv(string path):base(path){}
        static readonly Reading Wait=new Reading(Activity.Waiting,"等待训练数据");
        public override Reading Poll(){
            var f=new FileInfo(Path);
            if(!f.Exists)return new Reading(Activity.Missing,"未找到 CSV");
            if((DateTime.UtcNow-f.LastWriteTimeUtc).TotalMinutes>30)return Wait;
            using(var fs=new FileStream(Path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                byte[] buffer=new byte[16384];
                int read=fs.Read(buffer,0,buffer.Length);
                string first=Encoding.UTF8.GetString(buffer,0,read).TrimStart('\uFEFF');
                if(!first.Contains("\n"))return Wait;
                var header=first.Split('\n')[0].Split(',');
                int ep=-1,loss=-1;
                for(int i=0;i<header.Length;i++) {
                    string col=header[i].Trim().Trim('"').ToLowerInvariant();
                    if(col=="epoch"||col=="step")ep=i;
                    if(col=="loss"||col=="train_loss"||col=="train/loss")loss=i;
                }
                if(ep<0)return new Reading(Activity.Missing,"缺少 epoch 或 step");
                fs.Seek(Math.Max(0,fs.Length-buffer.Length),SeekOrigin.Begin);
                read=fs.Read(buffer,0,buffer.Length);
                string[] rows=Encoding.UTF8.GetString(buffer,0,read).Split('\n');
                for(int r=rows.Length-2;r>0;r--){
                    var cols=rows[r].Split(',');int value;
                    if(cols.Length!=header.Length||!int.TryParse(cols[ep].Trim().Trim('"'),out value)||value<0)continue;
                    string message=header[ep].Trim().Trim('"').ToLowerInvariant()+" "+value;
                    double l;
                    if(loss>=0 && double.TryParse(cols[loss].Trim().Trim('"'),NumberStyles.Float,CultureInfo.InvariantCulture,out l)
                        && !Double.IsInfinity(l)&&!Double.IsNaN(l))message+=" · "+l.ToString("G4",CultureInfo.InvariantCulture);
                    return new Reading(Activity.Notes,message);
                }
                return Wait;
            }
        }
    }
}
