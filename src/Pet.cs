using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading;

namespace FlaskPaw {
    sealed class Pet : Form {
        readonly Art art=new Art();
        Surface canvas;
        readonly Stopwatch clock=new Stopwatch();
        readonly System.Windows.Forms.Timer animation=new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer check=new System.Windows.Forms.Timer();
        readonly ContextMenuStrip popup=new ContextMenuStrip();
        readonly NotifyIcon tray=new NotifyIcon();
        readonly ToolStripMenuItem status=new ToolStripMenuItem();
        readonly ToolStripMenuItem detach, pause, pin, eco,pass,autoplay,daily,syncPython,stopPictures;
        readonly Routine routine=new Routine();
        readonly System.Windows.Forms.Timer minute=new System.Windows.Forms.Timer();
        bool natural=true,scheduled;
        double lastMinute;
        Figures pictures;
        readonly List<ToolStripMenuItem> sizes=new List<ToolStripMenuItem>();
        static readonly string[] captions={"陪你做科研","观察试管","记录数据","跳跃庆祝","有情况","","早安 · 冲杯咖啡","午休 · 吃口面","伸个懒腰","困了 · 歇一会","摸摸耳朵"};
        LogReader watch;
        Reading actual=new Reading(Activity.Waiting,null);
        Activity pose=Activity.Waiting, old=Activity.Waiting, manual;
        bool explore=true, manualOn, dragging, moved, busy, exiting;
        int nextDemo, pixels;
        Plans plans;Plan notice;double noticeEnd,noticeStart,lastNotice=-60;
        ToolStripMenuItem later,ack;
        bool editing;string line;
        readonly Random random=new Random();
        double transition=-10, until, tipUntil=5, eventStart;
        Reaction taskReaction=Reaction.None;
        Point grab,origin;
        readonly string testDir;
        readonly Stopwatch perf=new Stopwatch();
        TimeSpan cpuStart;
        double lastFrame;
        readonly List<double> spans=new List<double>(), draws=new List<double>();
        readonly HashSet<Activity> seen=new HashSet<Activity>();
        int updateFailures;
        const int Extra=0x80000|0x80; // layered tool window
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetStyle(IntPtr h,int i);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle(IntPtr h,int i,int s);
        [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
        protected override CreateParams CreateParams {
            get {var cp=base.CreateParams;cp.ExStyle|=Extra;return cp;}
        }
        protected override bool ShowWithoutActivation {get{return true;}}
        protected override void WndProc(ref Message m) {
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
            base.WndProc(ref m);
        }
        ToolStripMenuItem Item(string text,Action act) {
            var it=new ToolStripMenuItem(text);
            it.Click+=(s,e)=>act();
            popup.Items.Add(it);return it;
        }
        void Divide(){popup.Items.Add(new ToolStripSeparator());}
        public Pet(string bench) {
            testDir=bench;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;Text="试剂小爪 · FlaskPaw";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            popup.Font=new Font("Microsoft YaHei UI",9);
            popup.RenderMode=ToolStripRenderMode.System;
            status.Enabled=false;popup.Items.Add(status);
            if(bench==null)plans=new Plans(System.IO.Path.GetDirectoryName(Signals.DefaultFile()));
            Item("小爪手记 · 组会和截止日…",delegate{
                if(plans==null)return;
                editing=true;
                try{plans.Edit(this);}finally{editing=false;if(notice!=null&&!plans.Items.Contains(notice))Dismiss(false);}
            });
            later=Item("10 分钟后再提醒",delegate{Dismiss(true);});
            ack=Item("知道啦",delegate{Dismiss(false);});
            Divide();
            syncPython=Item("跟随 Python / Jupyter",delegate{Attach(new Signals(Signals.DefaultFile()));});
            Item("导出 flaskpaw.py…",delegate{Signals.Export(this);});
            Item("选择训练 CSV…",ChooseCsv);
            Item("选择进程…",delegate{var pick=TaskTarget.Select(this);if(pick!=null)Attach(pick);});
            Item("选择本地 VASP 日志…",Choose);
            detach=Item("停止跟随任务",delegate{Watch(null);});
            Divide();
            Item("监看出图目录…",ChooseFigures);
            stopPictures=Item("停止监看出图",delegate{var gone=pictures;pictures=null;if(gone!=null)gone.Dispose();Attach(watch);});
            Divide();
            var play=Item("预览动作",delegate{});
            for(int i=0;i<captions.Length;i++) {
                if(i==5)continue;
                int n=i;
                play.DropDownItems.Add(captions[i],null,(s,e)=>Preview(n));
            }
            var faces=Item("表情互动",delegate{});
            var showFaces=new ToolStripMenuItem("台词颜文字"){CheckOnClick=true,Checked=art.ShowFaces};
            var showStickers=new ToolStripMenuItem("动作贴纸"){CheckOnClick=true,Checked=art.ShowStickers};
            showFaces.CheckedChanged+=(s,e)=>{art.ShowFaces=showFaces.Checked;Frame();};
            showStickers.CheckedChanged+=(s,e)=>{art.ShowStickers=showStickers.Checked;Frame();};
            faces.DropDownItems.Add(showFaces);faces.DropDownItems.Add(showStickers);
            daily=Item("作息互动 · 每小时舒展",delegate{natural=!natural;routine.Used=0;if(!natural && scheduled)manualOn=false;});
            autoplay=Item("空闲时自主实验",delegate{explore=!explore;});
            var scale=Item("桌宠大小",delegate{});
            foreach(int n in new[]{160,240,320,400}) {
                int side=n;
                var v=new ToolStripMenuItem(new[]{"迷你","标准","大号","特大"}[sizes.Count]+"   "+n+" px");
                v.Tag=side;v.Click+=(s,e)=>ResizePet(side,false);
                scale.DropDownItems.Add(v);sizes.Add(v);
            }
            pin=Item("保持置顶",delegate{TopMost=!TopMost;});
            eco=Item("省电模式",TogglePower);
            pause=Item("暂停动画",TogglePause);
            pass=Item("鼠标穿透（托盘恢复）",TogglePass);
            Divide();
            Item("移回屏幕右下角",delegate{ResizePet(pixels,true);});
            Item("退出小爪",Close);
            popup.Opening+=(s,e)=>{
                status.Text=watch==null?"试剂小爪   ·   自由活动":(watch is Signals?"Python · 本地事件":ShortName(watch.Path))+"  "+actual.Detail;
                if(notice!=null)status.Text=notice.Title.Replace("&","&&")+"  "+notice.At.ToString("MM-dd HH:mm");
                later.Visible=ack.Visible=notice!=null;
                syncPython.Checked=watch is Signals;
                stopPictures.Enabled=pictures!=null;
                daily.Checked=natural;daily.Text="作息互动 · "+(natural?Math.Min(60,(int)routine.Used/60)+" / 60 分钟":"已关闭");
                detach.Enabled=watch!=null;
                foreach(var it in sizes)it.Checked=(int)it.Tag==pixels;
                autoplay.Checked=explore;autoplay.Enabled=watch==null||watch is Signals;
                pin.Checked=TopMost;pause.Checked=!animation.Enabled;eco.Checked=animation.Interval>50;
                pass.Checked=(GetStyle(Handle,-20)&32)!=0;
            };
            if(bench==null) {
                tray.Icon=Icon;tray.Text="试剂小爪  ·  右键设置，双击找回";
                tray.ContextMenuStrip=popup;
                tray.DoubleClick+=(s,e)=>{if((GetStyle(Handle,-20)&32)!=0)TogglePass();ResizePet(pixels,true);};
            }
            animation.Interval=30; animation.Tick+=(s,e)=>Frame();
            check.Interval=bench==null?3000:350; check.Tick+=(s,e)=>Read();
            minute.Interval=1000;minute.Tick+=(s,e)=>RoutineTick();
            ResizePet(320,true);
        }
        static string ShortName(string file){
            string n=Path.GetFileName(file);
            return (n.Length>23?n.Substring(0,20)+"…":n).Replace("&","&&");
        }
        void ResizePet(int n,bool home) {
            Rectangle work=Screen.FromControl(this).WorkingArea;
            if(home)work=Screen.PrimaryScreen.WorkingArea;
            Point p=home?new Point(work.Right-n-14,work.Bottom-n-6):new Point(Left+(pixels-n)/2,Bottom-n);
            if(testDir!=null)p=new Point(-9000,-9000);
            if(canvas!=null)canvas.Dispose();
            pixels=n;canvas=new Surface(n);Bounds=new Rectangle(p,new Size(n,n));
            if(IsHandleCreated)Frame();
        }
        void TogglePass(){
            SetStyle(Handle,-20,GetStyle(Handle,-20)^32);
        }
        void TogglePower(){animation.Interval=animation.Interval==30?82:30;}
        void TogglePause(){
            animation.Enabled=!animation.Enabled;
            manualOn=false;tipUntil=0;Frame();
        }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            clock.Start();
            if(testDir==null) {tray.Visible=true;Attach(new Signals(Signals.DefaultFile()));tipUntil=4;minute.Start();}
            else {
                tipUntil=0;
                cpuStart=Process.GetCurrentProcess().TotalProcessorTime;perf.Start();
                Watch(Path.Combine(testDir,"OSZICAR.sample"));
            }
            Frame();animation.Start();
        }
        void RoutineTick(){
            double t=clock.Elapsed.TotalSeconds;
            double dt=t-lastMinute;lastMinute=t;
            if(notice!=null && t>=noticeEnd && !popup.Visible)Dismiss(false);
            if(!editing && !popup.Visible && notice==null && t-lastNotice>4 && !dragging && plans!=null){
                var at=DateTime.Now;
                notice=plans.Pick(at);
                if(notice!=null){
                    plans.Mark(notice,at,false);noticeStart=t;noticeEnd=t+20;
                    tipUntil=0;manualOn=false;Frame();
                }
            }
            if(notice!=null&&!animation.Enabled)Frame();
            if(!animation.Enabled && manualOn && t>=until)Frame();
            if(!natural||!animation.Enabled||notice!=null)return;
            bool free=t>=5 && !manualOn && !popup.Visible && !dragging && actual.Kind!=Activity.Error && actual.Kind!=Activity.Missing && (actual.Kind!=Activity.Ended || t-transition>12);
            int action=routine.Choose(DateTime.Now,dt,Routine.IdleSeconds(),free);
            if(action<0)return;
            line=action==6?"早呀，给你也倒一杯":action==7?"我先偷偷吃一口":action==8?"一小时了，伸个懒腰？":"夜深了，我陪你收尾";
            scheduled=true;manualOn=true;manual=(Activity)action;transition=t;until=t+(action==7?10:action==6?9:6);
        }
        void Dismiss(bool snooze){
            if(notice==null)return;
            if(snooze)plans.Mark(notice,DateTime.Now,true);
            notice=null;lastNotice=clock.Elapsed.TotalSeconds;Frame();
        }
        void Touch(bool head){
            if(notice!=null){Dismiss(false);return;}
            int h=DateTime.Now.Hour;
            if(head){
                manual=Activity.Pat;
                string[] lines={"耳朵给你摸一下","嗯，我在呢","贴贴，充个电","再摸一下？","今天辛苦了"};
                line=lines[random.Next(lines.Length)];
            }else if(actual.Kind==Activity.Error){
                manual=Activity.Coffee;line="喝口水，慢慢排查";
            }else if(actual.Kind==Activity.Running||actual.Kind==Activity.Notes){
                manual=Activity.Notes;line="这轮我陪你等";
            }else{
                int k=nextDemo++%5;
                manual=new[]{Activity.Coffee,Activity.Pat,Activity.Lunch,Activity.Stretch,Activity.Notes}[k];
                line=new[]{h>=21||h<5?"这么晚啦，喝点水？":"这杯给你","有我陪着呢","要不要来一口？","一起伸个懒腰吧","灵感我先替你记着"}[k];
            }
            scheduled=manualOn=true;tipUntil=0;
            transition=clock.Elapsed.TotalSeconds;until=transition+5;Frame();
        }
        void ChooseCsv(){
            using(var p=new OpenFileDialog{Title="选择含 epoch 或 step 列的训练 CSV",Filter="训练数据|*.csv",RestoreDirectory=true}){
                if(p.ShowDialog(this)==DialogResult.OK)Attach(new EpochCsv(p.FileName));
            }
        }
        void ChooseFigures(){
            using(var p=new FolderBrowserDialog{Description="监看本层新建或改动的图片，不读取图片内容",ShowNewFolderButton=false}){
                if(p.ShowDialog(this)!=DialogResult.OK)return;
                try{
                    var next=new Figures(p.SelectedPath);
                    var previous=pictures;pictures=next;if(previous!=null)previous.Dispose();
                    check.Interval=650;check.Start();Read();
                }catch(Exception e){MessageBox.Show(this,e.Message,"无法监看此目录");}
            }
        }
        void Preview(int n){
            scheduled=false;
            manualOn=true;manual=(Activity)n;until=clock.Elapsed.TotalSeconds+(n==6||n==7?6:4);
            tipUntil=0;transition=clock.Elapsed.TotalSeconds;
            if(!animation.Enabled)animation.Start();
            Frame();
        }
        void Choose() {
            using(var picker=new OpenFileDialog()){
                picker.Title="选择一个本地日志（仅读取文件末尾）";
                picker.Filter="VASP 日志|OUTCAR;OSZICAR;*.out;*.log;*.txt;*.outcar;*.oszicar|所有文件|*.*";
                picker.CheckFileExists=true;picker.RestoreDirectory=true;
                if(picker.ShowDialog(this)==DialogResult.OK) Watch(picker.FileName);
            }
        }
        void Watch(string path){ Attach(path==null?null:new LogReader(path)); }
        void Attach(LogReader source) {
            manualOn=false;tipUntil=0;
            watch=source;taskReaction=Reaction.None;
            actual=new Reading(Activity.Waiting,watch==null?null:"正在读取");
            check.Interval=testDir!=null?350:(pictures!=null||watch is Signals?650:3000);
            check.Enabled=watch!=null||pictures!=null;
            Frame();Read();
        }
        void Read() {
            if(busy||exiting||(!check.Enabled))return;
            busy=true;
            var w=watch;var pics=pictures;
            ThreadPool.QueueUserWorkItem(delegate{
                Reading r;
                try{
                    r=w!=null?w.Poll():new Reading(Activity.Waiting,null);
                    if(pics!=null && r.Kind!=Activity.Error && r.Kind!=Activity.Ended && r.Kind!=Activity.Missing)
                        r=pics.Poll()??r;
                }catch(IOException){r=new Reading(Activity.Missing,"读取暂不可用");}catch(Exception){r=new Reading(Activity.Missing,"读取失败");}
                try{BeginInvoke((Action)delegate{
                    busy=false;
                    if(exiting||watch!=w||pictures!=pics)return;
                    if(actual.Kind!=r.Kind||actual.Detail!=r.Detail){
                        actual=r;
                        taskReaction=Reactions.TaskEvent(r);
                        eventStart=clock.Elapsed.TotalSeconds;
                        if(taskReaction!=Reaction.None)tipUntil=0;
                        if((r.Kind==Activity.Ended||r.Kind==Activity.Error)&&manualOn)manualOn=false;
                        Frame();
                    }
                });}catch(InvalidOperationException){}
            });
        }
        void Frame(){
            if(exiting||!IsHandleCreated)return;
            double t=clock.Elapsed.TotalSeconds;
            if(testDir!=null && perf.IsRunning)Drive(t);
            if(manualOn && t>=until)manualOn=false;
            Activity target=manualOn?manual:actual.Kind;
            if(actual.Detail==null && explore && !manualOn && testDir==null && animation.Enabled) {
                double phase=t%45;
                if(phase<13)target=Activity.Running;
                else if(phase>=30 && phase<37)target=Activity.Notes;
            }
            string message=null;
            if(notice!=null){
                var at=DateTime.Now;
                int stage=Math.Max(0,notice.Stage(at));
                target=stage==0?Activity.Notes:stage==1?Activity.Coffee:stage==2?Activity.Notes:stage==3?Activity.Running:Activity.Pat;
                string[] phrases={"我替你记着呢","材料都收好了么？","先找好要用的文件？","带好东西，从容出发","到时间了，我给你加油"};
                message=(int)((t-noticeStart)/3.4)%2==0?notice.Message(at):phrases[stage];
                art.Reminder=stage;
            }else art.Reminder=-1;
            if(pose!=target){old=pose;pose=target;transition=t;}
            string tag=message??(manualOn?(scheduled?line:"预览 · "+captions[(int)manual]):actual.Detail);
            if(t<tipUntil)tag="左键互动 · 右键设置";
            double age=animation.Enabled?t-transition:8;
            double since=manualOn?age:t-eventStart;
            Reaction reaction=Reaction.None;
            if(animation.Enabled && t>=tipUntil && notice==null) {
                if(manualOn)reaction=Reactions.Interactive(pose);
                else if(since<4.5)reaction=taskReaction;
            }
            art.Draw(canvas.G,pixels,t,pose,age,old,tag,Color.Transparent,reaction,since);
            if(!canvas.Show(Handle,Location))updateFailures++;
            if(testDir!=null&&perf.IsRunning)Measure(t);
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left)return;
            Capture=true;dragging=true;moved=false;grab=Cursor.Position;origin=Location;
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);
            if(!dragging||!Capture)return;
            var p=Cursor.Position;
            int dx=p.X-grab.X,dy=p.Y-grab.Y;
            if(!moved && Math.Abs(dx)+Math.Abs(dy)<4)return;
            moved=true;
            var rc=Screen.FromPoint(p).WorkingArea;
            Location=new Point(Math.Max(rc.Left-pixels/5,Math.Min(rc.Right-pixels*2/3,origin.X+dx)),
                Math.Max(rc.Top,Math.Min(rc.Bottom-pixels*2/3,origin.Y+dy)));
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);
            if(e.Button==MouseButtons.Right){popup.Show(Cursor.Position);return;}
            if(e.Button==MouseButtons.Left&&dragging) {
                dragging=false;Capture=false;
                if(!moved)Touch(e.Y<pixels*.31);
            }
        }
        protected override void OnFormClosed(FormClosedEventArgs e){
            exiting=true;minute.Dispose();if(pictures!=null)pictures.Dispose();animation.Dispose();check.Dispose();tray.Visible=false;tray.Dispose();popup.Dispose();
            canvas.Dispose();art.Dispose();base.OnFormClosed(e);
        }

        // Optional, self-contained UI and timing check. Only used with a new disposable fixture.
        int stage;
        void Drive(double t){
            string name=Path.Combine(testDir,"OSZICAR.sample");
            if(t>2&&stage==0){File.AppendAllText(name," DAV:  7    -1.2930E+01\n");stage++;}
            if(t>5&&stage==1){File.AppendAllText(name,"   2 F= -.11E+01 E0= -.12E+01\n");stage++;}
            if(t>8&&stage==2){File.AppendAllText(name," General timing and accounting informations for this job:\n");stage++;}
            if(t>11&&stage==3){File.WriteAllText(name,"ERROR: demo\n");stage++;}
            if(t>14&&stage==4){stage++;Watch(null);}
        }
        void Measure(double t){
            seen.Add(pose);
            double now=clock.Elapsed.TotalSeconds;
            if(t>1&&now-lastFrame>.012)spans.Add(1000*(now-lastFrame));
            draws.Add((now-t)*1000);lastFrame=now;
            if(t<17)return;
            perf.Stop();spans.Sort();draws.Sort();
            using(var p=Process.GetCurrentProcess()){
                File.WriteAllText(Path.Combine(testDir,"report.txt"),String.Format(
                    "Frames {0}, seconds {1:F2}, p50/p95/max interval ms {2:F2}/{3:F2}/{4:F2}, p95 paint {5:F2} ms, CPU sec {6:F3}, logical processors {7}, working set MiB {8:F2}, private MiB {9:F2}, present errors {10}, poses {11}",
                    draws.Count,perf.Elapsed.TotalSeconds,spans[spans.Count/2],spans[spans.Count*95/100],spans[spans.Count-1],draws[draws.Count*95/100],
                    (p.TotalProcessorTime-cpuStart).TotalSeconds,Environment.ProcessorCount,p.WorkingSet64/1048576.0,p.PrivateMemorySize64/1048576.0,updateFailures,String.Join(", ",seen)));
            }
            BeginInvoke((Action)Close);
        }
        [STAThread]static void Main(string[] args) {
            SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(args.Length==1 && args[0]=="--measure"){
                string dir=Path.Combine(Path.GetTempPath(),"FlaskPaw-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"OSZICAR.sample"),"");
                File.WriteAllText(Path.Combine(Path.GetTempPath(),"FlaskPaw-last-"+Process.GetCurrentProcess().Id+".txt"),dir);
                Application.Run(new Pet(dir));return;
            }
            bool first;
            using(var one=new Mutex(true,@"Local\FlaskPaw2.Chemist.One",out first)){
                if(!first) return;
                Application.Run(new Pet(null));
            }
        }
    }
}
